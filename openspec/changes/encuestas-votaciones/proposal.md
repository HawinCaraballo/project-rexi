# Proposal

## Why

La investigación de `agent.md` incluye «encuestas y votaciones» dentro de la comunicación con residentes. Hoy el sistema tiene comunicados (#40) y PQRS (#41), pero no hay forma de consultar la opinión de los residentes ni de votar una decisión.

> **Estado de alcance (Supuesto):** no hay ticket en `docs/producto`. Las encuestas son **consultivas, no vinculantes**; una votación con efecto legal en asamblea (Ley 675: quórum y coeficientes) queda fuera hasta que el abogado defina cómo se valida. No se implementa hasta que el CEO apruebe el alcance.

## What Changes

- La administración **crea una encuesta** con pregunta, opciones, audiencia y fecha de cierre.
- Cada unidad **vota una vez** (el voto es de la unidad, no de la persona) mientras la encuesta esté abierta.
- Al cerrar, todos ven los **resultados agregados**; el voto individual no se muestra a nadie.
- La administración puede **cerrar antes de tiempo** o **cancelar** una encuesta.
- Pantallas: lista, nueva y resultados (administradora); lista y votar (residente).
- **No es breaking.**

## Capabilities

### New Capabilities
- `surveys`: creación, votación por unidad, cierre y resultados agregados de encuestas.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo nuevo `Surveys` con esquema `surveys` (migración); endpoints bajo `api/v1/complexes/{id}/surveys` y `api/v1/me/surveys`; worker que cierra al vencer.
- **Avisos:** al publicar y al cerrar, mediante `centro-notificaciones` (hoy solo log).
- **Frontend:** `modules/surveys`; textos en `es.json` y `en.json`.
- **Legal:** el valor de un voto como acta de asamblea no está definido (*Dato pendiente*).
