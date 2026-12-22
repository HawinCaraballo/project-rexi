# Design

## Context

La biblioteca de documentos ya existe (primer corte). `agent.md` propone Azure OpenAI y pgvector; ingeniería eligió Gemini. Los adjuntos de comunicados usan `IStorageService` (disco local; producción en Blob, pendiente). PostgreSQL es el único almacén de datos.

## Goals / Non-Goals

**Goals**
- Biblioteca versionada de documentos y un bot que responde con citas, o dice que no sabe.

**Non-Goals**
- Asesoría legal ni interpretación de la Ley 675.
- Responder sobre datos de residentes (cuotas, vehículos).
- Documentos en otros formatos distintos de PDF en el primer corte.

## Decisions

1. **Módulo `Knowledge`**, esquema `knowledge`: `documents`, `document_versions`, `document_chunks` (texto, página, sección, `embedding vector(N)`) y `unanswered_questions`. Extensión `vector` en la migración.
2. **Indexación asíncrona:** extraer texto del PDF, dividir en fragmentos de ~500 tokens con solape, generar embeddings y guardar; estado por documento. El texto se lee con **PdfPig** (Apache 2.0, sin OCR). Cada artículo o capítulo abre un fragmento, para citar la sección; lo que pasa de 2.000 caracteres se divide con 200 de solape. Un trabajador revisa cada 20 segundos, aparta una versión a la vez y, si la IA falla, reintenta cada vez más espaciado (máximo una hora) sin perder el documento.
3. **Recuperación:** búsqueda **exacta** por similitud (`<=>`) entre los fragmentos del conjunto (`complex_id`) y la versión vigente; se envían los mejores 5 al modelo. Sin índice vectorial: HNSW es aproximado y filtra por conjunto después, y aun con `hnsw.iterative_scan` perdía los fragmentos de un conjunto pequeño (19 de 20 repeticiones con 3.000 fragmentos ajenos casi idénticos). La búsqueda exacta tarda unos 7 ms con 2.400 fragmentos. Cada versión guarda con qué modelo se indexó: al cambiarlo, se vuelve a indexar.
4. **Aislamiento por conjunto:** toda consulta vectorial filtra por `complex_id`; pruebas de integración verifican que no se mezclan conjuntos.
5. **Respuesta con citas y rechazo:** el modelo recibe solo los fragmentos y la instrucción de responder únicamente con ellos; si la similitud máxima está bajo un umbral, no se llama al modelo y se responde «No lo encontré». El modelo contesta en JSON con los fragmentos que usó; una respuesta sin una fuente válida se descarta.
6. **Defensa ante inyección:** el texto del residente y de los documentos se trata como datos; el prompt del sistema no se modifica por contenido de usuario. Las preguntas sobre los datos de otra unidad se rechazan antes de llamar a la IA.
7. **Costos y límites:** límite de preguntas por usuario por día y registro del uso; llaves por variables de entorno o Key Vault. Por defecto, 20 preguntas por persona al día (`Assistant__DailyLimit`, *Supuesto*); si la IA falla, la pregunta no se descuenta.
8. **API:** `api/v1/complexes/{id}/documents` (administradora), `api/v1/me/documents` y `POST api/v1/me/assistant/questions`; `GET api/v1/me/assistant` (disponibilidad y cupo) y `GET api/v1/complexes/{id}/assistant/unanswered`; DTOs `sealed record`; CQRS con MediatR 12. Límite: 429 con `resetsAt`; IA caída: 503.
9. **Proveedor:** Gemini por REST, detrás de `IEmbeddingService` e `IAnswerService`. Modelos por defecto `gemini-3.5-flash-lite` (respuestas) y `gemini-embedding-2` con 768 dimensiones, configurables. La llave va en la cabecera `x-goog-api-key`, nunca en la dirección ni en los registros.
10. **Anonimato de las preguntas sin respuesta:** se guarda el texto (sin correos, teléfonos, placas ni unidades) y el día; ni la persona, ni la hora, ni un identificador que las revele.

## Risks / Trade-offs

- [`pgvector` puede no estar disponible en la base administrada] → verificado en Supabase: 0.8.2.
- [Umbral de similitud sin calibrar] → `Assistant__MinSimilarity` = 0,4 es *Supuesto*: hay que ajustarlo con preguntas reales y la llave de Gemini. Si queda bajo, el modelo aún puede contestar «no está».
- [Alucinaciones] → solo fragmentos recuperados, umbral de similitud y citas.
- [PDF escaneados] → estado «Con error»; OCR queda diferido.
- [Costo por pregunta] → límite diario y fragmentos acotados.

## Migration Plan

Migración aditiva con esquema y extensión nuevos. La biblioteca se despliega primero; el bot se activa por configuración cuando haya proveedor.

## Open Questions

- ~~¿Azure OpenAI con qué región y modelo de embeddings?~~ Gemini (ingeniería, 2026-12-22).
- ~~¿`pgvector` está permitido en la base de producción?~~ Sí, 0.8.2 en Supabase.
- ¿Se necesita OCR para documentos escaneados?
- ¿Qué límite diario de preguntas por usuario? (*Supuesto*: 20)
