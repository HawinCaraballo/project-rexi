# Spec Delta

## Purpose

Define cómo ingresa el vigilante a portería y cómo la administradora le da acceso: con correo y contraseña, igual que los demás roles, sin usuario ni PIN.

## ADDED Requirements

### Requirement: Ingreso del vigilante con correo y contraseña
El vigilante SHALL ingresar a portería con su correo y su contraseña, con las mismas reglas que los demás roles: contraseña de 8 caracteres o más, mensaje de error que no dice qué dato falló y bloqueo de 15 minutos después de 5 intentos fallidos. El ingreso MUST NOT pedir usuario ni PIN. En un equipo compartido, el navegador MUST NOT guardar ni autocompletar la contraseña.

#### Scenario: Ingreso correcto
- **WHEN** un vigilante activo escribe su correo y su contraseña en `/porteria/ingreso`
- **THEN** ingresa y pasa a «Recibir turno» a su nombre

#### Scenario: Datos incorrectos
- **WHEN** el correo o la contraseña no coinciden
- **THEN** ve «El correo o la contraseña no coinciden.», el mismo texto que los demás roles, sin saber cuál de los dos falló

#### Scenario: Bloqueo por intentos
- **WHEN** el vigilante falla 5 veces seguidas
- **THEN** ve «Demasiados intentos. Espera 15 minutos e intenta de nuevo.» y no puede ingresar durante 15 minutos

#### Scenario: Olvidó la contraseña
- **WHEN** el vigilante elige «¿Olvidaste tu contraseña?»
- **THEN** recibe el enlace de recuperación en su correo, igual que los demás roles

#### Scenario: Ingreso por el formulario común
- **WHEN** un vigilante ingresa por `/residente/ingresar`
- **THEN** lo lleva a portería, a «Recibir turno»

#### Scenario: Sin campos de PIN
- **WHEN** cualquiera abre `/porteria/ingreso`
- **THEN** solo ve los campos correo y contraseña, sin usuario ni PIN

### Requirement: Alta del vigilante con invitación
La administradora SHALL crear vigilantes en Portería con nombre y correo. El vigilante MUST recibir una invitación por correo válida por 1 día para crear su contraseña. La interfaz MUST NOT mostrar ni generar usuario, PIN temporal ni la acción «Restablecer PIN».

#### Scenario: Nuevo vigilante
- **WHEN** la administradora crea a un vigilante con nombre y correo
- **THEN** el vigilante queda «Invitación pendiente» y ve el aviso de que le enviamos la invitación a su correo

#### Scenario: Vigilante sin correo
- **WHEN** la administradora intenta guardar un vigilante sin correo
- **THEN** ve el error «Escribe el correo» y no se crea

#### Scenario: Sin restablecer PIN
- **WHEN** la administradora abre la lista de vigilantes
- **THEN** cada vigilante tiene «Dar de baja» y no tiene «Restablecer PIN»

### Requirement: Portería sin conexión
Sin conexión, el equipo de portería SHALL permitir seguir solo la sesión que ya estaba abierta. Un ingreso nuevo MUST requerir conexión, porque la contraseña solo se valida en el servidor.

#### Scenario: Sesión abierta y se cae el internet
- **WHEN** el vigilante ya había ingresado y se pierde la conexión
- **THEN** sigue registrando en la bitácora sin conexión, como hoy

#### Scenario: Ingreso nuevo sin conexión
- **WHEN** un vigilante intenta ingresar sin conexión
- **THEN** ve que necesita conexión para ingresar y no entra
