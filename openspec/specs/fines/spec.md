# fines Specification

## Purpose

Ciclo de vida de una multa del conjunto: portería la propone, la administración la aprueba, rechaza o anula, y el residente la conoce, con su historial y los avisos de cada paso.

## Requirements

### Requirement: Vigilante propone una multa
El sistema SHALL permitir que un vigilante proponga una multa contra una unidad de su conjunto, con la unidad, la falta cometida (texto de hasta 160 caracteres), una descripción de lo ocurrido y, de forma opcional, una foto de evidencia. La multa propuesta MUST quedar en estado «Por aprobar», sin valor y sin efecto sobre la cuenta de la unidad.

#### Scenario: Propuesta válida
- **WHEN** un vigilante envía la unidad, la falta y la descripción
- **THEN** el sistema crea la multa en estado «Por aprobar», registra quién la propuso y cuándo, y avisa a la administración

#### Scenario: Falta de datos obligatorios
- **WHEN** el vigilante envía la propuesta sin unidad, sin falta o sin descripción
- **THEN** el sistema rechaza la propuesta e indica qué campo falta, sin crear la multa

#### Scenario: Unidad de otro conjunto
- **WHEN** el vigilante propone una multa a una unidad que no es de su conjunto
- **THEN** el sistema responde que la unidad no existe y no crea la multa

#### Scenario: Rol sin permiso
- **WHEN** un residente intenta proponer una multa
- **THEN** el sistema responde que no tiene permiso

### Requirement: Administración decide la multa
El sistema SHALL permitir que la administración del conjunto apruebe o rechace una multa «Por aprobar». Al aprobar, la administración MUST fijar el valor en pesos (mayor que cero); al rechazar, MUST escribir un motivo. Un vigilante MUST NOT poder fijar ni cambiar el valor.

#### Scenario: Aprobar con valor
- **WHEN** la administración aprueba una multa e indica un valor mayor que cero
- **THEN** la multa pasa a «Aprobada», queda con su valor, quién la aprobó y cuándo, y se avisa al residente

#### Scenario: Aprobar sin valor
- **WHEN** la administración intenta aprobar sin valor o con valor cero o negativo
- **THEN** el sistema rechaza la acción y la multa sigue «Por aprobar»

#### Scenario: Rechazar con motivo
- **WHEN** la administración rechaza una multa e indica el motivo
- **THEN** la multa pasa a «Rechazada», no genera cobro alguno y el vigilante puede ver el motivo

#### Scenario: Rechazar sin motivo
- **WHEN** la administración intenta rechazar sin escribir el motivo
- **THEN** el sistema rechaza la acción y la multa sigue «Por aprobar»

#### Scenario: Decidir una multa ya decidida
- **WHEN** la administración intenta aprobar o rechazar una multa que ya no está «Por aprobar»
- **THEN** el sistema responde que la multa ya fue decidida y no cambia nada

### Requirement: Residente conoce la multa
El sistema SHALL mostrar al residente sin retirar de la unidad multada cada multa aprobada, con la falta, la descripción, el valor, la fecha y el plazo que le queda para apelar. El sistema MUST NOT mostrar al residente las multas «Por aprobar» ni «Rechazadas».

#### Scenario: Multa aprobada visible
- **WHEN** un residente de la unidad abre sus multas después de que una fue aprobada
- **THEN** ve la multa con su valor y la fecha límite para apelar

#### Scenario: Multa por aprobar oculta
- **WHEN** existe una multa «Por aprobar» contra su unidad
- **THEN** el residente no la ve

#### Scenario: Residente de otra unidad
- **WHEN** un residente consulta una multa de otra unidad
- **THEN** el sistema responde que no existe

#### Scenario: Aviso de la multa
- **WHEN** la administración aprueba una multa
- **THEN** el sistema registra el aviso al residente; su entrega por app o correo queda como *Dato pendiente* mientras no exista proveedor de mensajes

### Requirement: Multa firme
El sistema SHALL considerar «Firme» una multa aprobada cuando vence el plazo de apelación sin que se haya apelado. El plazo MUST contarse en días hábiles de Colombia (con festivos) desde que se aprobó. El sistema MUST pasar las multas a «Firme» sin intervención de una persona.

#### Scenario: Plazo vencido sin apelar
- **WHEN** pasan 5 días hábiles desde la aprobación y el residente no apeló
- **THEN** la multa pasa a «Firme»

#### Scenario: Plazo con festivo
- **WHEN** un festivo cae dentro del plazo de apelación
- **THEN** ese día no cuenta como día hábil

### Requirement: Administración anula una multa
El sistema SHALL permitir que la administración anule una multa «Aprobada», «Firme» o con apelación resuelta a favor del cobro, siempre que todavía no se haya cobrado en una cuota enviada. La anulación MUST pedir un motivo y MUST dejar la multa visible en el historial como «Anulada».

#### Scenario: Anular antes del cobro
- **WHEN** la administración anula una multa firme que no se ha cobrado, con motivo
- **THEN** la multa pasa a «Anulada», no se cobra y se avisa al residente

#### Scenario: Anular lo ya cobrado
- **WHEN** la administración intenta anular una multa que ya va en una cuota enviada
- **THEN** el sistema rechaza la acción e indica que ya fue cobrada

### Requirement: Historial de la multa
El sistema SHALL guardar, para cada multa, el registro de cada cambio de estado con quién lo hizo, cuándo y el motivo si lo hubo. Ese historial MUST ser visible para la administración y MUST NOT poder editarse.

#### Scenario: Ver el historial
- **WHEN** la administración abre el detalle de una multa
- **THEN** ve cada paso con su autor, fecha y motivo, del más antiguo al más reciente

### Requirement: Listado de multas de la administración
El sistema SHALL ofrecer a la administración una lista de las multas del conjunto, paginada y filtrable por estado y por torre, con un contador de las «Por aprobar».

#### Scenario: Filtrar por estado
- **WHEN** la administración filtra por «Por aprobar»
- **THEN** la lista muestra solo esas multas, de la más antigua a la más reciente

#### Scenario: Sin multas
- **WHEN** el conjunto no tiene multas
- **THEN** la lista muestra un estado vacío que explica cómo llegan las multas
