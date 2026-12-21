# Tasks

> No se implementa hasta que el CEO apruebe el alcance (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Dominio y base de datos

- [x] 1.1 Entidades `Ticket`, `TicketEvent`, `Provider` y `PreventiveTask` con máquina de estados y `xmin`. Verificar con pruebas unitarias de transiciones permitidas y prohibidas.
- [x] 1.2 Esquema `maintenance` con consecutivo único `MT-0001` por conjunto; migración `Maintenance` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración.

## 2. Tickets

- [x] 2.1 Crear solicitud (residente y administradora) con foto por `IStorageService`; `201` con `Location`. Verificar con «Solicitud del residente» y «Sin descripción».
- [x] 2.2 Asignar, cambiar estado y bitácora con `409` en conflictos. Verificar con «Asignar a un proveedor», «Transición no permitida» y «Dos cambios a la vez».
- [x] 2.3 Vista del residente con confirmar o reabrir una vez. Verificar con «Seguir mi solicitud» y «Ticket resuelto».
- [x] 2.4 Proveedores e historial por zona. Verificar con «Historial de una zona» y «Proveedor inactivo».

## 3. Preventivo

- [x] 3.1 CRUD de tareas preventivas y worker diario con llave única por fecha. Verificar con «Llega la fecha», «Una sola vez por fecha» y «Pausar».
- [x] 3.2 Aviso 7 días antes a la administración. Verificar con «Aviso previo».

## 4. Frontend

- [x] 4.1 Bandeja, ticket, proveedores y preventivas en `modules/maintenance`; vista del residente; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 5. Cierre

- [x] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Confirmar el alcance con el CEO y el límite con PQRS.
