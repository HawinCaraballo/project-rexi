# Design

## Context

El motivo y el alcance están en `proposal.md`. Los requisitos están en `specs/platform-user-management/spec.md` y `specs/guard-access/spec.md`. Lo que hay hoy y condiciona el enfoque:

- **Identidad:** `AppUser` (ASP.NET Identity, en `Rexi.Infrastructure/Identity`, tabla `identity.users`) ya tiene `FullName`, `ComplexId`, `IsActive`, `CreatedAt`, `UpdatedAt`, `SecurityStamp` y `ConcurrencyStamp`. `IIdentityService` solo busca, valida contraseña, restablece y crea con contraseña.
- **Sesiones:** `CheckPasswordAsync` devuelve `Inactive` si `!IsActive`, y el login lo traduce al mismo «El correo o la contraseña no coinciden.». `RefreshTokenHandler` rechaza usuarios inactivos. El access token dura 15 minutos y el refresh, 30 días. El bloqueo es de 5 intentos y 15 minutos para todos los roles. `IRefreshTokenStore` puede revocar un token, pero no todos los de un usuario.
- **Tokens de correo:** `DataProtectionTokenProviderOptions.TokenLifespan` es de 1 hora y lo usa la recuperación de contraseña. `IEmailService.SendPasswordResetAsync` arma el enlace `/residente/ingresar?estado=nueva&correo=…&token=…`, que es el formulario de ingreso común a todos los roles.
- **Residentes:** Owner y Tenant nacen como filas `Resident` con una invitación propia (E06) y solo tienen `AppUser` cuando la activan. `Resident.Email` y `Resident.UserId` quedan copiados en esas filas.
- **Administradoras:** se vinculan al conjunto con `ComplexManager`. Nada impide tener varias.
- **Idempotencia y auditoría actuales:** otros módulos guardan un `RequestId` en la entidad con índice `(ComplexId, RequestId)` (por ejemplo `CreateOwnerCommand`). Las entidades `AuditableEntity` solo guardan `CreatedBy` y `UpdatedBy` (`AuditInterceptor`). El `audit.audit_log` genérico de `docs/architecture/database.md` §6 no existe.
- **Autorización:** en `AuthorizationPolicies.cs`, `ManageComplex` admite a SuperAdmin y Admin. No existe ninguna política solo para SuperAdmin.
- **Portería:** el backend no tiene PIN. El vigilante ya ingresa con correo y contraseña por `/residente/ingresar` (`superficies.ts` lo anota como pendiente). El PIN solo existe en la demo del frontend:
  - `porteria/ingreso/Ingreso.tsx`: usuario, PIN, cambio de PIN temporal e ingreso sin conexión por equipo.
  - `administradora/porteria`: «Nuevo vigilante» con usuario y PIN temporal, y «Restablecer PIN».
  - El índice de demos en `[locale]/page.tsx`.
  - La documentación de E09 y F9.
- **Frontend:** la superficie `administradora` acepta SuperAdmin y Admin (`superficies.ts`), y el menú está en `Shell.tsx` (`navAdministradora`). Con `USE_DEMO_DATA`, `Guardia` no protege nada.

## Goals / Non-Goals

**Goals:**
- Que solo el SuperAdmin pueda usar o ver la función, tanto en la API como en la interfaz.
- Que las cuentas SuperAdmin sean invisibles e intocables desde aquí.
- Que haya auditoría persistente e inmutable de cada acción sobre una cuenta.
- Que un reintento nunca duplique cuentas, correos ni registros.
- Que el vigilante ingrese como los demás roles y desaparezca todo rastro del PIN.

**Non-Goals:**
- Crear Owner o Tenant. Se siguen creando con el flujo de residentes de E06 (decisión de ingeniería en esta planeación).
- Cambiar el rol o el conjunto de una cuenta ya creada.
- Borrar cuentas, editar SuperAdmins o gestionar permisos finos («Usuarios y roles» A8 sigue fuera del MVP 1).
- El backend de vigilantes y turnos de E09 para la administradora: su Portería sigue con datos de demostración. Este cambio solo quita el PIN de esa demo y de la documentación.
- Cortar el acceso al instante al desactivar: se acepta que el access token siga hasta 15 minutos.
- Validar contraseñas sin conexión.
- La auditoría genérica de todas las tablas (`audit.audit_log`).

## Decisions

