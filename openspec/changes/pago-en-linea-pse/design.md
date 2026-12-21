# Design

## Context

`Payment` ya tiene estados (en validación, aplicado, rechazado, anulado), origen (comprobante o directo) y consecutivo de recibo (`RC-0001`). `AccountBuilder` arma la cuenta y el recibo sale de `IPdfService`. `agent.md` sugiere Wompi o PayU, sin decisión.

## Goals / Non-Goals

**Goals**
- Pago total en línea con confirmación por webhook, idempotente y conciliable.

**Non-Goals**
- Pagos parciales (bloqueados por el contador, CU-1.02.09-03 y -04).
- Pagos recurrentes o tarjeta guardada.
- Comisiones y su reparto (decisión de negocio).

## Decisions

1. **Interfaz `IPaymentGateway`** (crear intención, verificar firma, consultar estado) con una implementación por proveedor; la elegida se inyecta por configuración. Una implementación `Fake` sirve para pruebas y desarrollo.
2. **Tabla `payment_intents`** (esquema `finance`): referencia única, unidad, valor, estado, proveedor, `payment_id` nullable; índice único por referencia.
3. **Webhook público** `POST api/v1/payments/gateway/{provider}` sin autenticación de usuario pero con firma obligatoria; responde 200 también en repeticiones.
4. **Aplicar con la lógica existente:** reutilizar el caso de uso de «registrar pago» para no duplicar reglas (saldo a favor, recibo, bloqueos por mora).
5. **Conciliación:** worker que consulta intenciones pendientes tras 30 minutos (*Supuesto*) y las cierra.
6. **Secretos:** llaves por variables de entorno o Key Vault (ya existe para la API); nunca en el repositorio.
7. **API y frontend:** `POST api/v1/me/account/online-payments` devuelve la URL del proveedor; frontend con botón y pantalla de retorno; textos en `es.json` y `en.json`.

## Risks / Trade-offs

- [El webhook es un endpoint público] → firma obligatoria, límite de tasa y registro de rechazos.
- [Cambia el saldo entre iniciar y confirmar] → el pago se aplica por el valor confirmado; el excedente es saldo a favor (regla existente).
- [Proveedor aún sin elegir] → la interfaz aísla el cambio.

## Migration Plan

Migración aditiva (tabla nueva y origen «pasarela»). Se despliega apagado con un indicador de configuración hasta tener llaves.

## Open Questions

- ¿Wompi o PayU? ¿Quién asume la comisión?
- ¿Dominio público para el webhook y el retorno?
- ¿Se permiten pagos parciales cuando el contador responda?
- ¿La conciliación bancaria de la investigación entra aquí o aparte?
