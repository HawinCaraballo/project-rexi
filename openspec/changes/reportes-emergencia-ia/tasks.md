# Tasks

> **Bloqueado:** no se implementa hasta que el CEO y Hawin aprueben el alcance, el proveedor de IA y el tratamiento de datos sensibles (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Base

- [ ] 1.1 Entidades `EmergencyReport` y `EmergencyReportMessage`; esquema `emergencies`; migración `Emergencies` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración.
- [ ] 1.2 Directorio configurable de entidades y teléfonos. Verificar con «Entidad sugerida».

## 2. Redacción

- [ ] 2.1 `IReportDraftingService` con plantilla sin IA. Verificar con «IA no disponible» y «Relato incompleto».
- [ ] 2.2 Implementación con Azure OpenAI, salida JSON validada, tiempo límite y límite de tasa. Verificar con «Relato completo», «Reporte para ambulancia» y «Cambiar la entidad» usando un doble de prueba.

## 3. Confirmación y registro

- [ ] 3.1 Confirmar, registrar y avisar a la administración; descartar lo no confirmado. Verificar con «Confirmar y copiar» y «Sin confirmación».
- [ ] 3.2 Tarea que borra los mensajes del chat a los 30 días. Verificar con una prueba de integración de la retención.

## 4. Frontend

- [ ] 4.1 Chat de emergencia con el aviso del 123 siempre visible, revisión del borrador y copiar o compartir; textos en `es.json` y `en.json`. Verificar con «Abrir el chat», `npx next build` y `npm run check`.

## 5. Cierre

- [ ] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Aprobar proveedor de IA, retención y base legal de datos sensibles; definir si habrá envío a entidades.