### 1. Política `CanManageUsers` solo para SuperAdmin
Se agrega `Policies.CanManageUsers = RequireRole(SuperAdmin)` y se aplica a todo `UsersController`. Los handlers no repiten la verificación de rol. Las pruebas de integración comprueban 403 para Admin, Owner, Tenant y Guard, y 401 sin sesión.
*Alternativa:* reutilizar `ManageComplex` y filtrar en el handler. Se descarta porque admite a Admin y el requisito es exclusivo.

### 2. API `api/v1/platform/users`
| Método | Ruta | Caso de uso | Respuestas |
|---|---|---|---|
| GET | `/` | `ListPlatformUsersQuery(Q, ComplexId?, Role?, Status?, Page)` | 200 `PagedResult<PlatformUserDto>` |
| GET | `/{id}` | `GetPlatformUserQuery` (incluye el historial) | 200, 404 |
| POST | `/` | `CreatePlatformUserCommand(RequestId, FullName, Email, Role, ComplexId)` | 201 + `Location` (también en el reintento), 400, 409 |
| PATCH | `/{id}` | `UpdatePlatformUserCommand(FullName, Email, Version)` | 200, 400, 404, 409 |
| POST | `/{id}/deactivate` · `/{id}/activate` | `SetPlatformUserActiveCommand` | 204, 404 |
| POST | `/{id}/resend-invitation` | `ResendPlatformInvitationCommand` | 204, 404, 409 |

- Los casos de uso viven en `Rexi.Application/Users/` y devuelven `Result`.
- Los errores son `Error(ErrorKind.X, "texto en español")` y el controlador los traduce con `this.ToProblem`.
- No hay `DELETE` ni endpoints de escritura sobre la auditoría.
- El prefijo `platform` separa estas rutas de las de cada conjunto (`complexes/{id}/…`).

*Alternativa:* acciones como `PATCH { isActive }`. Se prefieren acciones explícitas porque tienen efectos secundarios (cerrar sesiones) y se auditan aparte.

### 3. Exclusión de SuperAdmin en la consulta
`IIdentityService` gana `ListUsersAsync(filter)` y `GetManagedUserAsync(id)`. Ambos excluyen siempre a los miembros del rol SuperAdmin con una subconsulta sobre `identity.user_roles`, aplicada antes de contar y paginar, con `AsNoTracking` y proyección a DTO. Un id de SuperAdmin se trata igual que uno inexistente: 404.
La búsqueda usa `ILIKE` sobre `unaccent(FullName)` y `NormalizedEmail` si la extensión `unaccent` está disponible. Si no, `ILIKE` sin tildes (*Supuesto* para implementación).
*Alternativa:* filtrar en memoria. Se descarta porque rompe la paginación y el total.

### 4. Estado derivado sin columna nueva
- `Desactivado` = `!IsActive`
- `Invitación pendiente` = `IsActive && PasswordHash == null`
- `Activo` = en otro caso

`AppUser` no cambia.

### 5. Invitación de 1 día con su propio proveedor de token
- Se registra un `InvitationTokenProvider` (subclase de `DataProtectorTokenProvider<AppUser>` con `TokenLifespan = 24 h`, nombre `"Invitation"`). La recuperación de contraseña sigue en 1 hora.
- La creación hace `UserManager.CreateAsync(user)` sin contraseña y `GenerateUserTokenAsync(user, "Invitation", "SetPassword")`. Luego `IEmailService.SendInvitationAsync(email, fullName, token)` envía el enlace `/residente/ingresar?estado=nueva&invitacion=1&correo=…&token=…`.
- Con `invitacion=1`, el formulario de contraseña nueva cambia el título y envía el token a un endpoint `POST api/v1/auth/accept-invitation`. Este valida el token con el proveedor `Invitation`, fija la contraseña con `AddPasswordAsync`, solo si la cuenta no tiene contraseña, y responde igual que el restablecimiento.
- Un token vencido o inválido responde 400 «Este enlace venció. Pide una invitación nueva a la administración.».
- Para un Admin, en la misma operación se crea el vínculo `ComplexManager`. No se valida si el conjunto ya tiene otras administradoras.

*Alternativas:*
- Alargar `TokenLifespan` global a 1 día. Se descarta porque también alargaría la recuperación de contraseña.
- Reutilizar la invitación `Resident`. Se descarta porque está atada a unidades y a la autorización de datos del residente.

### 6. Auditoría en `identity.user_account_events`
Tabla nueva, de solo inserción, en el esquema `identity` (snake_case):

