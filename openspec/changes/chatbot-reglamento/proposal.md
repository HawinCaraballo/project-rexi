# Proposal

## Why

`agent.md` pide que cada conjunto tenga sus normas de convivencia y otros documentos, y un **bot que responda cualquier pregunta sobre esos documentos** para propietarios y arrendatarios (RAG con Azure OpenAI y pgvector). Hoy el sistema no guarda documentos del conjunto (solo adjuntos sueltos de comunicados) ni tiene búsqueda semántica ni IA.

> **Bloqueado por una decisión externa:** necesita un modelo de lenguaje y embeddings (Azure OpenAI), la extensión `pgvector` en PostgreSQL y almacenamiento definitivo de archivos (Azure Blob, *Dato pendiente*). La **biblioteca de documentos** no depende de IA y puede ir primero. No se implementa hasta que se apruebe el alcance.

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
- **Infraestructura:** PostgreSQL con `pgvector` (verificar en Azure Database for PostgreSQL), almacenamiento de archivos, llaves de IA en Key Vault.
- **Privacidad:** a la IA solo se envían fragmentos de documentos del conjunto y la pregunta, nunca datos de otros residentes.
- **Frontend:** biblioteca y chat del residente; gestión de documentos de la administradora; textos en `es.json` y `en.json`.
