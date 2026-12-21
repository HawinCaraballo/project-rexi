# Design

## Context

Las zonas y reservas viven en el esquema `bookings` (#38, #39): `BookingZone`, `Booking`, reglas de bloqueo por mora y plazo de cancelación. No hay valores monetarios. La cuota (`Fee`) ya tiene columnas por concepto y `AccountBuilder` arma la cuenta de cada unidad.

## Goals / Non-Goals

**Goals**
- Canon opcional por zona, congelado en la reserva y cobrado en la cuota.

**Non-Goals**
- Cobro inmediato por pasarela (ver `pago-en-linea-pse`).
- Depósito de garantía y devolución (diferido).
- Tarifas por horario, por invitados o por tipo de residente.

## Decisions

1. **Columna `canon_amount` en `booking_zones` y `booking_fee_amount` en `bookings`:** la reserva copia el canon al crearse. Cero significa sin cobro.
2. **Cobro vía cuota, no en línea:** evita depender de una pasarela y reutiliza el patrón de línea con vínculo. *Supuesto.*
3. **Línea nueva `zone_fee_amount` en `Fee`** y vínculo `fee_id` en la reserva; se cobra cuando la reserva terminó (fecha de fin pasada) y el estado es aprobada. Anular el borrador libera las reservas.
4. **Cancelación:** dentro del plazo no genera cobro; fuera del plazo (si el reglamento lo cobra) queda como pregunta abierta.
5. **API y permisos:** `PUT booking-zones/{id}` ya existe; agrega `canonAmount`. Residente: el valor sale en la disponibilidad y la reserva. DTOs `sealed record`, CQRS con MediatR 12, `Result` → ProblemDetails.
6. **Concurrencia:** el bloque ya gana con un índice único parcial; el canon se congela en la misma transacción.

## Risks / Trade-offs

- [Reserva aprobada que no se usó] → se cobra igual; la administración puede anular el canon (pregunta abierta).
- [Tres cambios tocan `Fee`] → coordinar migraciones en el orden de implementación.

## Migration Plan

Migración aditiva con valor por defecto 0. Las zonas y reservas existentes quedan sin canon.

## Open Questions

- ¿Se cobra la cancelación tardía o la ausencia?
- ¿Hay depósito de garantía?
- ¿El canon es por reserva, por hora o por persona?
- ¿Quién puede condonar un canon?