| Columna | Tipo | Nota |
|---|---|---|
| `id` | uuid | PK |
| `user_id` | uuid | cuenta afectada, FK a `identity.users` |
| `actor_id` | uuid | quién lo hizo |
| `action` | varchar(20) | `Created`, `Updated`, `Deactivated`, `Activated`, `InvitationResent` |
| `changes` | jsonb | solo en `Updated`: `{ campo: { from, to } }`. Nunca contraseñas ni tokens |
| `request_id` | uuid null | llave de idempotencia de la creación |
| `occurred_at` | timestamptz | |

- Índices: `(user_id, occurred_at desc)` para el historial, y único `(actor_id, request_id)` donde `request_id` no es nulo.
- El evento se agrega en el mismo `SaveChanges` que el cambio de la cuenta, dentro de una transacción explícita que cubre Identity, `ComplexManager` y `Resident`. Si algo falla, no queda ni el cambio ni el evento.
- La entidad no tiene métodos de modificación, el repositorio solo expone `Add` y lecturas, y una prueba de arquitectura comprueba que no hay `Update` ni `Remove` sobre ella.
- El historial se devuelve en el detalle, ordenado de lo más reciente a lo más antiguo, con el nombre del autor resuelto (el autor SuperAdmin se muestra por nombre, sin exponer su id).

*Alternativa:* el `audit.audit_log` genérico con triggers de `database.md` §6. Se descarta por ahora: guarda INSERT/UPDATE/DELETE de filas, no acciones de negocio como «Reenvío de invitación», y no tiene la llave de idempotencia. Se anota en `database.md` como tabla específica de identidad.

### 7. Idempotencia de la creación
- `RequestId` es obligatorio en la creación (400 si falta).
- El handler busca primero un evento `Created` con `(actor_id, request_id)`. Si existe, devuelve 201 con la misma cuenta, sin otro correo ni otro evento.
- Si dos solicitudes con la misma llave llegan a la vez, el índice único hace fallar la segunda inserción. El handler captura la violación, revierte y responde con la cuenta ya creada.
- El correo único (`NormalizedEmail`) sigue dando 409 para una llave distinta.
- El correo de invitación se envía después de confirmar la transacción. Si el envío falla, la cuenta queda «Invitación pendiente» y la interfaz ofrece «Reenviar invitación».
- En el frontend, el formulario genera `crypto.randomUUID()` al abrirse, la reutiliza en cada reintento y la cambia solo cuando la creación termina bien.
- Desactivar o reactivar una cuenta que ya está en ese estado responde 204 sin evento, así que también es idempotente. El reenvío no lo es a propósito: cada reenvío invalida el enlace anterior y queda auditado.

*Alternativa:* encabezado `Idempotency-Key` con una tabla de respuestas. Se descarta por ser más pesado; el patrón `RequestId` ya se usa en el proyecto.

### 8. Edición con control de concurrencia
El DTO expone `Version` (el `ConcurrencyStamp`). En el PATCH, si no coincide, responde 409.
Si cambia el correo:
- se valida que sea único (409 en el campo correo);
- se actualizan `Email`, `UserName` y sus normalizados;
- se cambia el `SecurityStamp` y se revocan todos los refresh tokens;
- en Owner y Tenant, también se actualiza `Resident.Email` en las filas con ese `UserId`.

El evento `Updated` guarda solo los campos que cambiaron. Si no cambió nada, no hay evento.

### 9. Desactivar y cerrar sesiones
- `IRefreshTokenStore.RevokeAllAsync(userId)` revoca todos los refresh activos.
- Desactivar fija `IsActive = false`, cambia el `SecurityStamp` y revoca.
- El access token vigente sigue sirviendo hasta 15 minutos: es el comportamiento aceptado. Después, la renovación falla y el frontend lleva al ingreso.
- Reactivar solo fija `IsActive = true`. Los vínculos (`ComplexManager`, `Resident`) no se tocan.

### 10. Frontend de usuarios: superficie compartida, puerta propia
- Rutas en `src/app/[locale]/administradora/usuarios/`:
  - `page.tsx`: lista.
  - `nuevo/page.tsx`: creación.
  - `[id]/page.tsx`: detalle con edición, acciones e historial.
- Módulo `src/modules/users/`: servicio Axios, hooks de TanStack Query, esquemas Zod y componentes.
- Permiso nuevo `users:manage` en `PERMISSIONS`, solo para SuperAdmin.
- El ítem «Usuarios» de `navAdministradora` (grupo `groupComplex`) se filtra con `can(role, "users:manage")`.
- La puerta `SoloSuperAdmin` muestra el estado «no existe» a cualquier otro rol y no hace peticiones, incluso con `USE_DEMO_DATA`.
- Textos en `es.json` y `en.json` bajo `users`.
- En demo, `src/lib/demo/store.ts` gana las acciones equivalentes, con la misma idempotencia por `RequestId`.

