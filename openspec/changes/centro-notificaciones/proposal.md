# Proposal

## Why

`agent.md` pide notificaciones por correo, por la app o por la web (paquetes, comunicados, vencimientos, visitas) y alertas en tiempo real para portería. Hoy todos los avisos del sistema solo quedan en el log: existen `LogResidentNotifier`, `LogBookingNotifier`, `LogAnnouncementNotifier`, `LogPqrsNotifier`, `LogArrearsNotifier`, `LogEmailService` y similares, y `docs/TRASPASO.md` lo marca como *Dato pendiente* en casi todos los módulos.

> **Bloqueado por una decisión externa:** el proveedor de correo y de push (SendGrid y FCM en `agent.md`) no está elegido. La parte **dentro de la app** no depende de un proveedor y puede ir primero; **el envío por correo y push espera la decisión**. Los adaptadores de SendGrid y FCM ya están escritos y apagados: se activan al configurar las cuentas.

## What Changes

- **Bandeja de notificaciones** en la app: lista, contador de no leídas, marcar como leída y abrir el detalle de lo que avisa.
- Un **servicio único de notificaciones** que reemplaza a los `Log*Notifier` dispersos: cada módulo emite un evento y el servicio decide a quién, por qué canal y con qué texto.
- **Preferencias** por persona (qué canal recibe cada tipo de aviso).
- **Canales** como adaptadores: app (primero), correo y push (cuando haya proveedor).
- Aviso **en tiempo real** a portería (SignalR, *Supuesto* hasta confirmar).
- **No es breaking:** el log sigue como respaldo.

## Capabilities

### New Capabilities
- `notification-center`: bandeja, lectura y preferencias de las notificaciones del usuario.
- `notification-delivery`: emisión de eventos, enrutamiento por canal y reintentos.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo nuevo `Notifications` con esquema `notifications` (migración), interfaz `INotificationService` y adaptadores; cada módulo cambia su `Log*Notifier` por el servicio (cambio mecánico, uno por PR).
- **Frontend:** campana en la cabecera, pantalla de notificaciones y preferencias; textos en `es.json` y `en.json`.
- **Dependencias externas:** proveedor de correo y de push; dominio para los enlaces (*Dato pendiente*).
- **Seguridad:** las invitaciones llevan una credencial (enlace de activación), así que su entrega por correo necesita el canal real antes de salir a producción.
