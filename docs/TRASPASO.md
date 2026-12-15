# Traspaso entre sesiones de Claude

Léelo **antes de tocar nada**. Lo actualiza cada sesión al terminar. Fecha del último corte: 2026-12-15.

## Reglas de trabajo (vienen del CEO, no se vuelven a preguntar)
- Habla y escribe en español: commits, PR y comentarios.
- Nunca trabajes en `main`: rama `feat/…` o `fix/…`, PR, esperar CI verde, **fusionar sin pedir permiso** y dejar un comentario para Hawin («fusionado para avanzar, con OK del CEO; correcciones en otro PR»).
- Orden de las tareas: lo decide el agente, sin preguntar.
- Las reglas de negocio de `docs/producto` (tickets y `.feature`) ganan sobre `docs/architecture` y `docs/tasks`.
- Lo que no tenga fuente se marca *Supuesto* o *Dato pendiente*; no se inventa.
- No subas `.env*`, `.vercel/`, contraseñas ni datos reales de residentes. La contraseña del seed sale de `Seed__DevPassword` y el secreto JWT de `Jwt__Secret`, ambos por variable de entorno.
- No toques `agent.md` de Hawin ni los archivos sin seguimiento con « 2» en el nombre. Haz `git add` siempre con rutas explícitas, nunca de una carpeta entera.
- No corras prettier sobre archivos ajenos; no hagas force-push.

