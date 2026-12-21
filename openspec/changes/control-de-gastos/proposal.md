# Proposal

## Why

`agent.md` pide reportes con los recaudos de administración y los **gastos comunes por mes** para la asamblea, y que sirvan de base para los estados financieros; la investigación suma presupuestos, control de gastos y fondo de reserva. Hoy existe el informe de asamblea con recaudo y cartera (#42), pero **no hay forma de registrar gastos**, ni presupuesto ejecutado, ni fondo de reserva.

> **Estado de alcance (Supuesto):** los gastos no tienen ticket en `docs/producto`. Se deja como *Supuesto* y no se implementa hasta que el CEO apruebe el alcance. Los estados financieros formales los define el contador.

## What Changes

- La administración **registra gastos** por categoría, proveedor, fecha, valor y soporte (factura).
- El conjunto tiene un **presupuesto anual por categoría** y se compara con lo ejecutado cada mes.
- Un **fondo de reserva** (porcentaje o valor) que se alimenta de lo recaudado.
- El **informe de asamblea** suma una sección de gastos y ejecución del presupuesto.
- **No es breaking:** el informe actual no cambia mientras no haya gastos («Sin datos»).

## Capabilities

### New Capabilities
- `common-expenses`: registro de gastos con su soporte, categorías y presupuesto por categoría.
- `expense-reports`: reportes mensuales de gastos, ejecución del presupuesto, fondo de reserva y su sección en el informe de asamblea.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo nuevo `Expenses` con esquema `expenses` (migración); `Reports` suma una sección al informe de asamblea; soporte por `IStorageService`.
- **Frontend:** pantallas de gastos y presupuesto en la administradora; sección en A7 Informe de asamblea.
- **Dependencias:** almacenamiento definitivo de archivos (*Dato pendiente*: Azure Blob) y el contador para el formato de estados financieros.
