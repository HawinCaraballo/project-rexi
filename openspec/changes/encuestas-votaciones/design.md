# Design

## Context

Hay comunicados con audiencia y lecturas (`Announcements`, #40) y un trabajador que publica a su hora (`ScheduledAnnouncementsWorker`). El vínculo residente–unidad (`UnitResident`, `residents`) dice quién vive en cada unidad. No hay votaciones.

## Goals / Non-Goals

**Goals**
- Encuesta consultiva con un voto por unidad, resultados agregados y cierre automático.

**Non-Goals**
- Votación de asamblea con efecto legal (quórum, coeficientes, acta).
- Voto delegado o poder.
- Encuestas abiertas con texto libre.

## Decisions

1. **Esquema `surveys`:** `surveys`, `survey_options` y `survey_votes` con índice único `(survey_id, unit_id)`; cambiar el voto actualiza esa fila.
2. **Voto secreto:** la fila guarda la unidad para evitar duplicados, pero ningún endpoint devuelve quién votó qué; los resultados son conteos.
3. **Un voto por unidad, no por persona:** coincide con la práctica de propiedad horizontal. Votos ponderados por coeficiente quedan como pregunta abierta.
4. **Audiencia** reutiliza el alcance de comunicados (todo el conjunto o torre) y deja fuera a retirados.
5. **Cierre con worker** cada minuto, mismo patrón que los comunicados programados (*Supuesto:* una sola instancia).
6. **API:** `api/v1/complexes/{id}/surveys` (crear, listar, detalle, cerrar, cancelar) y `api/v1/me/surveys` (lista, votar); DTOs `sealed record`; CQRS con MediatR 12; `409` si ya cerró.
7. **Concurrencia:** `xmin` en la encuesta para no aceptar un voto en la ventana del cierre.

## Risks / Trade-offs

- [Se confunde una encuesta con una votación legal] → el texto de la pantalla dice «Consulta no vinculante».
- [Un residente cambia su voto varias veces] → solo cuenta el último; sin historial para proteger el secreto.
- [Unidad con varios votantes] → el último voto de la unidad prevalece.

## Migration Plan

Migración aditiva con esquema nuevo.

## Open Questions

- ¿Los votos se ponderan por coeficiente?
- ¿Encuesta anónima total o la administración puede ver quién participó?
- ¿Se permite texto libre o solo opciones?
- ¿Cómo se valida una votación con efecto legal?