## Estado (todo en `main`)
| PR | Qué |
|---|---|
| #7 | Importar estructura (backend y pruebas) |
| #8 | Pantallas de estructura conectadas a la API |
| #9 | Rutas protegidas por rol (`modules/auth/superficies.ts` + `Guardia.tsx`) |
| #10 | E02 backend: generar cuotas como borrador (CU-1.02.01 a .04), `api/v1/complexes/{id}/fees/...` |
| #11 | Cruce de E01/E02 contra los `.feature`; `structure.pendingImport` |
| #13 | A5 Generar cuotas conectada a la API (`modules/finance`): requisitos, vista previa, ajustes, borrador y anulación |
| #14 | CU-1.02.05 Enviar recibos: `POST fees/{period}/send` (idempotente), `GET fees/{period}/dispatch` (avance) y `POST fees/{period}/dispatch/cancel`; cola en memoria con `ReceiptDispatchWorker`; pantalla con confirmación, avance, cancelar y «Recibos enviados» |
| #15 | CU-1.02.06 Mi cuenta: vínculo `UnitResident` (unidad, usuario, propietario o arrendatario; migración `UnitResidents`; el seed deja a `propietario` y `arrendatario` en A-103) y `GET me/account` con las cuotas **enviadas** de su unidad; pantalla C2 `residente/mi-cuenta` con API |
| #16 | CU-1.02.07 Subir comprobante: entidad `Payment` (migración `Payments`; estados en validación, aplicado, rechazado, anulado; origen comprobante o directo; cuotas que paga; quién lo reportó), `IStorageService` con almacenamiento local de desarrollo, `POST me/account/receipts` (multipart, PDF, JPG o PNG hasta 10 MB) y Mi cuenta con «Subir comprobante», «Comprobante enviado.», aviso en validación y rechazo con «Subir de nuevo» |
| #17 | CU-1.02.08 Comprobantes por validar: `GET complexes/{id}/receipts` (días sin validar, en espera de banco, referencia repetida), `GET …/{pago}/file` (la foto o el PDF), `POST …/validate`, `…/reject` (motivo obligatorio), `…/hold` y `…/undo` (un minuto, *Supuesto*); migración `PaymentReview` (medio, referencia, en espera, cuándo se resolvió); pantalla A5 `administradora/cuotas/comprobantes` con API |
| #18 | CU-1.02.09 Registrar pago: `AccountBuilder` (cuenta de una unidad, compartida con Mi cuenta; ahora con saldo a favor), `GET complexes/{id}/accounts` (unidades con su propietario), `GET …/accounts/{unidad}` (saldo, cuotas y todos los pagos) y `POST …/accounts/{unidad}/payments` (pago directo aplicado; exacto o de más); pantalla A5 `administradora/cuotas/estado-de-cuenta` con API |
| #19 | CU-1.02.10 Anular pago: `POST …/accounts/{unidad}/payments/{pago}/void` con motivo (migración `PaymentVoid`: `VoidReason`, `VoidedAt`); el pago queda «Anulado» en el historial y el saldo se recalcula; cada pago aplicado dice si anularlo devuelve la mora (`voidReturnsArrears`); «Anular» en Estado de cuenta y aviso del pago anulado en Mi cuenta (`lastVoided`) |
| #20 | CU-1.02.11 Recibo y paz y salvo: consecutivo `RC-0001` por conjunto al aplicar un pago (migración `ReceiptNumbers`, con relleno de los pagos ya aplicados e índice único); `IPdfService` con un PDF mínimo sin dependencias (`SimplePdfService`); `GET …/payments/{pago}/receipt`, `POST …/receipt/resend`, `GET …/accounts/{unidad}/clearance` (409 con saldo) y `GET me/account/clearance` (403 al arrendatario); diálogo `ReciboDialog` reutilizable y «Paz y salvo» activo en Estado de cuenta y Mi cuenta; `lib/archivos.ts` con `guardarArchivo` |
| #21 | E03 lado del residente (CU-1.03.01, .02 y .05, con las alertas de CU-1.03.10): entidad `Vehicle` en el esquema `vehicles` (migración `Vehicles`; alertas en `text[]`), `api/v1/me/vehicles` (GET con la unidad, POST multipart con la tarjeta, DELETE para retirar lo pendiente, `{id}/deactivate` para dar de baja lo aprobado); `IStorageService.Delete`; módulo `modules/security` en el frontend; `MisVehiculosApi`, `RegistrarVehiculoApi` y el `Formulario` del prototipo abierto a un guardado con API; `ConfirmarBaja` compartido |
| #22 | E03 lado de la administradora (CU-1.03.06 a .09): `api/v1/complexes/{id}/vehicles` con lista por vista (`pending`, `alerts`, `approved`, `rejected`, `deactivated`), torre y «Registrado desde», paginada de 20 y del más antiguo al más reciente; `summary` (contador «Vehículos por aprobar»); detalle con parqueaderos y la otra unidad de la placa repetida; `card` (foto de la tarjeta, solo administradora); `approve`, `reject` (motivo de hasta 160), `undo` (un minuto, *Supuesto* como en comprobantes) y `deactivate`; `approve-batch` aprueba solo lo que sigue por aprobar y sin alertas y responde por vehículo. Columna `reviewed_at` (migración `VehicleReview`); las alertas pasan a colección primitiva para filtrar «Con alertas» en SQL. Frontend: `VehiculosApi` y `DetalleApi` con los textos del prototipo; `urlDe` pasa a `lib/archivos` |
| #23 | E03 CU-1.03.03 y .04: `PUT api/v1/me/vehicles/{id}` (mismo multipart, tarjeta opcional) corrige un rechazado (vuelve a revisión; foto nueva obligatoria si el motivo fue la foto o la tarjeta de otro vehículo) o edita uno aprobado (placa o tarjeta nueva lo devuelven a revisión y la placa de antes queda en `authorized_plate` para portería; solo marca o color lo dejan aprobado). Como en el prototipo, también se edita uno por aprobar. «Reenviado tras corregir» en el detalle de la administradora. Retirar el cambio de un aprobado lo deja aprobado con su placa anterior. Migración `VehicleCorrections`. Frontend: «Corregir» y «Editar» en `MisVehiculosApi`; `RegistrarVehiculoApi` con `id` |
| #24 | E04, lado del residente (CU-1.04.01, .02, .04 a .08): esquema `visitors` con `visits` (migración `Visits`). `api/v1/me/visits`: lista por grupo (`upcoming`, `inside`, `frequent`, `expired`), `rules` (horas máximas, cupos libres, documento), detalle, crear puntual (día y hora en Bogotá + 1/2/4/8/12/24 h) o frecuente (días, franja, fin opcional), `cancel` y `extend` (puntual, hasta 24 h desde la entrada o el inicio). Código corto de 6 sin O/0/I/1 y token opaco para el QR. `VisitRules.StatusAt` decide el estado (vigente, aún no, fuera de horario, vencido, cancelado) en hora de Bogotá, con franjas que cruzan la medianoche. Frontend: `modules/visitors`, `MisVisitantesApi`, `NuevoVisitanteApi` (el formulario del prototipo con hora real y reglas de la API) y `DetalleVisitaApi` (QR, cancelar, extender, enlace) |
| #25 | E05, primer corte (CU-1.05.01, .02, .04 a .08 y .11): esquema `gate` con `events` (migración `GateEvents`, que también agrega `uses_visitor_parking` y `authorized_by_call` a las visitas). `api/v1/gate` (vigilante o administradora, conjunto del token): `search` con un solo campo (código o QR, unidad, placa; varias coincidencias; «¿Quisiste decir…?»), el resultado ya decidido por el backend (franja, detalle, nota y botones), `entries` y `exits` (la visita ocupa o libera el cupo), `denials`, `quick-visits` (registro por llamada), `events/{id}/undo` (15 s, solo quien lo registró), `units`, `units/{id}` (residentes y esperadas hoy), `summary` y `log` (hoy). Frontend: `modules/gate`, `BuscarApi` (Buscar, Llamar, Registro rápido, Deshacer) y `BitacoraApi` |

