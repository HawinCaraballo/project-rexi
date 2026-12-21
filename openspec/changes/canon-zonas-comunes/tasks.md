# Tasks

> No se implementa hasta que el CEO apruebe el alcance (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Datos

- [x] 1.1 Agregar `canon_amount` a las zonas y `booking_fee_amount` y `fee_id` a las reservas; migración `ZoneFees` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración que las zonas y reservas existentes quedan en 0.
- [x] 1.2 Agregar `zone_fee_amount` a `Fee` y `FeeAmounts`; migración `FeeZoneAmount`. Verificar que las cuotas existentes mantienen su total.

## 2. Canon en zonas y reservas

- [x] 2.1 `canonAmount` en crear y editar zona con validación (> 0 o vacío). Verificar con los escenarios «Zona con canon», «Zona sin canon» y «Canon inválido».
- [x] 2.2 La reserva congela el canon al crearse; la disponibilidad lo muestra. Verificar con «Cambia el canon de la zona».

## 3. Cobro en la cuota

- [x] 3.1 `FeeCalculator` incluye el canon de reservas realizadas y sin cobrar; al anular el borrador las libera. Verificar con «Reserva realizada», «Reserva cancelada a tiempo» y «Reserva futura».
- [x] 3.2 Al enviar la cuota, marcar el canon como cobrado. Verificar con «Cuota enviada».

## 4. Frontend

- [x] 4.1 Campo de canon en Agregar/Editar zona; valor en Reservar y Mis reservas; línea en Mi cuenta; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 5. Cierre

- [x] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Confirmar el alcance con el CEO y las preguntas abiertas de `design.md`.
