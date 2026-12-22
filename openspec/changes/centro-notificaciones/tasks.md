# Tasks

> El canal «app» no depende de un proveedor; correo y push tienen adaptador (SendGrid y Firebase, como dice `agent.md`) y **se activan por configuración cuando haya cuenta y dominio** (ver `proposal.md`). Cada grupo incluye sus pruebas; `dotnet build` sin NU1903 y `dotnet test` en verde antes de cada PR. Antes de programar, invocar las skills de `.claude/skills/` que indica `CLAUDE.md`.

## 1. Núcleo

- [x] 1.1 Módulo `Notifications` en Domain, Application e Infrastructure con esquema `notifications` y tablas `notifications`, `notification_preferences`, `notification_deliveries`; migración `Notifications` (se crea y se muestra sin aplicarla sin aprobación). Verificar con la prueba de integración y las pruebas de arquitectura.
- [x] 1.2 `INotificationService`, canal en app y llave de idempotencia. Verificar con «Llega una encomienda» y «Sin destinatarios».

## 2. API del residente

- [x] 2.1 `GET api/v1/me/notifications`, marcar leída, marcar todas y contador. Verificar con «Bandeja de notificaciones» y «Marcar como leída y abrir».
- [x] 2.2 `GET/PUT api/v1/me/notification-preferences` con avisos críticos fijos. Verificar con «Preferencias de canal».

## 3. Migrar notificadores (un PR por módulo)

- [x] 3.1 Encomiendas y comunicados. Verificar que sus pruebas de integración existentes siguen en verde y que aparece la notificación.
- [x] 3.2 PQRS, reservas, vehículos y visitas. (Vehículos no tiene notificador ni aprobación de la administración en el backend: no hay nada que migrar.)
- [x] 3.3 Cuotas, mora, residentes e invitaciones (sin enviar el enlace por correo hasta el canal real).

## 4. Canales externos

- [x] 4.1 Adaptadores de correo y push con reintentos en Hangfire. Verificar con «Falla el correo» y «Proveedor sin configurar». (Probados contra un proveedor simulado; falta la prueba con cuentas reales. El permiso y el registro del dispositivo en el navegador esperan el proyecto de Firebase; la API ya los recibe.)

## 5. Tiempo real de portería

- [x] 5.1 Hub de SignalR para portería con respaldo de consulta. Verificar con «Urgencia registrada» y «Sin conexión en tiempo real».

## 6. Frontend

- [x] 6.1 Campana, lista, detalle y preferencias en `modules/notifications`; textos en `es.json` y `en.json`. Verificar con `npx next build` y `npm run check`.

## 7. Cierre

- [x] 7.1 Correr `dotnet test`, `npx next build` y `npm run check`; actualizar `docs/TRASPASO.md` quitando los *Dato pendiente* que se resuelvan.

## Workflow follow-up

- [ ] Elegir el proveedor de correo y push y el dominio de los enlaces.