*Alternativa:* una superficie `/plataforma` propia. Se descarta por ahora porque el SuperAdmin ya entra a `/administradora`.

### 11. Portería con correo y contraseña
- **`/porteria/ingreso`:**
  - Reemplaza usuario y PIN por correo y contraseña, con `autoComplete="off"` porque el equipo es compartido.
  - Usa el mismo `useLogin` del módulo `auth` y, al entrar, pasa al paso «Recibir turno» que ya existe.
  - Se eliminan el paso «Crea tu PIN» y el control de intentos local: el bloqueo y sus mensajes vienen del servidor.
  - Enlace «¿Olvidaste tu contraseña?» a la recuperación común.
- **Sin conexión:** no hay ingreso nuevo. Se muestra «Necesitas conexión para ingresar». La sesión ya abierta sigue trabajando sin conexión como hoy.
- **`superficies.ts`:** un Guard sin sesión va a `/porteria/ingreso`, y un Guard que ingresa por `/residente/ingresar` llega a portería (`HOME_BY_ROLE`).
- **Portería de la administradora (demo):**
  - «Nuevo vigilante» pide nombre y correo y avisa «Le enviamos la invitación a su correo».
  - Desaparecen el usuario generado, `PIN_TEMPORAL`, `usuarioDe`, `pinDebil` y «Restablecer PIN».
  - Los estados del vigilante pasan a «Invitación pendiente», «Activo», «Bloqueado» (por intentos, informativo) y «Dado de baja».
- El índice de demos cambia «Ingreso con usuario y PIN» por «Ingreso con correo y contraseña».

### 12. Documentación de producto
Se corrige el PIN en:
- E09 `.md` (CU-1.09.07 a 09, reglas y endpoints *Supuesto*) y `.feature`;
- `states-edge-cases.md`, F9, `edge-cases.md`, `screens.md`, `contenido.md`, `design-system-cambios.md`, E00 y E05 donde lo mencionen.

Los documentos históricos de auditoría (`auditoria-visual-*`, `ui-craft-audit.md`, `ux-review.md`) no se reescriben: son registros de su fecha. `STATUS.md` registra la decisión con fecha y responsable (Hawin, ingeniería), y que queda pendiente que el CEO la conozca, porque cambia un flujo aprobado.

## Risks / Trade-offs

- [Un access token sigue sirviendo hasta 15 minutos tras desactivar] → Comportamiento aceptado. Se revoca el refresh y se cambia el `SecurityStamp`.
- [Si el envío de la invitación falla después de crear la cuenta, la persona no recibe el enlace] → La cuenta queda «Invitación pendiente», se registra el error y la interfaz ofrece «Reenviar invitación».
- [Con 1 día de validez, muchas invitaciones vencerán] → El reenvío es de un clic y la pantalla del enlace vencido explica qué hacer.
- [Quitar el PIN cambia un flujo aprobado (F9/E09)] → Se registra en `STATUS.md` para el CEO. En el backend no había nada que migrar.
- [Sin conexión no se puede cambiar de vigilante] → Se acepta como *Supuesto*. El turno sigue con la sesión abierta y el cambio de turno espera la conexión.
- [Con `USE_DEMO_DATA` el resto de la superficie no protege por rol] → La puerta `SoloSuperAdmin` revisa el rol de la sesión, incluso en demo.
- [La tabla de auditoría crece sin límite] → Las filas son pequeñas y se consultan por índice. La retención se decide con producto más adelante.

## Migration Plan

1. Migración `UserAccountEvents`: crea `identity.user_account_events` con sus índices. Se genera y se revisa; no se aplica a otros ambientes sin aprobación.
2. Despliegue aditivo de backend (endpoints, política, proveedor de token) y frontend (usuarios y portería).
3. Para revertir: revertir el PR y quitar la migración con `dotnet ef migrations remove` o un script que borre la tabla. Las cuentas creadas siguen siendo válidas en Identity.

## Open Questions

- Textos definitivos de la pantalla de usuarios y de la portería: pendientes de diseño (hoy *Supuesto*).
- Retención de la auditoría de cuentas: se decide con producto, no cambia el diseño.
