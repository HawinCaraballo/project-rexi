# Design

## Context

Ver `proposal.md` (Why). El backend es un monolito modular (.NET 10, EF Core, PostgreSQL con un esquema por módulo, MediatR/CQRS, `Result` hacia ProblemDetails). Ya existen las piezas que esta función reutiliza:

- **Portería** (`api/v1/gate`, rol vigilante) y su bitácora.
- **Cuotas** (`FeeCalculator`, `FeeAmounts`, entidad `Fee`, envío con `ReceiptDispatcher`, anulación del borrador). El cálculo ya trae columnas de extraordinaria e interés de mora; no tiene multas.
- **Plazos en días hábiles de Colombia** (`ColombiaHolidays`, `PqrsRules`) y trabajadores programados (`PqrsDeadlinesWorker`).
- **Archivos** con `IStorageService` (evidencia y soporte de apelación).
- **Avisos**: cada módulo tiene su notificador que solo escribe en el log (`Log*Notifier`); la entrega real es *Dato pendiente*.
- **Quién ve qué en una unidad**: los residentes sin retirar de la unidad ven lo de la unidad (como PQRS y visitas).

`docs/producto` no define multas: todo lo de este diseño es *Supuesto* hasta que el CEO apruebe el alcance.

## Goals / Non-Goals

**Goals:**
- Un ciclo de vida claro y auditable: propuesta, decisión, apelación, firmeza y cobro.
- Cobrar las multas en la cuota sin romper el cálculo ni el envío de recibos existentes.
- Dejar el aviso al residente especificado, sin depender de un proveedor aún no elegido.

**Non-Goals:**
- Catálogo de faltas y tarifas del reglamento (el valor lo fija la administración al aprobar).
- Interés de mora sobre multas, pago parcial de una multa o fraccionarla.
- Entrega real de avisos por correo o app (*Dato pendiente*).
- Multas a personas sin unidad (visitantes) o a zonas comunes.
- Reportes de multas (se podrán sumar al informe de asamblea más adelante).

## Decisions

### 1. Módulo y esquema propios
Un módulo `Fines` con esquema `fines` (tablas `fines`, `fine_events`) siguiendo la arquitectura limpia del resto. La multa guarda `unit_id` y los ids del vigilante y de la administradora, sin dependencias de entidades de otros módulos más allá de la unidad.
*Alternativa:* meterlo en `Gate` o `Finance`. Se descarta: el ciclo de vida es propio y toca tres roles; mantenerlo aparte permite separarlo después.

### 2. Máquina de estados
```
 Por aprobar --aprobar(valor)--> Aprobada --vence plazo--> Firme --enviar cuota--> Cobrada
     |                              |  \                     ^
     |rechazar(motivo)              |   \apelar              |rechazar apelación
     v                              |    v                   |
  Rechazada                         |  En apelación ---------+
                                    |        \
                                    |         \aceptar apelación
                                    v          v
                                 Anulada    Sin efecto
```
`Anulada` también sale de `Firme`. Los estados finales (`Rechazada`, `Sin efecto`, `Anulada`, `Cobrada`) no se editan. Cada transición escribe un evento en `fine_events` (quién, cuándo, motivo) en la misma transacción; el estado actual vive en la multa para poder filtrar en SQL.
*Alternativa:* derivar el estado de los eventos. Se descarta por costo de las listas filtradas y paginadas.

### 3. El valor lo fija la administración (Supuesto)
El vigilante propone con la falta y la descripción; el valor se pone al aprobar. Así el vigilante no decide dinero y no hace falta un catálogo de tarifas en este cambio.
*Alternativa:* catálogo de faltas con tarifa en las reglas del conjunto (E09). Queda como mejora futura; añadiría dependencia con E09.

