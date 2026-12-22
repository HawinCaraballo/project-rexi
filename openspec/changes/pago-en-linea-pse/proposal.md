# Proposal

## Why

`agent.md` propone una pasarela de pago online (PSE) con Wompi o PayU y la investigación pide «múltiples métodos de pago» y conciliación. Hoy el residente solo sube un comprobante y la administradora lo valida a mano (#16, #17); no hay pago en línea.

> **Estado de alcance (Supuesto):** la pasarela concreta (Wompi o PayU), las comisiones y quién las asume están sin decidir. Ingeniería (Hawin) pidió el 2026-12-22 construirlo con una **pasarela de prueba**, apagado por configuración; **no se enciende en producción hasta que Ingeniería y el CEO elijan proveedor**.

## What Changes

- El residente puede **pagar su cuota en línea** desde Mi cuenta y volver a la app con el resultado.
- El sistema **crea una intención de pago**, recibe la **confirmación del proveedor** (webhook firmado) y aplica el pago con la entidad `Payment` ya existente, con origen «pasarela».
- Se evitan duplicados (idempotencia) y se concilia lo pendiente.
- La administradora ve estos pagos en el estado de cuenta. Los que no confirmaron los concilia el sistema; **conciliarlos a mano no está en la especificación ni en las tareas** y queda como pregunta abierta en `design.md`.
- **No es breaking:** subir comprobante sigue funcionando.

## Capabilities

### New Capabilities
- `online-payments`: iniciar, confirmar y conciliar pagos en línea de las cuotas.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** `Finance`: intención de pago, cliente del proveedor tras una interfaz (`IPaymentGateway`), endpoint público del webhook, migración (`payments.origin`, tabla de intentos).
- **Seguridad:** firma del webhook, claves solo por variables de entorno o Key Vault (nunca en el repo).
- **Frontend:** botón «Pagar en línea» y pantalla de retorno en Mi cuenta.
- **Dependencias externas:** cuenta comercial del proveedor, llaves y dominio público para el webhook (*Dato pendiente*).
