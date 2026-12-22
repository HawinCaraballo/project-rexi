# Tasks

> Se construye con la pasarela de prueba y se despliega **apagado**; encenderlo espera la elección del proveedor. Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`. Secretos solo por variables de entorno.

## 1. Datos y contrato

- [x] 1.1 Tabla `payment_intents` con índice único por referencia y origen «pasarela» en `Payment`; migración `OnlinePayments` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración que levanta el esquema.
- [x] 1.2 Interfaz `IPaymentGateway` y una implementación `Fake`. Verificar con pruebas unitarias de firma válida e inválida.

## 2. Iniciar y confirmar

- [x] 2.1 `POST api/v1/me/account/online-payments` crea la intención y devuelve la URL. Verificar con «Iniciar pago» y «Sin saldo».
- [x] 2.2 Webhook `POST api/v1/payments/gateway/{provider}` con firma obligatoria que aplica el pago con el caso de uso existente. Verificar con «Pago aprobado», «Firma inválida» y «Notificación repetida».

## 3. Rechazos y conciliación

- [x] 3.1 Estado fallido y reintento. Verificar con «Pago rechazado».
- [x] 3.2 Worker de conciliación a los 30 minutos. Verificar con «Sin respuesta».

## 4. Frontend

- [x] 4.1 «Pagar en línea» y pantalla de retorno con los tres resultados; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 5. Cierre

- [x] 5.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md`.

## Workflow follow-up

- [ ] Elegir proveedor, comisión y dominio del webhook; cargar las llaves en Key Vault.
