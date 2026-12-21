# Design

## Context

No hay módulo de IA en el backend. `agent.md` propone Azure OpenAI. PQRS y comunicados dan el patrón de bandeja, estados, adjuntos y avisos. Los avisos hoy solo van al log.

## Goals / Non-Goals

**Goals**
- Reporte manual de novedades con bandeja por prioridad.
- Triage de IA como ayuda, siempre revisable, con respaldo sin IA.

**Non-Goals**
- Reportar a entidades externas (ver `reportes-emergencia-ia`).
- Decisiones automáticas sin revisión humana.
- Entrenar modelos propios.

## Decisions

1. **Módulo `Incidents`**, esquema `incidents`: `incidents`, `incident_events`, y columnas `category`, `priority`, `priority_source` (`ai`, `rules`, `person`), `ai_explanation`.
2. **`ITriageService`** con tres implementaciones: IA (Azure OpenAI), reglas por palabras clave y `None`; se elige por configuración.
3. **Minimización de datos:** al modelo solo va el texto y la ubicación genérica; se quitan nombres, documentos y teléfonos con un filtro previo. *Supuesto.*
4. **Clasificación asíncrona con tiempo límite de 10 s**, reintento en segundo plano y respaldo para no bloquear el reporte.
5. **La persona manda:** la prioridad sugerida es editable; se guarda la sugerencia original para medir el acierto.
6. **Salida estructurada:** el modelo responde un JSON con categoría, prioridad y explicación; se valida con un esquema y se descarta si no cumple.
7. **API:** `api/v1/me/incidents` y `api/v1/complexes/{id}/incidents`; DTOs `sealed record`; CQRS con MediatR 12; paginación con proyección única. Llaves del modelo solo por variables de entorno o Key Vault.

## Risks / Trade-offs

- [El modelo clasifica mal una emergencia] → siempre aviso «llama al 123», revisión humana y las reglas de palabras clave como piso mínimo (gas, incendio, humo).
- [Datos personales a un tercero] → minimización, aviso en el formulario, contrato con el proveedor.
- [Costo por uso] → texto corto, límite por usuario y por día.

## Migration Plan

Migración aditiva. Se despliega primero el reporte manual; la IA se activa por configuración.

## Open Questions

- ¿Azure OpenAI y qué región? ¿El contrato permite datos de residentes?
- ¿Qué categorías y prioridades usa la administración?
- ¿Quién recibe los avisos urgentes fuera de horario?
- ¿Se miden los aciertos de la IA?
