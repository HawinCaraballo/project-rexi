# Proposal

## Why

El SuperAdmin opera la plataforma, pero hoy no puede ver ni administrar las cuentas: no hay listado, creación general ni edición de usuarios. Las cuentas solo se crean por flujos específicos (activación de residentes y el sembrado inicial). Ingeniería pide que el SuperAdmin administre los usuarios de todos los conjuntos y que **ningún otro perfil** pueda usar ni ver esta función.

> **Estado de alcance:** `screens.md` (A8) y `edge-cases.md` (E7) dejan «Usuarios y roles» fuera del MVP 1 para la administradora. Este cambio no modifica eso: es una función de **plataforma**, solo para SuperAdmin. Igual se registra en `docs/producto/STATUS.md` para que el CEO la conozca. No hay pantalla en el prototipo: los textos de la interfaz son *Supuesto* (escritos con `03-design-build/contenido.md`) hasta que diseño los apruebe.

## What Changes

- **Listar** los usuarios de todos los conjuntos, con buscador (nombre o correo), filtros por conjunto, rol y estado, y paginación de 20. Las cuentas SuperAdmin **nunca** aparecen.
- **Crear** un usuario con rol Admin o Guard. No se puede crear un SuperAdmin. Un conjunto puede tener **más de una administradora**. Owner y Tenant siguen naciendo en el flujo de residentes de E06 (la administradora invita al propietario; el propietario invita al arrendatario): aquí se listan, editan y desactivan, pero no se crean. El usuario recibe un **correo de invitación válido por 1 día** para crear su contraseña; el SuperAdmin nunca la escribe ni la ve. Un reintento de la misma creación **no duplica** la cuenta ni el correo.
- **Editar** nombre y correo de un usuario que no sea SuperAdmin.
- **Desactivar y reactivar** (no hay borrado físico): al desactivar, la cuenta no puede ingresar y se cierran sus sesiones; el acceso ya abierto sigue hasta 15 minutos, cuando vence su token. El historial se conserva (CU-1.00.05).
- **Reenviar la invitación** a quien aún no ha creado su contraseña.
- **Auditoría:** cada acción sobre una cuenta queda registrada (quién, cuándo y qué cambió) sin poder editarse ni borrarse, y el SuperAdmin la ve en el detalle del usuario.
- Acceso **exclusivo** del SuperAdmin: política nueva en el backend (403 para cualquier otro rol), opción de menú y ruta visibles solo para SuperAdmin.
- **Ingreso del vigilante igual al de los demás:** correo y contraseña, sin usuario ni PIN. La administradora crea vigilantes en Portería con nombre y correo (invitación), y desaparecen el PIN temporal y «Restablecer PIN». Corrige el conflicto con E09.
- **No es breaking** para la API. Sí cambia el comportamiento aprobado de E09 (ingreso con PIN), que solo existía en la demo y en la documentación.

## Capabilities

### New Capabilities
- `platform-user-management`: administración de cuentas de usuario por el SuperAdmin (listar, crear con invitación, editar, desactivar y reactivar), con exclusión de las cuentas SuperAdmin, acceso exclusivo del rol, auditoría y protección contra duplicados.
- `guard-access`: el vigilante ingresa con correo y contraseña como los demás roles, y la administradora lo crea con invitación por correo en lugar de usuario y PIN.

### Modified Capabilities
<!-- No hay specs previos de identidad ni de portería en openspec/specs/. -->

## Impact

- **Backend:** casos de uso nuevos en `Rexi.Application/Users/` (MediatR + FluentValidation + `Result`), `UsersController` en `api/v1/platform/users`, política `CanManageUsers` (solo SuperAdmin), ampliación de `IIdentityService` (listar, actualizar, activar/desactivar) y de `IRefreshTokenStore` (revocar todas las sesiones de un usuario), correo de invitación en `IEmailService` y proveedor de token de invitación de 24 horas (la recuperación de contraseña sigue en 1 hora).
- **Base de datos:** una migración con la tabla `identity.user_account_events` (auditoría de solo inserción, con la llave de la solicitud para la idempotencia). `AppUser` no cambia.
- **Vínculos existentes:** crear una administradora la vincula al conjunto (`ComplexManager`), aunque ya tenga otras. Los residentes (`Resident`) no cambian: sus invitaciones pendientes siguen en el módulo de residentes de cada conjunto.
- **Frontend:** ruta `/administradora/usuarios` (lista, nuevo, detalle con historial) en `modules/users`, entrada de menú solo para SuperAdmin, permiso `users:manage` en `types/permissions.ts`, textos en `es.json` y `en.json`. Portería: `/porteria/ingreso` con correo y contraseña, y la Portería de la administradora sin PIN.
- **Documentación:** `docs/producto/STATUS.md` (registro de las decisiones), E09 (`.md` y `.feature`), `states-edge-cases.md`, F9 y demás documentos de producto que describen el PIN; `docs/architecture/backend.md` (política nueva) y `database.md` (tabla de auditoría).
