# Design

## Context

No hay biblioteca de documentos del conjunto ni IA. `agent.md` propone Azure OpenAI y pgvector. Los adjuntos de comunicados usan `IStorageService` (disco local; producción en Blob, pendiente). PostgreSQL es el único almacén de datos.

## Goals / Non-Goals

**Goals**
- Biblioteca versionada de documentos y un bot que responde con citas, o dice que no sabe.

**Non-Goals**
- Asesoría legal ni interpretación de la Ley 675.
- Responder sobre datos de residentes (cuotas, vehículos).
- Documentos en otros formatos distintos de PDF en el primer corte.

## Decisions

1. **Módulo `Knowledge`**, esquema `knowledge`: `documents`, `document_versions`, `document_chunks` (texto, página, sección, `embedding vector(N)`) y `unanswered_questions`. Extensión `vector` en la migración.
2. **Indexación asíncrona:** extraer texto del PDF, dividir en fragmentos de ~500 tokens con solape, generar embeddings y guardar; estado por documento. La librería de extracción está por elegir (*Dato pendiente*).
3. **Recuperación:** búsqueda por similitud (`<=>`) con índice HNSW filtrada por `complex_id` y versión vigente; se envían los mejores 5 fragmentos al modelo.
4. **Aislamiento por conjunto:** toda consulta vectorial filtra por `complex_id`; pruebas de integración verifican que no se mezclan conjuntos.
5. **Respuesta con citas y rechazo:** el modelo recibe solo los fragmentos y la instrucción de responder únicamente con ellos; si la similitud máxima está bajo un umbral, no se llama al modelo y se responde «No lo encontré».
6. **Defensa ante inyección:** el texto del residente y de los documentos se trata como datos; el prompt del sistema no se modifica por contenido de usuario.
7. **Costos y límites:** límite de preguntas por usuario por día y registro del uso; llaves por variables de entorno o Key Vault.
8. **API:** `api/v1/complexes/{id}/documents` (administradora), `api/v1/me/documents` y `POST api/v1/me/assistant/questions`; DTOs `sealed record`; CQRS con MediatR 12.

## Risks / Trade-offs

- [`pgvector` puede no estar disponible en la base administrada] → verificar antes; alternativa: servicio de búsqueda aparte.
- [Alucinaciones] → solo fragmentos recuperados, umbral de similitud y citas.
- [PDF escaneados] → estado «Con error»; OCR queda diferido.
- [Costo por pregunta] → límite diario y fragmentos acotados.

## Migration Plan

Migración aditiva con esquema y extensión nuevos. La biblioteca se despliega primero; el bot se activa por configuración cuando haya proveedor.

## Open Questions

- ¿Azure OpenAI con qué región y modelo de embeddings?
- ¿`pgvector` está permitido en la base de producción?
- ¿Se necesita OCR para documentos escaneados?
- ¿Qué límite diario de preguntas por usuario?
