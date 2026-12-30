# Tasks

> Trabajar en la rama `feat/gestion-usuarios-superadmin` y abrir el PR en español. Antes de programar el backend, invocar `dotnet-webapi`, `dotnet-best-practices` y `optimizing-ef-core-queries`. Antes del frontend, invocar `next-best-practices`, `nextjs-app-router-patterns`, `vercel-react-best-practices` y `vercel-composition-patterns`. Los escenarios citados están en `specs/platform-user-management/spec.md` (PUM) y `specs/guard-access/spec.md` (GA).

## 1. Auditoría e idempotencia (Domain e Infrastructure)

- [ ] 1.1 Crear la entidad `UserAccountEvent`, sin métodos de modificación, con su configuración en `identity.user_account_events` (snake_case), índices `(user_id, occurred_at desc)` y único `(actor_id, request_id)` filtrado, y repositorio que solo expone `Add` y lecturas. Agregar una prueba de arquitectura que impida `Update` y `Remove` sobre la entidad. Verificar con `dotnet test` de ArchTests.
- [ ] 1.2 Generar la migración `UserAccountEvents` y revisarla sin aplicarla a otros ambientes. Documentar la tabla en `docs/architecture/database.md` (esquema `identity`) y la razón frente a `audit.audit_log`. Verificar que la migración crea solo esa tabla e índices.

## 2. Identidad, tokens y sesiones (Infrastructure)

- [ ] 2.1 Ampliar `IIdentityService` e `IdentityService` con `ListUsersAsync(filtro)` y `GetManagedUserAsync(id)`. Ambos excluyen el rol SuperAdmin antes de contar y paginar, usan `AsNoTracking` y proyectan a DTO con el estado derivado. Verificar con pruebas de integración de «Lista sin SuperAdmin», «Buscar por correo» y «Filtrar por conjunto y rol» (PUM).
- [ ] 2.2 Agregar la creación sin contraseña, la actualización de nombre y correo con `ConcurrencyStamp` (sincroniza `Resident.Email` en Owner y Tenant), `SetActiveAsync` y el cambio de `SecurityStamp`, todo dentro de una transacción que incluye el evento de auditoría. Verificar con pruebas de integración de «Cambiar el nombre», «Edición simultánea», la sincronización de `Resident.Email` y «El cambio falla» (PUM).
- [ ] 2.3 Registrar `InvitationTokenProvider` de 24 horas, sin cambiar el `TokenLifespan` de 1 hora de la recuperación. Verificar con una prueba que un token de invitación sirve a las 23 horas y falla a las 25, con `TimeProvider` falso, y que el de recuperación sigue venciendo a la hora.
- [ ] 2.4 Agregar `IRefreshTokenStore.RevokeAllAsync(userId)`. Verificar con una prueba de integración: después de revocar, ningún refresh token del usuario renueva sesión.
- [ ] 2.5 Agregar `IEmailService.SendInvitationAsync` y su implementación en `LogEmailService`, con un enlace a `/residente/ingresar?estado=nueva&invitacion=1&correo=…&token=…`. Verificar con una prueba unitaria del enlace generado.

## 3. Casos de uso (Application)

