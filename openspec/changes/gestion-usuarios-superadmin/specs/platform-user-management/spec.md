# Spec Delta

## Purpose

Permite que el SuperAdmin administre las cuentas de usuario de todos los conjuntos (listar, crear con invitación, editar, desactivar y reactivar) sin exponer ni modificar cuentas SuperAdmin y sin que otro rol pueda usar o ver la función.

## ADDED Requirements

### Requirement: Acceso exclusivo del SuperAdmin
El sistema SHALL permitir la administración de usuarios solo a sesiones con rol SuperAdmin. Cualquier otro rol (Admin, Owner, Tenant, Guard) MUST recibir 403 en cada operación, y una petición sin sesión MUST recibir 401.

#### Scenario: SuperAdmin entra
- **WHEN** un SuperAdmin pide la lista de usuarios
- **THEN** el sistema responde 200 con la lista

#### Scenario: Administradora intenta entrar
- **WHEN** una administradora llama cualquier operación de usuarios, incluso escribiendo la ruta a mano
- **THEN** el sistema responde 403 y no devuelve datos de usuarios

#### Scenario: Sin sesión
- **WHEN** alguien sin sesión llama cualquier operación de usuarios
- **THEN** el sistema responde 401

### Requirement: La función no se ve para otros roles
La interfaz SHALL mostrar la opción «Usuarios» en el menú solo al SuperAdmin. Para cualquier otro rol MUST NOT aparecer en el menú, y al abrir la ruta directamente MUST mostrar el estado de recurso inexistente, sin revelar que la función existe.

#### Scenario: Menú del SuperAdmin
- **WHEN** un SuperAdmin abre la superficie de administración
- **THEN** ve la opción «Usuarios» en el menú

#### Scenario: Menú de la administradora
- **WHEN** una administradora abre la superficie de administración
- **THEN** no ve la opción «Usuarios»

#### Scenario: Ruta abierta por otro rol
- **WHEN** una administradora abre `/administradora/usuarios` escribiendo la dirección
- **THEN** ve el estado «no existe» con «Volver» y nunca la lista

### Requirement: Las cuentas SuperAdmin quedan fuera
El sistema MUST excluir las cuentas con rol SuperAdmin de la lista, del total y de los filtros. Consultar, editar, desactivar, reactivar o reenviar la invitación de una cuenta SuperAdmin MUST responder 404, igual que un id que no existe.

#### Scenario: Lista sin SuperAdmin
- **WHEN** existen 2 cuentas SuperAdmin y 30 de otros roles
- **THEN** la lista y el total muestran 30 usuarios

#### Scenario: Editar un SuperAdmin por id
- **WHEN** el SuperAdmin intenta editar o desactivar el id de otra cuenta SuperAdmin
- **THEN** el sistema responde 404 y la cuenta no cambia

### Requirement: Listar usuarios de todos los conjuntos
El sistema SHALL listar las cuentas de todos los conjuntos (Admin, Guard, y Owner o Tenant que ya activaron su cuenta) con nombre, correo, rol, conjunto, estado (Activo, Invitación pendiente, Desactivado) y fecha de creación, ordenados por nombre y paginados de a 20. MUST permitir buscar por nombre o correo y filtrar por conjunto, rol y estado.

#### Scenario: Buscar por correo
- **WHEN** el SuperAdmin busca «carolina»
- **THEN** ve los usuarios cuyo nombre o correo contienen «carolina», sin importar mayúsculas ni tildes

#### Scenario: Filtrar por conjunto y rol
- **WHEN** el SuperAdmin filtra por el conjunto «Reserva del Parque» y el rol «Portería»
- **THEN** ve solo los vigilantes de ese conjunto y la lista vuelve a la página 1

#### Scenario: Sin resultados
- **WHEN** la búsqueda no coincide con ningún usuario
- **THEN** ve un vacío que lo explica, con la opción de limpiar la búsqueda

