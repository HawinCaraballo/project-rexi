# Tasks

> No se implementa hasta que el CEO apruebe el alcance de multas (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR (`CLAUDE.md`). Antes de programar en el backend o el frontend, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Dominio y base de datos

- [x] 1.1 Crear en `Rexi.Domain/Fines` la entidad `Fine` (unidad, falta, descripción, valor, estado, quién propuso y decidió, fechas, `fee_id`) y `FineEvent`, con la máquina de estados, `xmin` como token de concurrencia y comentarios XML en lo público. Verificar con pruebas unitarias de cada transición permitida y de las prohibidas.
- [x] 1.2 Crear el esquema `fines` con `fines` y `fine_events`, índices `(complex_id, status, created_at, id)` y `(unit_id, status)`, e índice de `fee_id` (no único: una cuota lleva varias multas; el doble cobro lo impide `xmin` y que cada multa guarda una sola `fee_id`); migración `Fines` con la columna `fine_amount` de `Fee` incluida (se crea y se muestra, sin aplicarla a una base sin aprobación). Verificado con la prueba de integración que levanta el esquema; el plan de la consulta de la bandeja con volumen real queda por revisar.
- [x] 1.3 Agregar la columna `fine_amount` (default 0) a `Fee` y `FineAmount` a `FeeAmounts`; migración `FeeFineAmount`. Las cuotas existentes mantienen su total (default 0; pruebas de cuotas en verde).

## 2. Proponer y decidir (backend)

- [x] 2.1 Caso de uso «proponer multa» (`POST api/v1/gate/fines`, multipart con foto opcional por `IStorageService`) con validación de campos y de unidad del conjunto; responde `201` con `Location` al `GET api/v1/gate/fines/{id}`. DTOs `sealed record` con `<summary>` y `DateTimeOffset`, `CancellationToken` reenviado, `ProducesResponseType`. Verificar con pruebas de integración de «Vigilante propone una multa» y de la cabecera `Location`.
- [x] 2.2 Casos de uso aprobar (valor > 0), rechazar (motivo) y anular (motivo, solo si no está cobrada) con `409` si el estado cambió, también cuando dos decisiones llegan a la vez (`DbUpdateConcurrencyException`). Verificar con pruebas de integración de «Administración decide la multa» y «Administración anula una multa».
- [x] 2.3 Lista paginada con filtros de estado y torre, contador de «Por aprobar», detalle con historial. Una sola consulta con proyección a DTO, orden `(created_at, id)`, sin N+1. Verificar con pruebas de integración de «Listado» e «Historial de la multa» y contando las consultas SQL de la lista (fijas, sin importar las filas).
- [x] 2.4 `LogFineNotifier` y su interfaz: aviso a la administración al proponer y al residente al aprobar, al resolver su apelación (aceptar o rechazar) y al anular. Verificar con pruebas que cada transición invoca el aviso una sola vez.

## 3. Residente y apelaciones (backend)

- [x] 3.1 `api/v1/me/fines`: lista y detalle solo de la unidad del residente sin retirar, ocultando «Por aprobar» y «Rechazada», con el plazo restante. Verificar con pruebas de «Residente conoce la multa» (incluye otra unidad y propietario que no vive, igual que PQRS).
- [x] 3.2 Apelar (`POST …/appeal`, motivo y soporte opcional) con plazo en días hábiles (`ColombiaHolidays`) y una sola apelación. Verificar con pruebas de «Residente apela una multa aprobada», incluido el festivo.
- [x] 3.3 Bandeja de apelaciones y resolver (aceptar → «Sin efecto», rechazar → «Firme», motivo obligatorio). Verificar con pruebas de «Administración resuelve la apelación» y «Plazo de apelación detenido».
- [x] 3.4 Trabajador que pasa a «Firme» las aprobadas con plazo vencido y sin apelación, idempotente. Por lotes acotados con un solo `SaveChanges` que escribe también el evento de historial (no `ExecuteUpdateAsync`). Verificar con una prueba de integración con reloj controlado y otra de dos ejecuciones seguidas.

## 4. Cobro en la cuota (backend)

- [x] 4.1 `FeeCalculator` y la generación del borrador suman las multas «Firmes» de la unidad y las ligan a la cuota (`fee_id`). Se hace con seguimiento y en la misma transacción que el borrador. Verificar con pruebas de «Las multas firmes se cobran en la cuota», incluida la unidad sin multas con el total sin cambio.
- [x] 4.2 Al enviar los recibos las multas pasan a «Cobrada»; al anular el borrador se sueltan a «Firme». Verificar con pruebas de «Una multa se cobra una sola vez», con una prueba de concurrencia sobre el índice único.
- [x] 4.3 `AccountBuilder`, Mi cuenta y el recibo muestran la línea «Multas» con el detalle. Verificar con pruebas de «Las multas se ven en la cuenta y el recibo» y de «La multa no genera interés por sí sola».

## 5. Contrato de la API

- [x] 5.1 Crear `rexi-backend/src/Rexi.API/Fines.http` con una petición por endpoint (felices y de error: unidad inexistente, estado ya cambiado, plazo vencido) y comprobar que el documento OpenAPI lista los endpoints nuevos con su resumen. Verificar ejecutando las peticiones contra la API local y abriendo `/openapi/v1.json`.

## 6. Frontend

- [x] 6.1 Módulo `modules/fines` (servicios, consultas, tipos) y textos en `es.json` y `en.json` por espacio de nombres. Verificar con `npx next build` y las pruebas del módulo.
- [x] 6.2 Portería: formulario «Proponer multa» (unidad, falta, descripción, foto) con los componentes de `src/components/ui/`. Verificar con `npm run check` (layout a 390/768/1280, foco, axe).
- [x] 6.3 Administradora: bandeja de multas con filtros y paginación, detalle con historial, aprobar con valor, rechazar y anular con motivo, y bandeja de apelaciones. Verificar con `npm run check` y los estados vacío, carga y error.
- [x] 6.4 Residente: «Mis multas», detalle con el plazo y «Apelar», y la línea «Multas» en Mi cuenta. Verificar con `npm run check` y revisión del texto al 200 %.
- [x] 6.5 Estados siempre en chip y una sola tarjeta destacada por pantalla, según `specs.md`. Verificar con `npm run check` (tokens y consistencia).

## 7. Cierre

- [x] 7.1 Agregar el seed de ejemplo (multas en cada estado, datos inventados) y actualizar `docs/TRASPASO.md` con lo construido y los *Supuesto* y *Dato pendiente*. Verificar que el seed corre en limpio y que `dotnet test` y `npm run check` pasan.

## Workflow follow-up

- Confirmar con el CEO el alcance de multas antes de empezar el grupo 1.
- Confirmar con el abogado el plazo de apelación, el valor máximo y el debido proceso (Ley 675, art. 59).
- Cuando exista proveedor de correo o app, reemplazar `LogFineNotifier`.
