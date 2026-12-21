# Proposal

## Why

`agent.md` dice que algunas zonas comunes requieren un valor de canon para usarlas y otras no, y la investigación pide «gestión de pagos de reservas». Hoy las zonas y reservas (#38 y #39) no tienen ningún valor: `BookingZone` no guarda canon y una reserva no genera cobro.

> **Estado de alcance (Supuesto):** el canon no aparece en `docs/producto`. Queda como *Supuesto* y no se implementa hasta que el CEO apruebe el alcance.

## What Changes

- Cada zona puede tener un **canon** (valor por reserva) o ninguno.
- Al reservar, la reserva **guarda el canon vigente** y el residente lo ve antes de confirmar.
- El canon se **cobra en la cuota** de la unidad como una línea aparte, una vez la reserva queda aprobada y realizada.
- Si la reserva se cancela dentro del plazo, **no se cobra** (o se anula la línea si ya estaba en borrador).
- Pantallas: campo de canon en «Agregar/Editar zona», valor en Reservar y en Mis reservas, y línea en Mi cuenta.
- **No es breaking:** las zonas sin canon se comportan igual.

## Capabilities

### New Capabilities
- `common-area-fees`: canon por zona, su congelado en la reserva y su cobro en la cuota.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo `Bookings` (esquema `bookings`): columna de canon en la zona y en la reserva (migración); `Finance`: línea nueva en `Fee` y en `FeeCalculator`.
- **Frontend:** `modules/bookings` y `modules/finance`; textos en `es.json` y `en.json`.
- **Coordinación:** misma forma de línea en la cuota que `agregar-multas` y `cuota-extraordinaria`.
- **Dependencia externa:** ninguna. Pagar el canon en el momento con pasarela queda fuera (ver `pago-en-linea-pse`).