Pruebas: `dotnet test` da 128 de 128 (84 unitarias, 4 de arquitectura, 40 de integración).

## Siguiente, en este orden
1. **E05, segundo corte:** CU-1.05.10 «Corregir un registro» (registro nuevo tipo corrección; recalcula el cupo si cambia quién está adentro) y «En el conjunto» (`/porteria/adentro`, B2) contra la API, con la salida desde la lista. Después, E04 CU-1.04.09 y .10 en la vista del residente («Adentro desde…», aviso de llegada).
2. **E06 Activar residente** (documentos y teléfonos de residentes y núcleo familiar): desbloquea «Dice ser residente» (CU-1.05.03) y la búsqueda por documento.
3. **CU-1.02.12 Interés de mora y recordatorios:** **bloqueado entero** (tasa y tope del abogado, días del recordatorio).

Pendientes menores:
- **Portería (E05):** fuera de este corte, por dependencia: «Dice ser residente» y la búsqueda por documento (E06), mora y «Entrada por urgencia» (CU-1.05.09, E09), tiempo agotado con lista descargada y sin conexión (CU-1.05.12, E09), «Corregir un registro» (siguiente corte). Los avisos al residente («llegó tu visita», «entró a pie») y a la administración (vehículo sin aprobar) solo se registran en el log (*Dato pendiente*). La bitácora muestra el día de Bogotá, no el turno (E09); el subtítulo «Turno de … desde las 6:00» y el nombre de la cabecera siguen siendo los de la demo. «Sin teléfono» en Llamar es *Supuesto*: el seed no trae teléfonos (llegan con E06). El resumen de portería omite «Encomiendas por entregar» hasta E07. Deshacer dura 15 s en el servidor (10 s del aviso más margen, *Supuesto*). La visita con la placa de un vehículo aprobado de su unidad no ocupa cupo (*Supuesto* del prototipo).
- **Visitantes (E04):** reglas por defecto mientras no exista E09 (*Supuesto*): 24 horas, 6 cupos, documento no obligatorio. El bloqueo por mora (CU-1.04.03) queda apagado hasta E09. El dibujo del QR es la muestra del prototipo (`QrMuestra`) y el pase público `/v/<código>` no existe aún: la librería de QR y el dominio son *Dato pendiente* (decisión de Hawin). El enlace usa el origen de la app. Cinco minutos de gracia al validar «Esa hora ya pasó» en el servidor (*Supuesto*). Una visita se ve desde toda la unidad (propietario y arrendatario). Entrada, salida y «adentro» (CU-1.04.09, .10) llegan con E05; `CountParkedAsync` ya cuenta los cupos ocupados.
- **Vehículos:** el vínculo `UnitResident` no dice si el propietario vive en la unidad, así que hoy todos los residentes registran (F6 lo prohíbe al que no vive: llega con E06, CU-1.06.12). La alerta «más vehículos que parqueaderos» se calcula siempre porque la regla de A8 (E09) aún no existe (*Supuesto*); «tarjeta a otro nombre» es *Dato pendiente*. El aviso a la administradora solo se registra en el log. Tarjeta de hasta 10 MB en pdf, jpg, png, heic o webp (*Supuesto*); al retirar se borra, al dar de baja se conserva (retención bloqueada, T-1.03.01). Sin conexión (CU-1.03.02-04) la versión con API aún no muestra la lista guardada.
- **Vehículos, administradora:** el aviso al residente al aprobar, rechazar o dar de baja solo se registra en el log (*Dato pendiente*). El lote es idempotente por estado (lo ya aprobado se informa como aprobado sin repetir el aviso), sin llave de idempotencia guardada. La foto se conserva al dar de baja (CU-1.03.09-03 bloqueado); el texto «Se borró al dar de baja» solo sale si no hay foto. «Dado de baja… Por el residente» es *Supuesto* (el prototipo no lo tiene). El contador del inicio tiene endpoint (`vehicles/summary`), pero el inicio sigue en modo demo. Corregir y editar: la tarjeta reemplazada se borra (una sola por vehículo); si se rechaza el cambio de un aprobado, la placa anterior sigue autorizada hasta resolverlo (*Supuesto*); editar solo marca o color no muestra aviso (el prototipo mostraba «Enviamos… a la administración», que no aplica porque no va a revisión). Portería (E05) debe autorizar `plate` si el vehículo está aprobado y `authorized_plate` si no.
- **Recibo y paz y salvo:** el PDF es provisional (solo texto, sin logo ni texto legal del certificado: *Dato pendiente*) hasta que Ingeniería elija la librería de documentos; «Reenviar al residente» solo se registra en el log; los errores de descarga y la confirmación del reenvío usan textos *Supuesto* que no están en el prototipo.
- **Anulación:** el aviso al residente solo se registra en el log (*Dato pendiente*); Mi cuenta muestra el pago anulado mientras sea lo último que pasó. El texto de mora («volvió a quedar en mora…») sale cuando la unidad pasa a tener cuotas vencidas, aunque los bloqueos (E09) aún no existen.
- **Abono parcial (CU-1.02.09-03 y -04) bloqueado:** el orden de aplicación lo confirma el contador o el abogado. La API responde 409 con «Por ahora solo se registran pagos por el saldo completo o más.», texto *Supuesto* pendiente de aprobación del CEO.
- **«Recibo enviado al residente»:** el aviso tras registrar un pago usa el texto del prototipo, pero el recibo todavía no se envía (*Dato pendiente*, llega con CU-1.02.11).
- **Propietario en Estado de cuenta:** sale del vínculo `UnitResident`; sin vínculo se muestra «Sin nombre». Los bloqueos por mora activos (E09) aún no se muestran.
- **Inicio de la administradora (CU-1.02.08-08):** «Por atender» con «Comprobantes por validar» y «N con más de 5 días» sigue en modo demo; la lista de la API ya trae `daysWaiting` para contarlo cuando se conecte el inicio.
- **Medio y referencia del comprobante del residente:** el diálogo «Subir comprobante» del prototipo no los pide; en A5 se muestra «Sin referencia» y se omite «Medio» (*Dato pendiente*). El aviso «Ya hay un pago con esta referencia.» funciona cuando hay referencia.
- **Aviso y recibo al residente al validar o rechazar:** solo se registra en el log (*Dato pendiente*).
- **Archivos de comprobantes:** `LocalStorageService` guarda en disco (`Storage:Path`, por defecto la carpeta temporal; en Docker se pierden al recrear el contenedor). Producción: Azure Blob Storage (*Dato pendiente*). El límite de 10 MB es *Supuesto*.
- **Suspensión de bloqueos por comprobante:** Mi cuenta lo dice cuando hay cuotas vencidas, pero los bloqueos (E09) aún no existen en la API, así que no hay nada que suspender todavía.
- **Mi cuenta con API:** los bloqueos por mora dependen de las reglas del conjunto (E09), que aún no están en la API; el aviso de mora dice cuántas cuotas están vencidas y que el acceso no cambia, sin el texto de bloqueo. «Descargar recibo» del detalle sigue sin PDF (*Dato pendiente*).
- **Vínculo residente–unidad mínimo** (`UnitResident`): lo crea el seed; la activación del residente y la invitación del arrendatario (E06) deben escribirlo.
- **Envío de recibos:** el PDF y el aviso por app y correo son *Dato pendiente*; hoy `LogReceiptSender` solo deja constancia en el log. Falta el proveedor de correo (docs/architecture propone SendGrid) y la librería de PDF (decisión de Hawin).
- **Cola del envío en memoria** (`ReceiptDispatcher`): *Supuesto* de una sola instancia de la API. Si se reinicia a mitad, lo que falta sigue en borrador y se reenvía sin duplicar. Para varias instancias, pasarla a Hangfire o a una tabla. Se eligió en memoria porque Hangfire está pensado aquí para tareas programadas y está apagado en las pruebas.
- La barra de escenarios de la demo («Con datos», «Cargando»…) sigue visible en Generar cuotas con API; viene de `page.tsx`.
- La vista previa de cuotas (`FeePreviewRowDto`) no trae el propietario: la columna se omite en la versión API. Si se quiere, añadirlo al DTO.
- `npm run check` corre en modo demo; la versión API se probó a mano contra la API local.
- Si `next dev` no encuentra `@radix-ui/react-dropdown-menu`, la instalación quedó a medias: `npm ci` en `rexi-frontend`.
- Ingreso propio de `/porteria/ingreso`.
- La cabecera del Shell tiene «Carolina Ruiz» escrito a mano.
- Pasar los textos a next-intl.
- Revisar un 401 de refresh que apareció una vez tras reiniciar la API.

