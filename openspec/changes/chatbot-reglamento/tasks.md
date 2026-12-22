# Tasks

> La biblioteca puede ir primero; el bot usa Gemini y `pgvector` (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Biblioteca

- [x] 1.1 Entidades y esquema `knowledge` para documentos y versiones; migración `KnowledgeDocuments` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración.
- [x] 1.2 Endpoints de la administradora para subir, versionar y retirar con validación de PDF y tamaño. Verificar con «Subir el reglamento», «Archivo inválido», «Nueva versión» y «Retirar un documento».
- [x] 1.3 Endpoints del residente para listar y descargar los vigentes de su conjunto. Verificar con «Biblioteca» y «Otro conjunto».

## 2. Indexación

- [x] 2.1 Extracción de texto y partición en fragmentos con página y sección. Verificar con pruebas unitarias con PDF de ejemplo y con «PDF escaneado».
- [x] 2.2 Embeddings en segundo plano con estado por documento; migración `KnowledgeAssistant` con extensión `vector`. Verificar con «Indexado correcto» y con que un conjunto pequeño no pierda fragmentos (el índice HNSW se quitó en `ExactKnowledgeSearch`, ver `design.md`).

## 3. Bot

- [x] 3.1 Recuperación filtrada por conjunto y versión vigente. Verificar con una prueba de que no se mezclan conjuntos.
- [x] 3.2 `POST api/v1/me/assistant/questions` con umbral de similitud, citas y rechazo. Verificar con «Pregunta con respuesta» y «Sin fuente» usando un doble de prueba del modelo.
- [x] 3.3 Límites del bot, defensa ante inyección y límite diario. Verificar con «Pregunta sobre un vecino», «Intento de manipulación», «Límite diario» y «Bot caído».
- [x] 3.4 Registro de preguntas sin respuesta sin identificar al residente. Verificar con «Registrar».

## 4. Frontend

- [x] 4.1 Gestión de documentos, biblioteca y chat con citas; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 5. Cierre

- [x] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Crear la llave de Gemini con facturación, calibrar el umbral de similitud con preguntas reales y decidir el almacenamiento definitivo de archivos.
