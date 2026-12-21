## ADDED Requirements

### Requirement: Autorización expresa antes de registrar el rostro
El sistema SHALL pedir una autorización explícita, informada y separada de cualquier otra antes de capturar el rostro, con finalidad, retención y derechos, y MUST NOT capturar el rostro sin ella ni obligar al residente a registrarlo.

#### Scenario: Autorizar
- **WHEN** el residente lee el aviso y toca «Autorizo»
- **THEN** el sistema guarda la autorización con fecha y hora y habilita la captura

#### Scenario: No autorizar
- **WHEN** el residente toca «No autorizo»
- **THEN** no se captura nada y el residente sigue usando la app con normalidad

#### Scenario: Registro opcional
- **WHEN** el residente nunca registra su rostro
- **THEN** su cuenta y su ingreso por los demás métodos no cambian

### Requirement: Registrar el rostro
El sistema SHALL permitir al residente registrar su rostro con una captura guiada, enviarla al servicio de reconocimiento y guardar solo el identificador devuelto, y MUST descartar la imagen tras el registro.

#### Scenario: Registro correcto
- **WHEN** el residente captura una foto frontal con buena luz
- **THEN** el sistema guarda el identificador, descarta la imagen y muestra «Rostro registrado»

#### Scenario: Foto no válida
- **WHEN** la foto no tiene un rostro claro o tiene varios
- **THEN** el sistema pide repetirla con una instrucción concreta

### Requirement: Retirar y borrar el rostro
El sistema SHALL permitir al residente retirar su autorización y borrar su rostro en cualquier momento, y MUST borrarlo también en el servicio externo.

#### Scenario: Retirar
- **WHEN** el residente retira su autorización
- **THEN** el identificador se borra de Rexi y del servicio externo y portería deja de reconocerlo

#### Scenario: Cierre de acceso
- **WHEN** la administración revoca el acceso del residente o termina su contrato
- **THEN** su rostro se borra automáticamente

### Requirement: Menores y terceros
El sistema SHALL permitir registrar el rostro solo al titular adulto con cuenta, y MUST NOT permitir registrar el de menores ni el de otras personas.

#### Scenario: Familiar sin cuenta
- **WHEN** el propietario intenta registrar el rostro de un familiar sin cuenta
- **THEN** el sistema no lo permite y explica que cada persona se registra con su cuenta