### 4. Cobro como una línea de la cuota
Se agrega `fine_amount` a `Fee` y a `FeeAmounts` junto a la extraordinaria. El cálculo suma las multas `Firme` de la unidad al generar el borrador, y las deja ligadas a esa cuota (`fee_id`) para no duplicarlas. Al enviar los recibos pasan a `Cobrada`; al anular el borrador se sueltan y vuelven a `Firme`.
*Alternativa:* cargo aparte con su propio recibo. Se descarta: `agent.md` pide «cobradas en la cuota» y el recibo y Mi cuenta ya muestran las líneas de la cuota.
El ajuste manual de la cuota que hoy existe no cambia: opera sobre el total.

### 5. Plazo de apelación de 5 días hábiles (Supuesto)
Se cuenta con `ColombiaHolidays` desde la aprobación. Un trabajador (como `PqrsDeadlinesWorker`) pasa a `Firme` las vencidas sin apelación; además la validación se hace al leer o al intentar apelar, para que no dependa de que el trabajador haya corrido. Mismo supuesto de una sola instancia que ya aplica a los otros trabajadores.

### 6. Quién apela y quién ve
Cualquier residente sin retirar de la unidad ve y apela, igual que PQRS. Una multa es de la **unidad**, no de una persona; la cuota también es de la unidad.
*Alternativa:* multar a una persona. Se descarta: la cuota y el cobro son de la unidad y `agent.md` dice «propietarios o arrendatarios» sin distinguir.

### 7. Archivos y avisos
Evidencia del vigilante y soporte de la apelación se guardan con `IStorageService` (límite de 10 MB y los mismos formatos que los comprobantes, *Supuesto*). Los avisos usan un `LogFineNotifier` con el mismo patrón que los otros módulos; cuando exista el proveedor se cambia la implementación sin tocar los casos de uso.

### 8. API y permisos
- `api/v1/gate/fines` (vigilante): proponer y ver las propias.
- `api/v1/complexes/{id}/fines` (administradora): lista paginada con filtros y contador, detalle con historial, aprobar, rechazar, anular, bandeja de apelaciones y resolverlas.
- `api/v1/me/fines` (residente): lista, detalle y apelar.

Convenciones (revisadas con `dotnet-webapi`, ajustadas a lo que ya hace el repositorio):
- **Controladores con `[ApiController]` y una política por superficie** (`Policies.ManageComplex`, `Policies.Resident`, vigilante), como `PqrsController`. No se mezclan minimal APIs: la skill pide mantener el estilo del proyecto.
- **DTOs como `sealed record`** con `<summary>` XML, fechas en `DateTimeOffset` y enums como texto (el repo ya serializa enums con `JsonStringEnumConverter` en camelCase). Nunca se exponen entidades.
- **Códigos de estado:** proponer responde `201 Created` con `Location` al detalle (`CreatedAtAction`, como `ComplexesController`; por eso la superficie de portería también expone `GET {id}`). Las acciones (aprobar, rechazar, anular, apelar, resolver) responden `204` como las de PQRS, y `409` si el estado ya cambió. `404` cuando la multa no es de su conjunto o de su unidad.
- **`CancellationToken`** en cada acción y reenviado al caso de uso y a EF Core.
- **Metadata OpenAPI** (`Scalar` ya está en el proyecto): `ProducesResponseType` y `<summary>` en cada acción.
- **Errores** en español, listos para mostrar, con `code` estable para el frontend, por `ToProblem` (ProblemDetails).
- **Capa de servicio:** el equivalente en este repo es el caso de uso MediatR + repositorio; se mantiene (manda `CLAUDE.md`).

