## ADDED Requirements

### Requirement: Crear una solicitud de mantenimiento
El sistema SHALL permitir a un residente o a la administradora crear una solicitud con zona común, descripción de al menos 10 caracteres y foto opcional, y MUST rechazar solicitudes sin zona o sin descripción.

#### Scenario: Solicitud del residente
- **WHEN** un residente reporta «El ascensor de la torre A hace ruido» con foto
- **THEN** se crea un ticket «Nuevo» con consecutivo y la administración lo ve en su bandeja

#### Scenario: Sin descripción
- **WHEN** la solicitud no trae descripción suficiente
- **THEN** el sistema rechaza con un error en el campo

### Requirement: Asignar y dar seguimiento
El sistema SHALL permitir a la administradora asignar el ticket a un proveedor, cambiar su estado entre nuevo, asignado, en curso, resuelto y cerrado, y MUST dejar cada cambio en la bitácora con quién y cuándo.

#### Scenario: Asignar a un proveedor
- **WHEN** la administradora asigna el ticket a «Ascensores del Norte»
- **THEN** el ticket queda «Asignado» y la bitácora lo registra

#### Scenario: Transición no permitida
- **WHEN** la administradora intenta cerrar un ticket «Nuevo» sin pasar por resuelto
- **THEN** el sistema responde 409 y explica el siguiente paso

#### Scenario: Dos cambios a la vez
- **WHEN** dos personas cambian el estado del mismo ticket al mismo tiempo
- **THEN** una se aplica y la otra recibe 409

### Requirement: El residente ve el avance
El sistema SHALL mostrar al residente el estado de sus solicitudes y avisarle al resolverse, y MUST NOT mostrarle solicitudes de otras personas salvo las públicas del conjunto.

#### Scenario: Seguir mi solicitud
- **WHEN** el residente abre su solicitud asignada
- **THEN** ve el estado y la última nota de la administración

#### Scenario: Ticket resuelto
- **WHEN** la administración marca resuelto
- **THEN** el residente recibe un aviso y puede confirmar o reabrir una vez

### Requirement: Directorio de proveedores e historial
El sistema SHALL mantener un directorio de proveedores con nombre, especialidad y contacto, y un historial de intervenciones por zona.

#### Scenario: Historial de una zona
- **WHEN** la administradora abre el historial del ascensor de la torre A
- **THEN** ve los tickets anteriores con proveedor, fecha y resultado

#### Scenario: Proveedor inactivo
- **WHEN** la administradora desactiva un proveedor
- **THEN** no aparece para nuevas asignaciones y conserva su historial
