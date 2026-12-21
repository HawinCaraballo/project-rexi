# Tasks

> No se implementa hasta que el CEO apruebe el alcance (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Dominio y base de datos

- [ ] 1.1 Entidades `Survey`, `SurveyOption` y `SurveyVote` con estados (abierta, cerrada, cancelada) y `xmin`. Verificar con pruebas unitarias de las transiciones.
- [ ] 1.2 Esquema `surveys` con índice único `(survey_id, unit_id)`; migración `Surveys` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración.

## 2. Administradora

- [ ] 2.1 Crear, listar, detalle, cerrar y cancelar con validaciones. Verificar con «Encuesta válida», «Opciones insuficientes», «Cierre pasado» y «Cancelar».
- [ ] 2.2 Resultados agregados sin exponer quién votó qué. Verificar con «Encuesta cerrada» y «Privacidad».

## 3. Residente

- [ ] 3.1 Listar y votar con voto por unidad y cambio hasta el cierre. Verificar con «Votar», «Segundo voto de la misma unidad» y «Fuera de audiencia».
- [ ] 3.2 Worker de cierre automático. Verificar con «Cierre automático» y que el voto en la ventana del cierre responde 409.

## 4. Frontend

- [ ] 4.1 Pantallas de la administradora y del residente con el aviso «Consulta no vinculante»; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 5. Cierre

- [ ] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Confirmar el alcance con el CEO y la ponderación por coeficiente; consultar al abogado si se quiere valor legal.