### 9. Datos y consultas (revisado con `optimizing-ef-core-queries`)
- **Listas con proyección, sin seguimiento:** las listas de la administradora, del residente y de la bandeja de apelaciones hacen `Select` a un DTO en **una sola consulta** (con el nombre de la unidad, la torre y quién propuso), sin cargar entidades ni recorrer navegaciones: sin N+1 y sin `AsNoTracking` que añadir.
- **Paginación con orden estable y único:** se mantiene `PagedResult` (página y total) que ya usan las otras listas, porque la pantalla pide total y filtros. El orden es siempre `(created_at, id)`, nunca solo la fecha, para que las páginas no se repitan ni salten. La paginación por cursor no aplica: el volumen es bajo y la interfaz necesita el total.
- **Índices por carga real:** `(complex_id, status, created_at, id)` para la bandeja y el contador; `(unit_id, status)` para Mi cuenta y la generación de cuotas; índice único parcial de `fee_id`. Se verifica con el plan de cada consulta, sin índices genéricos.
- **Concurrencia optimista con `xmin`** en `Fine` (como `StructureImport`): dos decisiones a la vez sobre la misma multa dejan una sola; la otra recibe `DbUpdateConcurrencyException` y se traduce a 409.
- **Escrituras con seguimiento, no `ExecuteUpdate`:** el paso a «Firme» del trabajador, el ligado a la cuota y el soltado al anular el borrador cambian el estado **y** escriben su evento de historial; `ExecuteUpdateAsync` no escribe el evento y no revisa `xmin`. Se hacen por lotes acotados con un solo `SaveChanges`, en la misma transacción que la generación de la cuota.
- **Valor en pesos** con el mismo tipo y redondeo que `Fee` (`FeeCalculator.Pesos`).

### 10. Frontend
Módulo `modules/fines` con servicios y consultas (TanStack Query) y pantallas con los componentes de `src/components/ui/`: portería (proponer), administradora (bandeja, detalle, apelaciones) y residente (mis multas y apelar). Los textos van en `es.json` y `en.json` por espacio de nombres; los que el prototipo no trae se escriben con la guía de UX writing.

### Qué de las skills no se aplica
`dotnet-best-practices` es una plantilla de otra solución: pide MSTest con Moq, `ResourceManager` para mensajes y Semantic Kernel. Este repositorio usa **xUnit con NSubstitute**, errores en español dentro de cada caso de uso y no usa IA en este módulo; se mantiene lo del repo. Sí se aplica de esa skill: comentarios XML en lo público, constructores primarios, `async` con `CancellationToken`, registro estructurado y pruebas de éxito y de fallo con AAA. De `dotnet-webapi` no se crea una capa de servicios aparte (ver la sección 8).

## Risks / Trade-offs

- **Alcance no aprobado por el CEO** → no se implementa hasta su respuesta; la especificación queda lista.
- **Debido proceso y topes legales (Ley 675, art. 59)** → el valor sin tope y el plazo de 5 días son *Supuesto*; se confirman con el abogado antes de producción.
- **Doble cobro** → la multa guarda `fee_id` con índice único parcial sobre las no soltadas, y el envío es idempotente (ya lo es). Prueba de concurrencia incluida en las tareas.
- **Cuota anulada y regenerada** → al soltar las multas pueden cambiar de cuota; es el comportamiento buscado.
- **Aviso solo al log** → el residente no se entera fuera de la app hasta que haya proveedor; la pantalla muestra siempre las multas y el plazo.
- **Trabajador único** → si hay varias instancias, dos podrían pasar la misma multa a `Firme`; la transición es idempotente por estado.

## Migration Plan

1. Migración `Fines` (esquema, tablas, índices) y migración `FeeFineAmount` (columna con valor 0 por defecto; las cuotas existentes no cambian).
2. Se despliega con el módulo sin datos: ninguna multa existe hasta que un vigilante la proponga.
3. Reversa: las tablas de `fines` se pueden dejar vacías; la columna `fine_amount` en 0 no afecta nada. No hay datos que migrar.

## Open Questions

- ¿Hay un valor máximo por multa o una escala por tipo de falta que el abogado quiera imponer? (No cambia la spec: es una validación adicional.)
- ¿La administradora puede proponer multas directamente, sin pasar por el vigilante? (Hoy no: solo el vigilante propone.)
- ¿Se agrega «Multas» al informe de asamblea? (Fuera de este cambio.)
