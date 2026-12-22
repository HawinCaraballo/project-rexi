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
4. **Entrega asíncrona:** publicar entrega en la app y deja los envíos externos `Pending` en `notification_deliveries` (con el texto, que se borra al terminar). Hangfire los envía al publicar y repasa cada minuto. Idempotencia por `(evento, usuario, canal)`.
   - Reintentos: 5 intentos, con esperas de 1, 5 y 30 minutos y 2 horas (*Supuesto*). Un rechazo que no se arregla repitiendo (4xx, salvo 401, 403, 408 y 429) queda `Failed` de una vez.
   - Dos procesos no toman el mismo envío: se aparta con `FOR UPDATE SKIP LOCKED` y un plazo de 10 minutos.
   - Es «al menos una vez»: si el proveedor acepta y la respuesta se pierde, el correo puede llegar repetido. En la app nunca se repite.
   - Correo por la API REST de SendGrid (`Email__ApiKey` y `Email__From`) y push por FCM HTTP v1 (`Push__ServiceAccount`), sin SDK. Sin esos valores el canal no se registra y el envío queda en el log.
5. **Tiempo real con SignalR** solo para portería (*Supuesto*): hub `/api/v1/hubs/gate`, un grupo por conjunto (sale del token), solo de escucha.
   - El mensaje es una señal sin datos; la lista sale siempre de `GET api/v1/gate/alerts`. Así el respaldo es la misma consulta: «Actualizar», recargar o la revisión cada minuto sin conexión (cada 5 minutos con ella).
   - Solo *long polling*: funciona a través del reenvío de Next.js y lleva el token en la cabecera; WebSockets lo pondrían en la dirección.
   - Avisos (*Supuesto*): novedades urgentes sin atender, entradas por urgencia de la última hora y visitas puntuales que llegan en la próxima hora.
   - Supone una sola réplica de la API, como hoy. Con varias hacen falta sesiones fijas y un canal común (Redis o Azure SignalR).
6. **API:** `GET api/v1/me/notifications`, `POST …/{id}/read`, `POST …/read-all`, `GET/PUT …/preferences`. DTOs `sealed record`; CQRS con MediatR 12; `Result` → ProblemDetails.
7. **Datos personales:** el texto de la notificación no incluye montos de mora ni datos de terceros (alineado con la regla de portería de E09).

## Risks / Trade-offs

- [Migrar muchos notificadores a la vez es riesgoso] → un módulo por PR, con las pruebas del módulo intactas.
- [Duplicados al reintentar] → llave de idempotencia por evento, usuario y canal.
- [Credenciales en invitaciones por correo] → no enviar el enlace de activación por correo hasta tener el canal real y el dominio.

## Migration Plan

Migración aditiva. Primero la bandeja y el canal «app»; después, módulo por módulo; al final, correo y push cuando exista proveedor.

## Open Questions

- Se usaron SendGrid y FCM, como dice `agent.md`; ¿se confirman? Cambiarlos es escribir otro `IExternalNotificationChannel`.
- ¿El correo queda prendido por defecto para todos los avisos? Hoy sí, y cada persona lo apaga.
- ¿Qué avisos son críticos y no se pueden apagar?
- ¿Dominio de los enlaces?