- [ ] 3.1 `ListPlatformUsersQuery` y `GetPlatformUserQuery` (con el historial del más reciente al más antiguo) en `Rexi.Application/Users/`, con páginas de 20 y 404 para SuperAdmin o un id inexistente. Verificar con «Editar un SuperAdmin por id», «Sin resultados» e «Historial en el detalle» (PUM).
- [ ] 3.2 `CreatePlatformUserCommand` con su validador: `RequestId` obligatorio; solo Admin o Guard; nombre, correo y conjunto obligatorios. Incluye correo único (409), vínculo `ComplexManager` para Admin sin límite por conjunto, evento `Created` e invitación enviada después de confirmar. Verificar con «Crear una administradora», «Crear un vigilante», «Rol no permitido», «Conjunto inexistente», «Correo repetido», «Segunda administradora» y «Sin datos secretos» (PUM).
- [ ] 3.3 Idempotencia de la creación: búsqueda por `(actor_id, request_id)` y captura de la violación del índice único en solicitudes simultáneas. Verificar con «Doble clic o reintento por red» (también con dos solicitudes en paralelo), «Llave nueva con el mismo correo» y «Sin llave» (PUM).
- [ ] 3.4 `AcceptInvitationCommand` (`POST api/v1/auth/accept-invitation`): valida el token `Invitation`, fija la contraseña de 8 caracteres o más solo si la cuenta no tiene, y abre la sesión. Verificar con «Crear la contraseña desde la invitación» e «Invitación vencida» (PUM).
- [ ] 3.5 `UpdatePlatformUserCommand` (nombre y correo con `Version`, con evento `Updated` solo de los campos cambiados) y revocación de sesiones si cambia el correo. Verificar con «Correo de otra cuenta», «Cambio de correo», «Edición simultánea» y «Registro de una edición» (PUM).
- [ ] 3.6 `SetPlatformUserActiveCommand` (sin evento si no cambia el estado) y `ResendPlatformInvitationCommand` (invalida el enlace anterior; 409 si la cuenta ya está activa; evento `InvitationResent`). Verificar con «Desactivar», «Acceso abierto al desactivar», «Desactivar dos veces», «Ingreso de cuenta desactivada», «Reactivar», «Reenviar a pendiente» y «Cuenta ya activa» (PUM).

## 4. API

- [ ] 4.1 Agregar la política `Policies.CanManageUsers` (solo SuperAdmin) en `AuthorizationPolicies.cs` y documentarla en `docs/architecture/backend.md`. Verificar con «SuperAdmin entra», «Administradora intenta entrar» (también Owner, Tenant y Guard) y «Sin sesión» (PUM).
- [ ] 4.2 `UsersController` en `api/v1/platform/users` (GET lista y detalle, POST con 201 + `Location` también en el reintento, PATCH, y POST `deactivate`, `activate` y `resend-invitation`), sin DELETE ni escritura de auditoría, con metadatos de OpenAPI y ProblemDetails en español. Agregar `accept-invitation` en `AuthController` y el archivo `Users.http`. Verificar con «No hay borrado», «Registro inmutable» (PUM) y la ejecución del `.http`.
- [ ] 4.3 Verificar el backend completo: `dotnet build` sin NU1903 y `dotnet test` (UnitTests, IntegrationTests y ArchTests) en verde.

## 5. Frontend de usuarios

- [ ] 5.1 Agregar el permiso `users:manage` (solo SuperAdmin) en `src/types/permissions.ts` y el ítem «Usuarios» en `navAdministradora` (`Shell.tsx`, grupo `groupComplex`) filtrado por ese permiso. Verificar con «Menú del SuperAdmin» y «Menú de la administradora» (PUM).
- [ ] 5.2 Crear `src/modules/users/` con el servicio Axios, hooks de TanStack Query, esquemas Zod (correo, rol Admin o Guard, conjunto) y las acciones de demo en `src/lib/demo/store.ts`, con datos inventados y la misma idempotencia por `RequestId`. Verificar que las acciones de demo replican las respuestas de cada endpoint.
- [ ] 5.3 Crear la puerta `SoloSuperAdmin` y las páginas `administradora/usuarios` (lista con buscador, filtros, chips de estado y vacío), `usuarios/nuevo` (`RequestId` estable entre reintentos) y `usuarios/[id]` (editar, desactivar con confirmación, reactivar, reenviar invitación e historial), con componentes de `src/components/ui/` y navegación de `@/i18n/navigation`. Verificar con «Ruta abierta por otro rol», también en demo, y con un doble envío del formulario que crea una sola cuenta.
- [ ] 5.4 En `/residente/ingresar`, con `invitacion=1`, mostrar el título de invitación, enviar a `accept-invitation` y mostrar el estado de enlace vencido. Agregar los textos en `es.json` y `en.json` (bajo `users` y `auth`), marcados como *Supuesto*. Verificar con «Invitación vencida» (PUM), `npx next build` y `npm run check`.

