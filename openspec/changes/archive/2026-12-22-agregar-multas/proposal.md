# Proposal

## Why

`agent.md` pide que los vigilantes puedan proponer multas por incumplir las normas de convivencia, que la administración las apruebe, que el residente pueda apelar y que lo aprobado se cobre en la cuota de administración. Hoy no existe nada de esto: el backend no tiene módulo de multas y el cálculo de la cuota (`FeeCalculator`) no tiene un concepto para cobrarlas. Es el primer pendiente de `agent.md` que no depende de un proveedor externo (correo, PDF, QR, PIN).

> **Estado de alcance (Supuesto):** las multas no aparecen en `docs/producto` (tickets ni `.feature`). Según `CLAUDE.md`, lo que no tiene fuente se marca *Supuesto* y lo bloqueado por una pregunta abierta no se implementa hasta que el CEO la responda. Este cambio deja la especificación lista; **no se implementa hasta que el CEO apruebe el alcance** (ver «Preguntas abiertas» en `design.md`).

## What Changes

- Nuevo flujo de vida de una multa: el vigilante la **propone**, la administración la **aprueba o rechaza**, el residente la **recibe** y puede **apelar**, y la administración **acepta o rechaza la apelación**.
- Una multa aprobada (o con apelación rechazada) se **cobra como una línea de la cuota** de la unidad, junto a la base, el parqueadero, el depósito y la extraordinaria.
- La administración puede **anular** una multa aprobada que todavía no se cobró.
- Aviso al residente en cada paso relevante: queda como requisito, y la entrega real por app o correo es *Dato pendiente* (hoy todos los avisos del sistema solo quedan en el log).
- Pantallas: portería (proponer), administradora (bandeja y decisión) y residente (ver, apelar).
- **No es breaking:** la cuota de las unidades sin multas no cambia.

## Capabilities

### New Capabilities
- `fines`: ciclo de vida de la multa desde que el vigilante la propone hasta que la administración la aprueba, rechaza o anula, con su bitácora y los avisos al residente.
- `fine-appeals`: apelación del residente contra una multa aprobada y su resolución por la administración.
- `fine-billing`: cobro de las multas en la cuota de administración de la unidad y su efecto en la cuenta (saldo, mora y recibo).

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. Las reglas de cuotas hoy viven en docs/producto y en el código; este cambio no modifica un spec de OpenSpec. -->

## Impact

- **Backend (`rexi-backend/`):** módulo nuevo `Fines` en `Rexi.Domain`, `Rexi.Application` e `Rexi.Infrastructure` con esquema propio `fines` (migración). Endpoints bajo `api/v1/gate/fines`, `api/v1/complexes/{id}/fines` y `api/v1/me/fines`.
- **Finanzas:** `FeeCalculator`, `FeeAmounts` y la entidad `Fee` suman una columna de multas (migración); `AccountBuilder` y el recibo la muestran.
- **Portería y reglas:** el vigilante necesita el permiso de proponer; las reglas del conjunto (E09) pueden definir tipos de falta (*Supuesto*, ver design).
- **Frontend (`rexi-frontend/`):** módulo nuevo `modules/fines` y pantallas en `porteria`, `administradora` y `residente`, con textos en `es.json` y `en.json`.
- **Dependencias externas:** ninguna nueva. El aviso por correo o app depende del proveedor pendiente (*Dato pendiente*).
- **Legal:** el valor máximo y el debido proceso de las sanciones lo confirma el abogado (Ley 675, art. 59); hasta entonces, *Supuesto*.
