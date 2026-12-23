# Despliegue en Azure

Decisiones tomadas con Hawin el 15 dic 2026. Base de datos en **Supabase**; frontend y API en **Azure Container Apps**; un solo ambiente (producción); región **East US 2**.

## 1. Evaluación de componentes

| Opción | Frontend Next.js (SSR) | API .NET + trabajadores | Veredicto |
|---|---|---|---|
| **Container Apps** | Sí, con la imagen existente | Sí; permite fijar 1 réplica y mantenerla siempre activa | **Elegido para ambos.** Una sola plataforma, ingreso interno/externo por app, escala por solicitudes. Lo que ya recomendaba `frontend.md`. |
| App Service (contenedor) | Sí | Sí | Válido, pero sin ingreso interno entre apps ni escala por solicitudes sin pagar un plan mayor. |
| Static Web Apps | No: el frontend usa SSR (`cacheComponents`, next-intl) | No aplica | Descartado. |
| AKS | Sí | Sí | Demasiado para un monolito de dos contenedores. |

Costo orientativo (a verificar en la calculadora de Azure): registro Basic ≈ 5 USD/mes; logs según volumen; Container Apps cobra por vCPU/memoria usadas, con 1 réplica de 0,5 vCPU/1 GiB siempre encendida para la API y el frontend entre 1 y 3.

## 2. Arquitectura

```
Navegador ──https──▶ rexi-web (Container App, ingreso público, :3000)
                          │  /api/v1/*  (rewrite de Next.js, mismo origen)
                          ▼  http://rexi-api
                     rexi-api (Container App, ingreso interno, :8080, 1 réplica fija)
                          │  Npgsql (Session pooler :5432, SSL)
                          ▼
                     Supabase (PostgreSQL)

Registro de imágenes (ACR Basic) ◀── GitHub Actions    Logs ──▶ Log Analytics
```

Decisiones y por qué:
- **La API no es pública.** El navegador llama a `/api/v1` en el mismo sitio del frontend y Next lo reenvía. Así la cookie de refresco (`SameSite=Strict`) funciona sin dominio propio y no hay CORS. Con dominio propio podría exponerse la API aparte (`api.dominio`); mientras tanto no hace falta.
- **API con 1 réplica fija** (`min=max=1`): la cola de recibos está en memoria y los 4 trabajadores (`ReceiptDispatchWorker`, `OverdueVisitsWorker`, `ParcelRemindersWorker`, `TenantContractsWorker`) no deben duplicarse. Durante un despliegue conviven dos réplicas unos segundos (*Supuesto* aceptado). Para varias réplicas, antes hay que pasar la cola a Hangfire o a una tabla, y el tiempo real de portería (SignalR) necesita sesiones fijas y un canal común.
- **Migraciones al arrancar** (`Database__MigrateOnStartup=true`). La sonda de arranque espera hasta 3 minutos.
- **Supabase por Session pooler (puerto 5432)**: compatible con IPv4 y con las migraciones de EF Core. Hangfire usa la misma cadena.
- **IP real del cliente.** Se activa `ForwardedHeaders__Enabled` con 2 saltos (ingreso de Container Apps y proxy de Next). Sin esto, el límite de 10 intentos por minuto de ingreso contaría a todos los usuarios como una sola IP.
- El registro se lee con una identidad administrada (rol AcrPull); no hay usuario ni clave del registro.

## 3. Archivos

| Archivo | Para qué |
|---|---|
| `rexi-backend/Dockerfile`, `rexi-frontend/Dockerfile` | Imágenes de producción. El frontend recibe `NEXT_PUBLIC_API_URL` y `API_INTERNAL_URL` al compilar. |
| `infra/main.bicep` | Registro, logs, identidad, entorno y las dos apps. Se aplica en dos pasadas (`deployApps=false` y luego `true`). |
| `.github/workflows/deploy.yml` | Corre el CI (`ci.yml`) sobre el mismo commit y, solo si pasa, construye, sube y despliega. Manual, o con cada merge a `main` si existe la variable `AZURE_DEPLOY_ENABLED=true`. |
| `rexi-frontend/next.config.ts` | Rewrite `/api/v1` → API interna, solo si hay `API_INTERNAL_URL`. |
| `rexi-backend/src/Rexi.API/Program.cs` | `ForwardedHeaders`, apagado por defecto. |

