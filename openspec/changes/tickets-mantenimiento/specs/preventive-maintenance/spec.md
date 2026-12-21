## ADDED Requirements

### Requirement: Tareas preventivas periódicas
El sistema SHALL permitir definir una tarea preventiva con zona, descripción, periodicidad (días, meses o años) y próxima fecha, y MUST crear un ticket automáticamente cuando llegue la fecha.

#### Scenario: Llega la fecha
- **WHEN** llega la fecha de «Revisión de bombas»
- **THEN** el sistema crea un ticket «Nuevo» con esa descripción y calcula la siguiente fecha

#### Scenario: Una sola vez por fecha
- **WHEN** el proceso corre dos veces el mismo día
- **THEN** se crea un solo ticket

### Requirement: Pausar y retirar
El sistema SHALL permitir pausar o retirar una tarea preventiva, y MUST NOT crear tickets mientras esté pausada.

#### Scenario: Pausar
- **WHEN** la administradora pausa una tarea
- **THEN** no se crean tickets hasta reanudarla

#### Scenario: Aviso previo
- **WHEN** faltan 7 días para una tarea
- **THEN** la administración recibe un aviso de la tarea próxima
