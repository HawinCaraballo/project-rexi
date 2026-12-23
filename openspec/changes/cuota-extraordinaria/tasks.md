# Tasks

> No se implementa hasta que el CEO apruebe el alcance (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Dominio y base de datos

- [x] 1.1 Crear en `Rexi.Domain/Finance` las entidades `ExtraordinaryCharge` y `ExtraordinaryChargeShare` con estados (activa, cobrada, cancelada) y `xmin`. Verificar con pruebas unitarias de las transiciones.
- [x] 1.2 Migración `ExtraordinaryCharges` con índices `(complex_id, charge_date)` y `(unit_id, fee_id)`. Se crea y se muestra sin aplicarla sin aprobación. Verificar con la prueba de integración que levanta el esquema.

## 2. Reparto y cálculo

- [x] 2.1 Servicio de reparto por coeficiente y por valor fijo con ajuste de redondeo. Verificar con pruebas de que la suma de las partes es el valor total en varios casos de redondeo.
- [x] 2.2 `FeeCalculator` y `FeeCommands` toman las partes pendientes del periodo, las marcan con `fee_id` y las liberan al anular el borrador. Verificar con pruebas de «Generar la cuota del periodo», «Periodo sin extraordinaria» y «Varias extraordinarias».

## 3. API de la administradora

- [x] 3.1 Endpoints crear, listar, editar y cancelar bajo `api/v1/complexes/{id}/extraordinary-fees` con `Policies.ManageComplex`; `409` si ya se cobró. Verificar con pruebas de integración de los escenarios de «Editar y cancelar».
- [x] 3.2 Archivo `.http` con los endpoints y revisión del OpenAPI. Verificar que Scalar los muestra con sus respuestas. (`ExtraordinaryFees.http` hecho; el OpenAPI sale de los atributos `ProducesResponseType`.)

## 4. Cuenta y recibo

- [x] 4.1 `AccountBuilder`, `MyAccount` y el recibo muestran la línea con su nombre. Verificar con pruebas de integración de Mi cuenta. (`ExtraordinaryItems.AttachAsync` en Mi cuenta y el estado de cuenta, con prueba. El recibo de la cuota existe desde el PR #83 y lleva «Extraordinaria: Nombre»; la prueba `Mi_cuenta_muestra_la_extraordinaria_con_su_nombre` lo cubre.)

## 5. Frontend

- [x] 5.1 Pantallas de lista, nueva y editar con vista previa del reparto; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.
- [x] 5.2 Línea «Extraordinaria» en Mi cuenta y el recibo. Verificar a 390, 768 y 1280 px.

## 6. Cierre

- [x] 6.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## 7. Ajustes de cierre

- [x] 7.1 Vista previa del reparto por unidad antes de guardar: `POST …/extraordinary-fees/preview` y «Ver cuánto paga cada unidad» en el formulario (antes solo salía una frase). Verificar con «Ver el reparto antes de guardar».
- [x] 7.2 Rechazar valores que en pesos enteros quedan en $ 0. Verificar con «Valor inválido».
- [x] 7.3 `xmin` en `extraordinary_charge_shares` (migración `ExtraordinaryShareConcurrency`, sin cambios en las tablas) para que editar o cancelar mientras se generan las cuotas no las descuadre. Verificar con los dos escenarios de «Cambios al mismo tiempo».

## Workflow follow-up

- [ ] Confirmar el alcance con el CEO y las preguntas abiertas de `design.md`.
- [ ] Confirmar con el abogado el tratamiento en mora (Ley 675).
