# Proposal

## Why

`agent.md` pide poder agregar una cuota extraordinaria para una fecha específica y sumarla a la cuota de administración en esa fecha. Hoy `Fee` ya tiene la columna `ExtraordinaryAmount`, pero `FeeCalculator` la deja siempre en 0 («llegan en sus propios PR») y no existe forma de definir una cuota extraordinaria. Es un pendiente que no depende de un proveedor externo.

> **Estado de alcance (Supuesto):** la extraordinaria no tiene ticket ni `.feature` en `docs/producto`. Se deja especificada como *Supuesto* y no se implementa hasta que el CEO la apruebe (ver «Open Questions» en `design.md`).

## What Changes

- La administración **define una cuota extraordinaria**: nombre, motivo, valor total a repartir (o valor fijo por unidad), forma de reparto y la fecha en que se cobra.
- Al **generar la cuota del periodo** que contiene esa fecha, cada unidad recibe su parte en la columna `ExtraordinaryAmount` y el detalle muestra el nombre.
- La administración puede **editar o cancelar** una extraordinaria mientras no se haya cobrado en una cuota enviada.
- Pantallas: lista y formulario en la administradora; el residente la ve como línea en Mi cuenta y en el recibo.
- **No es breaking:** las cuotas de periodos sin extraordinaria no cambian.

## Capabilities

### New Capabilities
- `extraordinary-fees`: definición, reparto y cobro de cuotas extraordinarias dentro de la cuota de administración.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo `Finance` (esquema existente): entidad `ExtraordinaryCharge` y su detalle por unidad; `FeeCalculator` y `FeeCommands` dejan de fijar `Extraordinary` en 0. Migración. Endpoints bajo `api/v1/complexes/{id}/extraordinary-fees`.
- **Cuenta y recibo:** `AccountBuilder`, `MyAccount` y el recibo muestran la línea con su nombre.
- **Frontend:** `modules/finance` con lista y formulario; textos en `es.json` y `en.json`.
- **Coordinación:** comparte con `agregar-multas` y `canon-zonas-comunes` la forma de agregar una línea a la cuota (ver `design.md`).
- **Legal:** Ley 675 exige que la asamblea apruebe las extraordinarias; el sistema solo guarda la referencia al acta (*Supuesto*).