## 6. Portería sin PIN

- [ ] 6.1 Reescribir `porteria/ingreso/Ingreso.tsx` con correo y contraseña (`useLogin`, `autoComplete="off"`) que pasa a «Recibir turno». Quitar el paso «Crea tu PIN» y el conteo local de intentos, agregar «¿Olvidaste tu contraseña?» y, sin conexión, «Necesitas conexión para ingresar». Mover sus textos a `es.json` y `en.json`. Verificar con «Ingreso correcto», «Datos incorrectos», «Bloqueo por intentos», «Olvidó la contraseña», «Sin campos de PIN» e «Ingreso nuevo sin conexión» (GA).
- [ ] 6.2 Actualizar `superficies.ts` para que un Guard sin sesión vaya a `/porteria/ingreso` y quitar la nota de pendiente. Confirmar que `HOME_BY_ROLE` lleva al Guard a portería. Verificar con «Ingreso por el formulario común» y «Sesión abierta y se cae el internet» (GA).
- [ ] 6.3 Portería de la administradora (demo): «Nuevo vigilante» con nombre y correo y aviso de invitación. Quitar `PIN_TEMPORAL`, `usuarioDe`, `pinDebil`, `INTENTOS_PIN` y «Restablecer PIN» de `administradora/porteria` (`Porteria.tsx`, `nuevo/NuevoVigilante.tsx`, `datos.ts`) y cambiar el índice de demos de `[locale]/page.tsx`. Verificar con «Nuevo vigilante», «Vigilante sin correo» y «Sin restablecer PIN» (GA), y con que no quede ningún `PIN` en `rexi-frontend/src`.
- [ ] 6.4 Verificar el frontend completo: `npx next build` y `npm run check` (tokens, layout a 390, 768 y 1280, foco, axe, texto al 200 %, alto contraste y consistencia) sin problemas.

## 7. Documentación de producto

- [ ] 7.1 Corregir el PIN en E09: en el `.md`, las reglas, CU-1.09.07, CU-1.09.08 (queda solo «Dar de baja») y CU-1.09.09 (ingreso con correo y contraseña), con sus endpoints *Supuesto*; y en el `.feature`. Verificar que E09 no menciona PIN y que los escenarios coinciden con GA.
- [ ] 7.2 Corregir el PIN en `states-edge-cases.md`, `02-plan/flows/F9-operacion-del-conjunto.md`, `02-plan/edge-cases.md`, `02-plan/screens.md`, `03-design-build/contenido.md`, `03-design-build/design-system-cambios.md`, E00 y E05. No tocar los registros históricos de auditoría. Verificar con una búsqueda de `PIN` que solo queda en esos registros históricos.
- [ ] 7.3 Registrar en `docs/producto/STATUS.md`:
  - la gestión de usuarios del SuperAdmin;
  - el ingreso del vigilante con correo y contraseña en lugar del PIN (decisión de ingeniería, Hawin, pendiente de que el CEO la conozca);
  - invitación de 1 día;
  - varias administradoras por conjunto;
  - acceso hasta 15 minutos tras desactivar;
  - portería sin ingreso nuevo sin conexión (*Supuesto*);
  - textos *Supuesto*.

  Verificar que las entradas enlazan este cambio.

## 8. Integración

- [ ] 8.1 Prueba de punta a punta con la API real:
  1. El SuperAdmin crea un vigilante con doble clic y queda una sola cuenta con un solo correo.
  2. El vigilante crea su contraseña con el enlace del log e ingresa en `/porteria/ingreso`.
  3. El SuperAdmin lo desactiva y la renovación falla después del access token.
  4. El historial muestra «Creación» y «Desactivación».
  5. Una administradora no ve el menú ni recibe datos.

  Verificar el recorrido completo.

## Workflow follow-up

- Abrir el PR en español y revisar con ingeniería.
- Informar al CEO del cambio en el ingreso de portería (F9/E09) y pedir a diseño la aprobación de los textos *Supuesto*.
- Archivar el cambio con `openspec archive gestion-usuarios-superadmin` después de fusionar.
