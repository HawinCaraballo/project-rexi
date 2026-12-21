## ADDED Requirements

### Requirement: La administración sube documentos del conjunto
El sistema SHALL permitir a la administradora subir un documento (PDF, hasta 20 MB) con título, tipo (reglamento, manual, acta, otro), versión y fecha de vigencia, y MUST rechazar archivos que no sean PDF o excedan el tamaño.

#### Scenario: Subir el reglamento
- **WHEN** la administradora sube «Reglamento de propiedad horizontal v3» en PDF
- **THEN** queda guardado como vigente y los residentes lo ven en la biblioteca

#### Scenario: Archivo inválido
- **WHEN** la administradora sube un archivo .exe o de más de 20 MB
- **THEN** el sistema rechaza con un error en el campo

### Requirement: Versiones y vigencia
El sistema SHALL conservar las versiones anteriores de un documento y MUST usar solo la versión vigente para consultar y para el bot.

#### Scenario: Nueva versión
- **WHEN** la administradora sube la v4 del reglamento
- **THEN** la v4 pasa a vigente, la v3 queda en el historial y el bot usa la v4

#### Scenario: Retirar un documento
- **WHEN** la administradora retira un documento
- **THEN** deja de verse para los residentes y del bot

### Requirement: Indexación del documento
El sistema SHALL dividir el documento en fragmentos con su página y sección, generar sus embeddings en segundo plano y MUST informar el estado (pendiente, indexado, con error) a la administradora.

#### Scenario: Indexado correcto
- **WHEN** termina la indexación
- **THEN** el documento muestra «Listo para consultar»

#### Scenario: PDF escaneado
- **WHEN** el PDF no tiene texto extraíble
- **THEN** el estado es «Con error: no se pudo leer el texto» y el bot no lo usa

### Requirement: Los residentes ven los documentos del conjunto
El sistema SHALL mostrar a los residentes solo los documentos vigentes de su conjunto y MUST NOT mostrar los de otros conjuntos.

#### Scenario: Biblioteca
- **WHEN** el residente abre «Documentos»
- **THEN** ve y descarga los documentos vigentes de su conjunto

#### Scenario: Otro conjunto
- **WHEN** consulta un documento de otro conjunto
- **THEN** el sistema responde 404