### Requirement: Crear un usuario con invitación
El sistema SHALL crear usuarios con rol Admin o Guard, con nombre, correo y conjunto obligatorios, y MUST enviar un correo de invitación válido por 1 día para que la persona cree su contraseña. El SuperAdmin MUST NOT escribir ni ver contraseñas. La cuenta queda «Invitación pendiente» hasta que la persona crea su contraseña. Un conjunto puede tener varias administradoras. Owner y Tenant se siguen creando por el flujo de residentes (E06).

#### Scenario: Crear una administradora
- **WHEN** el SuperAdmin crea a «Carolina Ruiz», correo `carolina@ejemplo.test`, rol Admin del conjunto «Reserva del Parque»
- **THEN** la cuenta queda «Invitación pendiente», queda vinculada como administradora de ese conjunto y recibe el correo de invitación

#### Scenario: Crear un vigilante
- **WHEN** el SuperAdmin crea un usuario con rol Guard en un conjunto
- **THEN** la cuenta queda «Invitación pendiente» en ese conjunto y recibe el correo de invitación

#### Scenario: Crear la contraseña desde la invitación
- **WHEN** la persona abre el enlace de la invitación antes de 1 día y escribe una contraseña de 8 caracteres o más
- **THEN** la cuenta queda «Activo» y la persona ingresa a su superficie

#### Scenario: Invitación vencida
- **WHEN** la persona abre el enlace después de 1 día
- **THEN** ve que el enlace venció y que debe pedir una invitación nueva, y la cuenta sigue «Invitación pendiente»

#### Scenario: Rol no permitido
- **WHEN** la petición pide el rol SuperAdmin, Owner, Tenant o un rol que no existe
- **THEN** el sistema responde 400 con el error en el campo rol y no crea la cuenta

#### Scenario: Conjunto inexistente
- **WHEN** el conjunto elegido no existe
- **THEN** el sistema responde 400 con el error en el campo conjunto y no crea la cuenta

#### Scenario: Correo repetido
- **WHEN** el correo ya pertenece a otra cuenta
- **THEN** el sistema responde 409 «Ya existe una cuenta con este correo» y no crea otra

#### Scenario: Segunda administradora
- **WHEN** se crea un Admin para un conjunto que ya tiene una administradora activa
- **THEN** la cuenta se crea, queda vinculada al conjunto y las dos administradoras conservan su acceso

### Requirement: Creación sin duplicados por reintento
La creación SHALL recibir una llave única por solicitud. Si la misma llave llega otra vez del mismo SuperAdmin, el sistema MUST devolver la cuenta ya creada sin crear otra, sin enviar otro correo y sin otro registro de auditoría. La interfaz MUST conservar la llave mientras reintenta el mismo formulario.

#### Scenario: Doble clic o reintento por red
- **WHEN** la misma creación llega dos veces con la misma llave
- **THEN** existe una sola cuenta, la persona recibe un solo correo y las dos respuestas traen el mismo id

#### Scenario: Llave nueva con el mismo correo
- **WHEN** llega otra creación con una llave distinta y un correo que ya tiene cuenta
- **THEN** el sistema responde 409 «Ya existe una cuenta con este correo»

#### Scenario: Sin llave
- **WHEN** la creación llega sin llave
- **THEN** el sistema responde 400 y no crea la cuenta

### Requirement: Reenviar la invitación
El sistema SHALL reenviar la invitación a una cuenta en «Invitación pendiente», con un enlace nuevo válido por 1 día; el enlace anterior MUST dejar de servir. Para una cuenta ya activa MUST responder 409.

#### Scenario: Reenviar a pendiente
- **WHEN** el SuperAdmin reenvía la invitación de una cuenta pendiente
- **THEN** la persona recibe un enlace nuevo y el anterior ya no sirve

#### Scenario: Cuenta ya activa
- **WHEN** el SuperAdmin reenvía la invitación de una cuenta que ya creó su contraseña
- **THEN** el sistema responde 409 «Esta cuenta ya está activa»

### Requirement: Editar un usuario
El sistema SHALL permitir editar el nombre y el correo de un usuario que no sea SuperAdmin. El correo nuevo MUST ser único. El rol y el conjunto MUST NOT cambiarse desde aquí. Dos ediciones simultáneas del mismo usuario MUST resolverse con 409 para la segunda.

