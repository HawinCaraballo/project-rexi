# Design

## Context

Cada módulo tiene su notificador que solo escribe en el log (`LogResidentNotifier`, `LogBookingNotifier`, `LogAnnouncementNotifier`, `LogPqrsNotifier`, `LogArrearsNotifier`, `LogEmailService`, `LogReceiptSender`). Hay trabajadores programados (`ArrearsNoticesWorker`, `ParcelRemindersWorker`, etc.) que ya llaman a esos notificadores. `Hangfire` está instalado y apagado en pruebas.

## Goals / Non-Goals

**Goals**
- Un solo servicio de notificaciones con bandeja en la app y canales conectables.
- Migrar los notificadores uno a uno sin cambiar el comportamiento.

**Non-Goals**
- Elegir proveedor de correo o push.
- Chat o mensajería entre residentes (diferido).
- Plantillas de correo con diseño final (dato de marca pendiente).

## Decisions

1. **Módulo `Notifications`** con esquema `notifications`: `notifications` (usuario, tipo, título, texto, enlace, leída), `notification_preferences` y `notification_deliveries` (canal, estado, intentos).
2. **`INotificationService.PublishAsync(evento)`** con eventos tipados por módulo; los `Log*Notifier` se reemplazan por una implementación que llama al servicio (cambio por módulo, un PR cada uno).
3. **Canales como adaptadores** (`IEmailChannel`, `IPushChannel`, `IInAppChannel`); en app siempre disponible, los otros se activan por configuración. *Dato pendiente:* proveedor.
4. **Entrega asíncrona:** el evento se guarda y un worker entrega; Hangfire (ya instalado) permite reintentos con espera creciente. Idempotencia por `(evento, usuario, canal)`.
5. **Tiempo real con SignalR** solo para portería (*Supuesto*); si se descarta, portería usa consulta periódica.
6. **API:** `GET api/v1/me/notifications`, `POST …/{id}/read`, `POST …/read-all`, `GET/PUT …/preferences`. DTOs `sealed record`; CQRS con MediatR 12; `Result` → ProblemDetails.
7. **Datos personales:** el texto de la notificación no incluye montos de mora ni datos de terceros (alineado con la regla de portería de E09).

## Risks / Trade-offs

- [Migrar muchos notificadores a la vez es riesgoso] → un módulo por PR, con las pruebas del módulo intactas.
- [Duplicados al reintentar] → llave de idempotencia por evento, usuario y canal.
- [Credenciales en invitaciones por correo] → no enviar el enlace de activación por correo hasta tener el canal real y el dominio.

## Migration Plan

Migración aditiva. Primero la bandeja y el canal «app»; después, módulo por módulo; al final, correo y push cuando exista proveedor.

## Open Questions

- ¿SendGrid y FCM como dice `agent.md` u otro proveedor?
- ¿SignalR para portería o consulta periódica?
- ¿Qué avisos son críticos y no se pueden apagar?
- ¿Dominio de los enlaces?
