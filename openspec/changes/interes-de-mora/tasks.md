# Tasks

> Ingeniería (Hawin) levantó el bloqueo el 2026-12-22: queda implementado como *Supuesto*, apagado por defecto, y **no se activa en un conjunto real** hasta que responda el abogado o contador (CU-1.02.12). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Configuración

- [x] 1.1 Entidad y tabla `late_interest_settings` por conjunto con su historial; migración `LateInterest` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración que levanta el esquema.
- [x] 1.2 `GET/PUT api/v1/complexes/{id}/late-interest` con validación de tasa máxima. Verificar con los escenarios de «La administración configura el interés de mora».

## 2. Cálculo

- [x] 2.1 Servicio de cálculo del interés simple y del valor fijo por día. Verificar con pruebas unitarias de «Cuota vencida con porcentaje mensual», «Cuota al día» y «Sin configuración», incluidos redondeos.
- [x] 2.2 `FeeCalculator` y `AccountBuilder` usan el servicio y suman la línea de mora a la cuota siguiente. Verificar con «Cuota siguiente».

## 3. Recordatorios

- [x] 3.1 Worker diario con tabla de avisos y llave única por cuota y tipo. Verificar con «Cuota por vencer», «Cuota vencida» y «Aviso repetido».

## 4. Frontend

- [x] 4.1 Pantalla de configuración y explicación en Mi cuenta y Estado de cuenta; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 5. Cierre

- [x] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Confirmar con el abogado o contador la base, la tasa máxima y el tratamiento sobre extraordinarias y multas.