#### Scenario: Cambiar el nombre
- **WHEN** el SuperAdmin cambia el nombre de «Carolina Ruiz» a «Carolina Ruiz Pérez»
- **THEN** el cambio se guarda y la lista muestra el nombre nuevo

#### Scenario: Correo de otra cuenta
- **WHEN** el correo nuevo ya pertenece a otra cuenta
- **THEN** el sistema responde 409 con el error en el campo correo y no guarda

#### Scenario: Cambio de correo
- **WHEN** el SuperAdmin cambia el correo de una cuenta activa
- **THEN** la persona ingresa desde entonces con el correo nuevo y sus sesiones abiertas se cierran

#### Scenario: Edición simultánea
- **WHEN** dos ediciones del mismo usuario llegan con la misma versión
- **THEN** la primera se guarda y la segunda recibe 409 «Alguien cambió este usuario. Recarga para ver los datos actuales.»

### Requirement: Desactivar y reactivar sin borrar
El sistema SHALL desactivar y reactivar cuentas que no sean SuperAdmin y MUST NOT borrarlas. Una cuenta desactivada MUST NOT ingresar ni renovar su sesión, y sus refresh tokens MUST revocarse; el access token ya emitido sigue válido hasta vencer (15 minutos como máximo). Su historial (bitácora, pagos, PQRS) se conserva. Repetir la misma acción no cambia nada.

#### Scenario: Desactivar
- **WHEN** el SuperAdmin desactiva a un vigilante y confirma
- **THEN** la cuenta queda «Desactivado», su próxima renovación de sesión falla y no puede volver a ingresar

#### Scenario: Acceso abierto al desactivar
- **WHEN** la persona tenía la aplicación abierta al momento de desactivarla
- **THEN** sigue operando como máximo 15 minutos, hasta que vence su access token, y luego la renovación falla y vuelve al ingreso

#### Scenario: Desactivar dos veces
- **WHEN** llega desactivar para una cuenta ya desactivada
- **THEN** responde 204 sin cambios y sin otro registro de auditoría

#### Scenario: Ingreso de cuenta desactivada
- **WHEN** una cuenta desactivada intenta ingresar con su contraseña correcta
- **THEN** el sistema responde con el mismo error de credenciales inválidas, sin revelar que está desactivada

#### Scenario: Reactivar
- **WHEN** el SuperAdmin reactiva la cuenta
- **THEN** la persona vuelve a ingresar con su contraseña de siempre

#### Scenario: No hay borrado
- **WHEN** alguien llama un borrado de usuario
- **THEN** no existe la operación y la cuenta no se elimina

### Requirement: Auditoría de las cuentas
El sistema SHALL registrar cada creación, edición, desactivación, reactivación y reenvío de invitación con el autor, la fecha y hora, la cuenta y, en la edición, el valor anterior y el nuevo de cada campo. El registro MUST guardarse en la misma transacción que el cambio, MUST NOT editarse ni borrarse y MUST NOT incluir contraseñas ni tokens. El SuperAdmin SHALL ver el historial en el detalle del usuario.

#### Scenario: Registro de una edición
- **WHEN** el SuperAdmin cambia el correo de una cuenta
- **THEN** queda un registro con el SuperAdmin, la hora, la acción «Edición» y el correo anterior y el nuevo

#### Scenario: Historial en el detalle
- **WHEN** el SuperAdmin abre el detalle de un usuario
- **THEN** ve sus acciones de la más reciente a la más antigua, con autor y fecha

#### Scenario: El cambio falla
- **WHEN** guardar el cambio de la cuenta falla
- **THEN** no queda registro de auditoría de ese cambio

#### Scenario: Sin datos secretos
- **WHEN** se crea una cuenta o se reenvía la invitación
- **THEN** el registro no contiene el token de la invitación ni ninguna contraseña

#### Scenario: Registro inmutable
- **WHEN** alguien intenta modificar o borrar un registro de auditoría
- **THEN** no existe la operación en la API y el registro no cambia
