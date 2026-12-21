# Proposal

## Why

La investigación de `agent.md` incluye gestión de mantenimiento: solicitudes, seguimiento de tickets, asignación a proveedores, historial de intervenciones y mantenimiento preventivo. Hoy hay PQRS (#41) para peticiones y quejas, pero **no hay tickets de mantenimiento** de zonas comunes ni agenda de mantenimiento preventivo.

> **Estado de alcance (Supuesto):** no hay ticket en `docs/producto`. No se implementa hasta que el CEO apruebe el alcance.

## What Changes

- Residentes y administración **crean solicitudes** de mantenimiento (zona común, descripción, foto opcional).
- La administración **clasifica, asigna a un proveedor y cambia el estado** (nuevo, asignado, en curso, resuelto, cerrado) con bitácora.
- Un **directorio de proveedores** simple (nombre, especialidad, contacto).
- **Mantenimiento preventivo:** tareas programadas con periodicidad que generan tickets al llegar su fecha.
- **Historial** de intervenciones por zona o activo.
- **No es breaking.**

## Capabilities

### New Capabilities
- `maintenance-tickets`: solicitud, asignación, seguimiento e historial de tickets de mantenimiento y proveedores.
- `preventive-maintenance`: tareas periódicas que crean tickets automáticamente.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo nuevo `Maintenance` con esquema `maintenance` (migración); worker diario para el preventivo; fotos por `IStorageService`.
- **Relación con PQRS:** una solicitud de mantenimiento es de áreas comunes; lo de una unidad sigue siendo PQRS (a confirmar).
- **Frontend:** `modules/maintenance` con bandeja, ticket y proveedores; textos en `es.json` y `en.json`.
- **Avisos:** vía `centro-notificaciones` (hoy log).
