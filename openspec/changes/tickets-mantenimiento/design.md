# Design

## Context

PQRS (`Pqrs`, #41) maneja peticiones, quejas y reclamos de la unidad con plazos de 15 días hábiles y cierre automático. Las zonas comunes viven en `bookings`. Los trabajadores programados siguen el patrón de `PqrsDeadlinesWorker`.

## Goals / Non-Goals

**Goals**
- Tickets de áreas comunes con proveedor, bitácora e historial; preventivo que genera tickets.

**Non-Goals**
- Órdenes de compra o pago a proveedores.
- Inventario de activos con ficha técnica completa.
- App móvil para técnicos.

## Decisions

1. **Módulo `Maintenance`**, esquema `maintenance`: `tickets`, `ticket_events`, `providers`, `preventive_tasks`.
2. **Máquina de estados** como en `agregar-multas`: nuevo → asignado → en curso → resuelto → cerrado, con reapertura del residente una vez; `xmin` para evitar condiciones de carrera (409).
3. **Zona o activo como texto con catálogo opcional** (zonas de `bookings` más «Otro»); un registro de activos formal queda diferido. *Supuesto.*
4. **Consecutivo por conjunto** (`MT-0001`) con índice único, igual que `RC-0001`.
5. **Preventivo con worker diario** y llave única `(task_id, due_date)` para no duplicar.
6. **Límite con PQRS:** lo que afecta a una sola unidad se redirige a PQRS; el formulario lo avisa. *Supuesto.*
7. **API:** `api/v1/me/maintenance` y `api/v1/complexes/{id}/maintenance` (tickets, proveedores, preventivas); DTOs `sealed record`; CQRS con MediatR 12; listas paginadas con proyección única.

## Risks / Trade-offs

- [Se solapa con PQRS] → regla clara de uso en la pantalla y revisión con el CEO.
- [Fotos de residentes] → mismo *Dato pendiente* de almacenamiento definitivo (Blob).

## Migration Plan

Migración aditiva con esquema nuevo.

## Open Questions

- ¿Un ticket de mantenimiento es distinto de una PQRS para el CEO?
- ¿Los proveedores acceden al sistema o solo la administración?
- ¿Se necesita registro de activos con garantías?
- ¿Plazos máximos de atención por prioridad?
