# Proposal

## Why

`agent.md` pide que cada conjunto tenga sus normas de convivencia y otros documentos, y un **bot que responda cualquier pregunta sobre esos documentos** para propietarios y arrendatarios (`agent.md` proponía Azure OpenAI y pgvector; ingeniería eligió **Gemini** y pgvector el 2026-12-22). Hoy el sistema no guarda documentos del conjunto (solo adjuntos sueltos de comunicados) ni tiene búsqueda semántica ni IA.

> **Desbloqueado por ingeniería (2026-12-22):** el bot usa la API de **Gemini** y `pgvector`, que está disponible en la base de producción (Supabase, versión 0.8.2). Se activa solo cuando existe la variable `Gemini__ApiKey`; sin ella la biblioteca sigue igual y el bot aparece como no disponible. El alcance y los textos siguen siendo *Supuesto* hasta que el CEO los apruebe. El almacenamiento definitivo de archivos sigue como *Dato pendiente*.

## What Changes

- La administración **sube los documentos del conjunto** (reglamento, manual de convivencia, actas) con título, versión y vigencia.
- Los residentes **consultan y descargan** los documentos vigentes.
- El sistema **indexa** cada documento en fragmentos con embeddings.
- Un **bot** responde preguntas **solo con lo que dicen los documentos**, citando el documento y la sección, y dice «No lo encontré» cuando no hay fuente.
- Se registran las preguntas sin respuesta para que la administración complete los documentos.
- **No es breaking.**

## Capabilities

### New Capabilities
- `knowledge-documents`: biblioteca de documentos del conjunto, versiones e indexación.
- `rules-chatbot`: preguntas y respuestas con citas sobre los documentos vigentes.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo nuevo `Knowledge` con esquema `knowledge` (migración, extensión `vector`); indexación en segundo plano; interfaces `IEmbeddingService` y `IAnswerService`.
- **Infraestructura:** PostgreSQL con `pgvector` 0.8 o superior (disponible en Supabase; en local y CI, imagen `pgvector/pgvector:pg17`), almacenamiento de archivos, llaves de IA en Key Vault.
- **Privacidad:** a la IA solo se envían fragmentos de documentos del conjunto y la pregunta, nunca el nombre, la unidad ni datos de otros residentes. En el nivel gratuito de Gemini, Google usa el contenido para mejorar sus productos: en producción hay que usar una llave con facturación.
- **Frontend:** biblioteca y chat del residente; gestión de documentos de la administradora; textos en `es.json` y `en.json`.
