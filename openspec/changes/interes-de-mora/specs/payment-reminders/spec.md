## ADDED Requirements

### Requirement: Aviso antes del vencimiento
El sistema SHALL avisar al residente que paga la cuota unos días antes del vencimiento, con los días definidos por la administración (por defecto 5, *Supuesto*), y MUST NOT avisar a quien ya pagó.

#### Scenario: Cuota por vencer
- **WHEN** faltan 5 días para el vencimiento de una cuota sin pagar
- **THEN** el residente recibe un aviso en la app con el valor y la fecha

#### Scenario: Cuota ya pagada
- **WHEN** la cuota está pagada
- **THEN** no se envía aviso

### Requirement: Aviso al vencer
El sistema SHALL avisar una sola vez cuando una cuota vence sin pago, e indicar el interés que empieza a correr.

#### Scenario: Cuota vencida
- **WHEN** vence una cuota sin pagar
- **THEN** el residente recibe un aviso con el valor y el interés de mora

#### Scenario: Aviso repetido
- **WHEN** la tarea corre dos veces el mismo día
- **THEN** el residente recibe un solo aviso
