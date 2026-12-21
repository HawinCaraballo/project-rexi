# Tasks

> **Bloqueado:** no se implementa hasta que el CEO y el abogado aprueben el alcance legal y el proveedor (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Base y autorización

- [ ] 1.1 Entidades y esquema `biometrics` con `face_consents` y `face_enrollments`; migración `Biometrics` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración.
- [ ] 1.2 Endpoints para autorizar y retirar la autorización con texto versionado. Verificar con «Autorizar», «No autorizar» y «Registro opcional».

## 2. Registro

- [ ] 2.1 `IFaceService` con un doble de pruebas y la implementación de Azure AI Face con un grupo por conjunto. Verificar con pruebas unitarias del doble y de errores del proveedor.
- [ ] 2.2 Registro con captura guiada que descarta la imagen y guarda el identificador. Verificar con «Registro correcto», «Foto no válida» y «Familiar sin cuenta».
- [ ] 2.3 Borrado en cascada al retirar, revocar acceso o terminar contrato. Verificar con «Retirar» y «Cierre de acceso», incluido el borrado en el proveedor.

## 3. Portería

- [ ] 3.1 `POST api/v1/gate/face/search` en el conjunto del vigilante con umbral y confirmación. Verificar con «Coincidencia», «Sin coincidencia», «Confirmar» y «Otro conjunto».
- [ ] 3.2 Respaldo y bitácora sin datos biométricos. Verificar con «Servicio caído», «Sin captura guardada» y «Entrada por rostro».

## 4. Frontend

- [ ] 4.1 Autorización y registro del residente; búsqueda facial en portería; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 5. Cierre

- [ ] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Obtener el concepto del abogado (Ley 1581), definir retención y hardware, y decidir el proveedor.