## 4. Puesta en marcha (una sola vez)

1. **Supabase:** en *Connect* copia la cadena del **Session pooler** y conviértela al formato Npgsql:
   `Host=aws-0-<región>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<ref>;Password=<clave>;SSL Mode=Require;Trust Server Certificate=true`
   Elige un proyecto en una región cercana a East US 2.
2. **Azure (OIDC con GitHub):** crea una aplicación de Entra ID con credencial federada para el repositorio y el entorno `production`, y dale el rol **Contributor** sobre la suscripción (o sobre el grupo `rexi-prod-rg`, creado antes) más **User Access Administrator** en ese grupo, porque el Bicep asigna el rol AcrPull.
3. **GitHub → Settings → Secrets:** `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `DB_CONNECTION_STRING`, `JWT_SECRET` (`openssl rand -base64 48`) y `SUPABASE_SERVICE_KEY` (ver abajo). Variables: `SUPABASE_URL` (`https://srxionvlwxapvuxoqdhg.supabase.co`) y, opcionales, `AZURE_RESOURCE_GROUP` (por defecto `rexi-prod-rg`), `AZURE_LOCATION` (por defecto `eastus2`). Opcionales, para avisos fuera de la app: secreto `SENDGRID_API_KEY` y variable `EMAIL_FROM` (remitente verificado en SendGrid), y secreto `FIREBASE_SERVICE_ACCOUNT` (JSON de la cuenta de servicio). Sin ellos los avisos solo llegan a la app.
4. Crea el entorno `production` en GitHub (puedes exigir aprobación).
5. Ejecuta *Actions → Desplegar en Azure → Run workflow*. Al terminar, la URL del sitio sale en el último paso.

### Llave de Gemini para el bot del reglamento (opcional)

- Créala en <https://aistudio.google.com/apikey> y guárdala como secreto de GitHub `GEMINI_API_KEY`. El despliegue la lleva al Key Vault (`gemini-key`) y a la API (`Gemini__ApiKey`). Sin ella, el bot aparece como no disponible.
- **Usa un proyecto con facturación:** en el nivel gratuito Google puede usar las preguntas y los documentos para mejorar sus productos.
- La migración `KnowledgeAssistant` instala la extensión `vector` en la base (en Supabase está disponible).
- Ajustes opcionales de la API: `Gemini__AnswerModel`, `Gemini__EmbeddingModel` (al cambiarlo se vuelven a indexar los documentos), `Assistant__DailyLimit` y `Assistant__MinSimilarity`.

### Clasificar las novedades con IA (opcional)

- Crea la variable de GitHub `TRIAGE_PROVIDER` con `gemini` y vuelve a desplegar. Usa la misma llave `GEMINI_API_KEY`; sin ella siguen clasificando las reglas. Con `rules` (por defecto) o `none` no sale nada a Google.
- **Antes de activarla:** el texto de los reportes sale a un tercero. Falta el visto bueno del abogado sobre datos personales (Ley 1581) y el aviso a los residentes (*Dato pendiente*).

### Pago en línea (apagado)

- No hay nada que configurar todavía: sin `Payments__Provider` la API no ofrece ni recibe pagos en línea. La pasarela de prueba (`fake`) hace fallar el arranque en producción a propósito.
- *Dato pendiente:* proveedor (Wompi o PayU), quién asume la comisión, sus llaves (van al Key Vault) y la dirección pública del webhook. El reenvío del sitio web ya deja pasar `/api/v1/payments/gateway/{proveedor}`.

No pongas `SEED_DEV_PASSWORD` en producción: sin esa variable no se crean usuarios de ejemplo (solo roles). El primer usuario administrador de producción **aún no tiene un camino definido** (*Dato pendiente*).

### Llaves de Supabase para los archivos

