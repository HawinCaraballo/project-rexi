## ADDED Requirements

### Requirement: Bandeja de notificaciones
El sistema SHALL mostrar a cada usuario sus notificaciones en orden de más reciente a más antigua, con un contador de no leídas, y MUST mostrar solo las suyas.

#### Scenario: Notificaciones nuevas
- **WHEN** el residente tiene dos notificaciones sin leer
- **THEN** la campana muestra «2» y la lista las muestra marcadas como nuevas

#### Scenario: Sin notificaciones
- **WHEN** el usuario no tiene notificaciones
- **THEN** la pantalla muestra un mensaje de vacío con cómo se llenará

#### Scenario: Aislamiento
- **WHEN** un usuario consulta sus notificaciones
- **THEN** no ve las de otra persona ni las de otro conjunto

### Requirement: Marcar como leída y abrir
El sistema SHALL marcar una notificación como leída al abrirla, permitir marcar todas como leídas y llevar al detalle de lo que avisa.

#### Scenario: Abrir una notificación
- **WHEN** el residente toca «Llegó una encomienda»
- **THEN** la notificación queda leída y lo lleva a Encomiendas

#### Scenario: Marcar todas
- **WHEN** el residente toca «Marcar todas como leídas»
- **THEN** el contador queda en 0

### Requirement: Preferencias de canal
El sistema SHALL permitir a cada persona elegir por qué canal recibe cada tipo de aviso, y MUST dejar los avisos críticos (seguridad de la cuenta y bloqueos por mora) siempre dentro de la app.

#### Scenario: Apagar el correo de comunicados
- **WHEN** el residente apaga el correo para comunicados
- **THEN** sigue viendo el comunicado en la app y no recibe correo

#### Scenario: Aviso crítico
- **WHEN** el residente intenta apagar todos los canales de un bloqueo por mora
- **THEN** el aviso sigue llegando dentro de la app
