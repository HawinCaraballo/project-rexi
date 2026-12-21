## ADDED Requirements

### Requirement: Reportar una novedad
El sistema SHALL permitir a un residente o a portería reportar una novedad con descripción de al menos 10 caracteres, ubicación (zona o unidad) y foto opcional, y MUST rechazar reportes vacíos.

#### Scenario: Reporte del residente
- **WHEN** el residente reporta «Hay una fuga de agua en el parqueadero del sótano 1»
- **THEN** se crea la novedad «Nueva» y la administración la ve en su bandeja

#### Scenario: Descripción corta
- **WHEN** la descripción tiene menos de 10 caracteres
- **THEN** el sistema rechaza con un error en el campo

#### Scenario: Reporte de portería
- **WHEN** el vigilante reporta una novedad durante su turno
- **THEN** la novedad queda registrada con quién la reportó

### Requirement: Bandeja por prioridad y estados
El sistema SHALL mostrar a la administración las novedades ordenadas por prioridad y antigüedad, y permitir cambiar su estado entre nueva, en revisión, atendida y descartada con nota, dejando bitácora.

#### Scenario: Orden de la bandeja
- **WHEN** hay una novedad urgente y una baja
- **THEN** la urgente aparece primero

#### Scenario: Atender
- **WHEN** la administradora marca «Atendida» con una nota
- **THEN** el reportante recibe un aviso con la nota

### Requirement: Cambiar la prioridad
El sistema SHALL permitir a la administración cambiar la prioridad sugerida y MUST guardar quién la cambió y la sugerencia original.

#### Scenario: Corregir la prioridad
- **WHEN** la administradora cambia «Media» a «Alta»
- **THEN** la novedad queda «Alta» y se guarda la sugerencia original y quién la cambió
