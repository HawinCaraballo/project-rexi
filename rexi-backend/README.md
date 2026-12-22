# rexi-backend

API de Rexi en .NET 10 con arquitectura limpia (monolito modular), EF Core + PostgreSQL y MediatR (CQRS). Arquitectura completa: [`docs/architecture/backend.md`](../docs/architecture/backend.md). Reglas de negocio: [`docs/producto/`](../docs/producto/README.md).

## Estructura
| Proyecto | Qué hay | Depende de |
|---|---|---|
| `Rexi.Domain` | Entidades, roles | nada |
| `Rexi.Application` | Casos de uso (comandos y consultas MediatR), validaciones (FluentValidation), `Result`, interfaces | Domain |
| `Rexi.Infrastructure` | EF Core (`RexiDbContext`, un esquema por módulo, snake_case), Identity, JWT, tokens de refresco, correo | Application |
| `Rexi.API` | Controladores, ProblemDetails, CORS, límites de intentos, Scalar, Hangfire | Application, Infrastructure |
| `tests/` | Unitarias (NSubstitute), de integración (WebApplicationFactory + PostgreSQL) y de arquitectura (NetArchTest) | |

## Correr en local (sin Docker)
Requisitos: .NET 10 y PostgreSQL 17 con [pgvector](https://github.com/pgvector/pgvector) 0.8 o superior. En Mac: `brew install dotnet@10 postgresql@17 pgvector`.

```bash
# Base y usuario de desarrollo (una vez)
psql -d postgres -c "CREATE ROLE rexi_dev LOGIN PASSWORD 'rexi_dev' CREATEDB;"
# pgvector lo instala un superusuario; en template1 queda para esta base y para las de pruebas, que se crean de cero
psql -d template1 -c "CREATE EXTENSION IF NOT EXISTS vector;"
psql -d postgres -c "CREATE DATABASE rexi OWNER rexi_dev;"
# Si la base rexi ya existía: psql -d rexi -c "CREATE EXTENSION IF NOT EXISTS vector;"

# Secretos solo en variables de entorno (nunca en el repositorio)
export Jwt__Secret="$(openssl rand -base64 48)"
export Seed__DevPassword="una-clave-local"   # opcional: crea un usuario de ejemplo por rol

export Gemini__ApiKey="…"                   # opcional: bot del reglamento (https://aistudio.google.com/apikey)
export Triage__Provider="gemini"            # opcional: clasifica las novedades con IA (usa la llave de Gemini); por defecto, reglas
export Payments__Provider="fake"           # opcional: pago en línea con la pasarela de prueba; vacío, apagado

dotnet tool restore
dotnet run --project src/Rexi.API --launch-profile http
```
- API: `http://localhost:5080` (el 5000 lo ocupa AirPlay en macOS). Documentación: `/scalar`. Tareas: `/jobs`. Salud: `/health`.
- Al arrancar aplica las migraciones y crea los roles. Con `Seed__DevPassword` crea `admin@`, `propietario@`, `arrendatario@`, `porteria@` y `plataforma@ejemplo.test`.

## Avisos por correo, push y tiempo real
- Correo (SendGrid): `Email__ApiKey` y `Email__From`. Push (Firebase): `Push__ServiceAccount`, el JSON de la cuenta de servicio. Sin ellos el aviso llega a la app y el envío externo queda en el log.
- Hangfire los envía (`entregar-notificaciones` en `/jobs`). Con `Hangfire__Enabled=false` quedan pendientes en `notifications.notification_deliveries`.
- Portería escucha `/api/v1/hubs/gate` (SignalR, solo *long polling*); la lista sale de `GET /api/v1/gate/alerts`.

## Pago en línea
- Apagado por defecto. `Payments__Provider=fake` usa la pasarela de prueba: no mueve dinero, tiene su propia página para aprobar, rechazar o no responder, y **no arranca fuera de desarrollo**.
- Webhook: `POST /api/v1/payments/gateway/{provider}` con la firma en `X-Signature` (HMAC-SHA256 del cuerpo con `Payments__WebhookSecret`; en la de prueba, sin ese valor se usa uno al azar por arranque). Límite: 300 por minuto e IP (`RateLimit__GatewayPerMinute`).
- `OnlinePaymentReconciliationWorker` le pregunta al proveedor por los pagos que llevan 30 minutos sin respuesta.
- Para sumar un proveedor (Wompi o PayU): implementa `IPaymentGateway` y agrégalo en `AddOnlinePayments` (`src/Rexi.Infrastructure/Finance/OnlinePaymentServices.cs`).

## Con Docker
Desde la raíz del repo: `cp .env.example .env`, completa los valores y `docker compose up --build`.

## Logs y telemetría
- Serilog escribe a la consola (en Azure, Container Apps la guarda en el workspace `rexi-prod-logs`).
- Con `APPLICATIONINSIGHTS_CONNECTION_STRING` la API envía a Application Insights (`rexi-prod-ai`), vía OpenTelemetry: peticiones, consultas a PostgreSQL dentro de cada petición, llamadas HTTP salientes, excepciones y logs. Sin esa variable (local y pruebas) no se activa.
- No se registran la sonda `/health`, el tiempo real de portería (`/api/v1/hubs/gate`, peticiones que quedan abiertas) ni las consultas sin petición (sondeo de Hangfire, trabajadores, migraciones): ver `TelemetryNoiseFilter`.

## Alertas en Azure
| Alerta | Condición | Severidad |
|---|---|---|
| `rexi-prod-api-reinicios` | la API se reinicia | 1 |
| `rexi-prod-api-5xx` | más de 5 respuestas 5xx de la API en 5 min | 1 |
| `rexi-prod-web-reinicios` | el frontend se reinicia | 2 |
| `rexi-prod-web-5xx` | más de 5 respuestas 5xx del sitio en 5 min | 2 |
| `rexi-prod-api-excepciones` | más de 10 excepciones en la API en 15 min (Application Insights) | 2 |

Avisan por correo a la variable `ALERT_EMAIL` del environment `production` (grupo `rexi-prod-alertas`). Sin ella se ven en *Azure Monitor → Alertas*, pero no envían nada.

## Secretos en Azure
- GitHub Secrets (environment `production`) → `deploy.yml` → Bicep los escribe en Key Vault (`rexiprodkv…`) → Container Apps los lee por referencia con la identidad `rexi-prod-id` (rol *Key Vault Secrets User*) y los entrega como variables de entorno.
- Secretos: `db-connection`, `jwt-secret`, `supabase-key`, `appinsights` y, si se definió, `seed-admin-password`.
- Un valor vacío no se escribe: no borra el que ya está en el vault. Al cambiar un secreto, la API lo toma en unos 30 minutos o al reiniciar la revisión.
- El vault usa RBAC: un Contributor del grupo de recursos no puede leer los valores.
- Para ver los valores (portal o `az keyvault secret show`), agrega el id de objeto de Entra ID de la persona a la variable `KEY_VAULT_READERS` del environment `production` (varios, separados por coma) y despliega: el Bicep le da *Key Vault Secrets User*.

## Pruebas
```bash
dotnet test
```
Las de integración usan la base `rexi_test` (se borra en cada corrida) o la de `REXI_TEST_DB`.

## Migraciones
```bash
dotnet ef migrations add <Nombre> -p src/Rexi.Infrastructure -s src/Rexi.API -o Persistence/Migrations
```

## Sesión (E06 › CU-1.06.05)
| Método | Ruta | Qué hace |
|---|---|---|
| POST | `/api/v1/auth/login` | Devuelve `accessToken` (15 min) y deja el refresco en la cookie httpOnly `rexi_refresh` |
| POST | `/api/v1/auth/refresh` | Rota el token de refresco. Reusar uno viejo cierra todas las sesiones del usuario |
| POST | `/api/v1/auth/logout` | Revoca el refresco y borra la cookie |
| POST | `/api/v1/auth/forgot-password` | Siempre responde igual; no revela si el correo existe. Enlace de 1 hora |
| POST | `/api/v1/auth/reset-password` | `{ email, token, newPassword }` |
| POST | `/api/v1/auth/change-password` | Con sesión |
| GET | `/api/v1/auth/me` | Perfil: `id, fullName, email, role, complexId, unitIds` |

- Contraseña de al menos 8 caracteres, sin exigir mayúsculas ni números (regla de producto, E06).
- Bloqueo de 15 minutos tras 5 intentos fallidos y límite de 10 intentos por minuto por IP.
- Errores como ProblemDetails, con títulos en español listos para mostrar; validación en 422 con errores por campo.

## Estructura del conjunto (E01 › CU-1.01.01, .02, .06, .07, .08)
Solo la administradora del conjunto (o la plataforma). Un conjunto ajeno responde 404. Esquema `residential`.

| Método | Ruta | Qué hace |
|---|---|---|
| GET | `/api/v1/complexes` | Mis conjuntos, con `units` y `structureStatus`: `ready` (Listo para cobrar), `empty` (Sin torres ni unidades) o `unbalanced` (Coeficientes por cuadrar) |
| POST | `/api/v1/complexes` | Crear un conjunto; quien lo crea queda como su administradora |
| GET · PUT | `/api/v1/complexes/{id}` | Ver y editar los datos (NIT con dígito, `feeMethod` `coefficient` o `fixed`, presupuesto o cuota fija, día límite 1–28) |
| GET | `/api/v1/complexes/{id}/structure?towerId=&page=&pageSize=20` | Resumen, avisos (`coefficientsUnbalanced`, `feeValueMissing`), torres y unidades paginadas |
| POST | `/api/v1/complexes/{id}/units` | Agregar una unidad. `newTowerName` crea la torre |
| GET · PUT | `/api/v1/units/{id}` | Ver y editar una unidad. La torre y el número no cambian |

- Coeficientes en porcentaje (2,8125 = 2,8125 %). La suma (unidad + parqueadero + depósito) cuadra entre 99,99 % y 100,01 %.
- Si guardar una unidad descuadra la suma: 409 con `code: "coeficientes-descuadrados"` y `coefficientSum`; con `confirmUnbalanced: true` se guarda igual («Guardar de todos modos»). Con cuota fija no se valida.
- En desarrollo se crea el conjunto de ejemplo del prototipo (Mirador del Sinú: 2 torres, 40 unidades, 100 %), administrado por `admin@ejemplo.test`.

## Importar la estructura (E01 › CU-1.01.03 a .05)
| Método | Ruta | Qué hace |
|---|---|---|
| GET | `/api/v1/complexes/{id}/structure-template` | Plantilla .xlsx: hoja «Unidades» y hoja «Conjunto» con el presupuesto |
| POST | `/api/v1/complexes/{id}/imports` | Sube el archivo (`file`, .xlsx o .csv) y devuelve la vista previa. Nada se importa todavía |
| GET | `/api/v1/complexes/{id}/imports/draft` | Retomar la vista previa pendiente (404 si no hay) |
| GET | `/api/v1/imports/{id}` | Vista previa, o resumen si ya se confirmó |
| POST | `/api/v1/imports/{id}/confirm` | Importa las filas válidas. Idempotente |
| DELETE | `/api/v1/imports/{id}` | Cancelar el borrador |
| GET | `/api/v1/imports/{id}/error-rows` | Filas con error en CSV («;»), con el motivo |

- Vista previa: `newTowers`, `newUnits` (con `coefficientReadFrom` si el coeficiente vino en decimal), `updates` (con los cambios en texto: «Parqueaderos: 1 a 2»), `unchanged`, `errors` (fila y motivo), `missingInFile` (no se borran), `coefficientSum` y `balanced`.
- Re-importar actualiza por torre y número; nunca duplica ni borra. Una columna que no viene en el archivo no cambia lo guardado.
- Un archivo sin una columna obligatoria responde 422 con `code: "archivo-ilegible"` y `missingColumn`.
- Límites (*Dato pendiente* de ingeniería): 5 MB y 5.000 filas (`Import:MaxRows`).

## Generar cuotas (E02 › CU-1.02.01 a .04)
| Método | Ruta | Qué hace |
|---|---|---|
| GET | `/api/v1/complexes/{id}/fees/requirements` | Qué falta para generar: `{ ready, reasons[] }`, cada motivo con `fix` (estructura, datos-del-conjunto, importar) |
| GET | `/api/v1/complexes/{id}/fees/preview?period=2027-01&dueDate=` | Vista previa: solo las unidades que aún no tienen cuota ese mes. 409 `requisitos-pendientes` si está bloqueado |
| POST | `/api/v1/complexes/{id}/fees/generate` | Genera el borrador `{ period, dueDate?, adjustments[] }`. Repetirla no duplica |
| POST | `/api/v1/complexes/{id}/fees/{period}/void-draft` | Anula el borrador del mes (no lo borra) |
| GET | `/api/v1/complexes/{id}/fees?period=2027-01` | Cuotas del mes |

- Por coeficiente: (unidad + parqueadero + depósito) × presupuesto anual ÷ 12, redondeado al peso. Cuota fija: el mismo valor para todas.
- Ajuste a mano: `{ unitId, total, reason }`. La cuota guarda el calculado, el total ajustado y el motivo.
- Extraordinaria, interés de mora y saldo a favor van en 0 hasta sus PR (las columnas ya existen).
- Una cuota vigente por unidad y mes (índice único que excluye las anuladas).
