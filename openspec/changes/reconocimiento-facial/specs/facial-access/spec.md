## ADDED Requirements

### Requirement: El reconocimiento propone, el vigilante confirma
El sistema SHALL buscar el rostro capturado en portería entre los residentes del conjunto con rostro registrado y mostrar la ficha de la coincidencia más probable para que el vigilante la confirme, y MUST NOT abrir ni registrar la entrada sin esa confirmación.

#### Scenario: Coincidencia
- **WHEN** portería captura el rostro de un residente registrado
- **THEN** muestra «Autorizado | Propietario | Nombre | Unidad» y el botón «Registrar entrada»

#### Scenario: Sin coincidencia
- **WHEN** no hay coincidencia sobre el umbral
- **THEN** portería ve «No se encontró» y sigue con QR, placa, documento o unidad

#### Scenario: Confirmar
- **WHEN** el vigilante toca «Registrar entrada»
- **THEN** la entrada queda en la bitácora con el método «Rostro»

### Requirement: Solo el conjunto, sin guardar la captura
El sistema SHALL buscar solo entre los residentes del conjunto del vigilante y MUST descartar la imagen de la captura después de procesarla.

#### Scenario: Otro conjunto
- **WHEN** el rostro pertenece a un residente de otro conjunto
- **THEN** no hay coincidencia

#### Scenario: Sin captura guardada
- **WHEN** termina la búsqueda
- **THEN** la imagen capturada no queda guardada en ningún lado

### Requirement: Respaldo cuando falla
El sistema SHALL permitir seguir con los métodos actuales si falla la cámara o el servicio, y MUST NOT bloquear el ingreso.

#### Scenario: Servicio caído
- **WHEN** el servicio de reconocimiento no responde
- **THEN** portería ve «Reconocimiento no disponible» y usa los otros métodos

### Requirement: Bitácora sin datos biométricos
El sistema SHALL registrar en la bitácora el método, la hora y quién confirmó, y MUST NOT guardar la imagen ni el vector del rostro en la bitácora.

#### Scenario: Entrada por rostro
- **WHEN** se confirma una entrada por rostro
- **THEN** la bitácora muestra «Rostro» como método y nada biométrico