## Cómo correrlo en local
- **Pruebas del backend sin .NET instalado:** crea `rexi_dev` y `rexi_test` en el contenedor `db` (`create role rexi_dev login password 'rexi_dev' createdb;` y luego `create database rexi_test owner rexi_dev;`, en dos comandos) y corre `docker run --rm --network project-rexi_default -v "$PWD/rexi-backend":/src -w /src -e REXI_TEST_DB="Host=db;Port=5432;Database=rexi_test;Username=rexi_dev;Password=rexi_dev" mcr.microsoft.com/dotnet/sdk:10.0 dotnet test`.
- **Atajo con Docker** (sin .NET ni PostgreSQL instalados): `cp .env.example .env`, llena los valores y `docker compose up -d --build db api`. La API queda en `http://localhost:5080` y acepta el frontend en `http://localhost:3000` (`npx next dev -p 3000` con `NEXT_PUBLIC_API_URL=http://localhost:5080/api/v1`).
- **Backend:** .NET 10 y PostgreSQL. Base `rexi`, rol `rexi_dev`/`rexi_dev`; la de pruebas es `rexi_test`.
  - Arranque: `Jwt__Secret=<secreto local> Seed__DevPassword=<clave local> App__FrontendUrl=http://localhost:3100 ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Rexi.API --urls http://localhost:5080`
  - Los secretos son locales: invéntalos, no los subas.
