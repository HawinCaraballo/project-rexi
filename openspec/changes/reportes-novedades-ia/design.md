# Design

## Context

`agent.md` propone Azure OpenAI; ingeniería eligió la API de Gemini (2026-12-22, `docs/architecture/backend.md`), que ya usa el bot del reglamento. PQRS y comunicados dan el patrón de bandeja, estados, adjuntos y avisos. Los avisos hoy solo van al log.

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
2. **Reglas primero, IA después.** `ITriageService` (reglas por palabras clave o `None`) corre siempre dentro del servidor; `IAiTriageService` (Gemini) mejora el resultado. Lo que las reglas ya marcan «Urgente» no se le pregunta a la IA: avisa al instante y es el piso mínimo. Se elige con `Triage:Provider` (`rules` por defecto, `none` o `gemini`); la llave del bot sola no activa la IA, porque aquí sale a un tercero lo que escriben los residentes.
3. **Minimización de datos:** al modelo solo va el texto y la ubicación genérica; se quitan correos, teléfonos, documentos, el número de la vivienda, el nombre de quien reporta y los que siguen a «señor», «vecina», «me llamo»… *Supuesto:* un nombre suelto en medio de una frase no se detecta.
4. **Clasificación asíncrona con tiempo límite de 10 s**, y respaldo para no bloquear el reporte. El reintento se guarda en la novedad (`triage_attempts`, `triage_retry_at`), así sobrevive a un reinicio: hasta 5 veces, a 1, 2, 4, 8 y 16 minutos. Se detiene si una persona la clasifica o la cierra, y `xmin` evita pisar lo que haga mientras la IA responde.
5. **La persona manda:** la prioridad sugerida es editable; se guarda la sugerencia original para medir el acierto.
6. **Salida estructurada:** el modelo responde un JSON con categoría, prioridad y explicación; se valida con un esquema y se descarta si no cumple.
7. **API:** `api/v1/me/incidents` y `api/v1/complexes/{id}/incidents`; DTOs `sealed record`; CQRS con MediatR 12; paginación con proyección única. Llaves del modelo solo por variables de entorno o Key Vault.

## Risks / Trade-offs

- [El modelo clasifica mal una emergencia] → siempre aviso «llama al 123», revisión humana y las reglas de palabras clave como piso mínimo (gas, incendio, humo).
- [Datos personales a un tercero] → minimización, aviso en el formulario, contrato con el proveedor.
- [Costo por uso] → texto corto y límite por persona cada 24 horas (`Triage:DailyLimit`, 20); pasado el límite clasifican las reglas.

## Migration Plan

Migración aditiva. Se despliega primero el reporte manual; la IA se activa por configuración.

## Open Questions

- ¿El contrato con Google permite datos de residentes y en qué región? ¿Qué aviso debe ver quien reporta (Ley 1581)? Hasta responderlo, `Triage:Provider` queda en `rules`.
- ¿Qué categorías y prioridades usa la administración?
- ¿Quién recibe los avisos urgentes fuera de horario?
- ¿Se miden los aciertos de la IA?
