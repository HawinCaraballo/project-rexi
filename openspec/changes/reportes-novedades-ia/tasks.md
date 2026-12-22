# Tasks

> El reporte manual puede ir primero; **el triage de IA está implementado y apagado** hasta resolver los datos personales (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Reporte manual

- [x] 1.1 Entidades `Incident` e `IncidentEvent` con estados y `xmin`; esquema `incidents`; migración `Incidents` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración.
- [x] 1.2 Endpoints del residente y de portería para reportar, con foto por `IStorageService`; `201` con `Location`. Verificar con «Reporte del residente», «Descripción corta» y «Reporte de portería».
- [x] 1.3 Bandeja de la administradora ordenada por prioridad, estados, nota y cambio de prioridad. Verificar con «Orden de la bandeja», «Atender» y «Corregir la prioridad».

## 2. Triage

- [x] 2.1 `ITriageService` con implementaciones de reglas y `None`, y el filtro que quita datos personales. Verificar con pruebas unitarias de «Novedad con riesgo», «Novedad menor» y «IA sin configurar».
- [x] 2.2 Implementación con Gemini y salida estructurada validada, con tiempo límite y reintento; migración `IncidentAiTriage`. Verificar con «Falla el servicio» usando un doble de prueba.
- [x] 2.3 Aviso inmediato de lo urgente. Verificar con «Urgente».

## 3. Frontend

- [x] 3.1 Formulario con el aviso «Si hay peligro, llama al 123», bandeja y detalle; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check` y con «Mensaje al residente».

## 4. Cierre

- [ ] 4.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Revisar el tratamiento de datos personales con el abogado (Ley 1581: contrato, región y aviso en el formulario) y, con su visto bueno, activar `TRIAGE_PROVIDER=gemini`.