- **Frontend:** `NEXT_PUBLIC_API_URL=http://localhost:5080/api/v1 NEXT_PUBLIC_APP_URL=http://localhost:3100 npx next dev -p 3100`
- **Usuarios de prueba** (`@ejemplo.test`, con la clave de `Seed__DevPassword`):
  - `admin` (administradora del conjunto demo)
  - `propietario`, `arrendatario`, `porteria`
  - `plataforma` (SuperAdmin)
- **Migraciones:** `dotnet tool run dotnet-ef migrations add <Nombre> --project src/Rexi.Infrastructure --startup-project src/Rexi.API -o Persistence/Migrations`

## Ojo
- Si la carpeta está en iCloud (Documentos), aparecen copias « 2» que rompen git y la compilación.
  - **En git:** mueve las referencias «main 2» que aparezcan en `.git/refs` a otra carpeta; no las borres.
  - **En la compilación:** usa un `rexi-backend/Directory.Build.props` solo local, que debe ir en `.git/info/exclude`:
    ```xml
    <PropertyGroup><DefaultItemExcludes>$(DefaultItemExcludes);**/* 2.cs</DefaultItemExcludes></PropertyGroup>
    ```
- Un servidor de Next con `"use client"` no puede importar constantes de un archivo de cliente: llega un proxy, no el valor. Por eso la tabla de roles vive en `superficies.ts`.