- Proyecto: `rexi` (`srxionvlwxapvuxoqdhg`, us-east-1), creado el 15 dic 2026, con el bucket privado `rexi-files`.
- **La llave secreta no se puede generar ni leer desde aquí**; sácala del panel: *Project Settings › API Keys › Secret keys › Create new secret key* (`sb_secret_…`; sirve también la antigua `service_role`). Va solo en `SUPABASE_SERVICE_KEY` (secreto de GitHub, o `.env` en local). **No la pongas en el navegador, el frontend ni el repositorio.**
- Las llaves publicables (`sb_publishable_…`) no se usan: el navegador nunca habla con Supabase.
- La contraseña de la base de datos se fija en *Project Settings › Database* (*Reset database password*); con ella arma `DB_CONNECTION_STRING` (Session pooler, §4 paso 1) apuntando al proyecto `rexi`.
- Local con archivos en Supabase: `STORAGE_PROVIDER=supabase`, `SUPABASE_URL` y `SUPABASE_SERVICE_KEY` en `.env`, y `docker compose up`.

## 5. Pendientes y riesgos

- **Archivos (comprobantes, tarjetas, fotos):** van a **Supabase Storage**, bucket privado `rexi-files` (10 MB; PDF, JPG, PNG, HEIC, WebP) del proyecto de Supabase `rexi`. Solo la API lee y escribe con la llave secreta; no hay URLs públicas. Azure Blob Storage sigue siendo el destino de producción (*Dato pendiente*, decisión de Hawin): bastará una nueva clase que implemente `IStorageService` y cambiar `Storage__Provider`.
- **Correo y avisos:** siguen solo en el log (sin proveedor). Sin esto no llegan invitaciones ni recibos.
- **Dominio propio y certificado:** hoy el sitio vive en `*.azurecontainerapps.io`. Al tener dominio se agrega en la app `rexi-web` (certificado administrado).
- **Un solo ambiente:** no hay staging; cada merge con despliegue automático va directo a producción si el CI pasa. Recomendado dejar `AZURE_DEPLOY_ENABLED` apagado y aprobar el entorno `production`.
- **Copias de seguridad:** dependen del plan de Supabase (las diarias solo vienen en planes de pago).
- **Claves de protección de datos:** la API guarda sus claves en el disco del contenedor; en cada despliegue o reinicio se regeneran y los tokens que dependen de ellas (por ejemplo, enlaces de recuperación de contraseña de Identity) dejan de valer. Resolver junto con el almacenamiento de archivos (*Dato pendiente*).
- **Verificado (15 dic 2026):** en local con Docker y la configuración de producción (ver §6). **No verificado:** el despliegue real en Azure (Bicep y pipeline nunca se ejecutaron contra una suscripción); el Bicep solo se compiló.

## 6. Prueba local con Docker

Se construyeron las dos imágenes y se levantaron con PostgreSQL 17, la API en `Production` con las variables del Bicep y el frontend con `NEXT_PUBLIC_API_URL=/api/v1` y `API_INTERNAL_URL=http://rexi-api`:

| Prueba | Resultado |
|---|---|
| Construcción de ambas imágenes | Correcta |
| Migraciones al arrancar | Los 7 esquemas de módulo y el de Hangfire creados |
| `GET /health` (consulta la base) | 200 |
| Frontend `/` | 200 |
| `POST /api/v1/auth/login` por el frontend (reenvío) | 401 con el mensaje en español de la API |
| Límite de intentos por IP de cliente (`X-Forwarded-For`) | El cliente A recibe 429 al 11.º intento; el cliente B sigue en 401 |
| Ingreso y `POST /auth/refresh` por el mismo origen (API en `Development` con clave de ejemplo) | Cookie `rexi_refresh` guardada y refresco 200 |
| Usuario de los procesos | `app` (1654) en la API y `rexi` en el frontend, no root |

Notas de la prueba:
- Se simuló el ingreso interno de Container Apps (puerto 80 → 8080) con un contenedor `socat`; en Azure lo hace la plataforma.
- La red de la oficina intercepta TLS (Zscaler). Para construir se usó una copia temporal de los Dockerfiles con el certificado raíz de la red; **los Dockerfiles del repositorio no cambian** y en el runner de GitHub no hace falta.
- La construcción local falló al principio porque `rexi-backend/.dockerignore` solo excluía `obj/` y `bin/` de la raíz y se colaban los de `src/*/` compilados en Windows; ahora usa `**/bin/` y `**/obj/`.
- No se probó la subida de archivos (multipart) por el reenvío.
- La subida real a Supabase Storage no se probó (falta la llave secreta); solo con pruebas unitarias contra un servidor simulado y comprobando que el bucket rechaza a un usuario anónimo.
