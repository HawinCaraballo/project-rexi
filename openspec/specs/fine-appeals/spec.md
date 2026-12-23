# fine-appeals Specification

## Purpose

Apelación del residente contra una multa aprobada, dentro de su plazo, y su resolución por la administración.

## Requirements

### Requirement: Residente apela una multa aprobada
El sistema SHALL permitir que un residente sin retirar de la unidad apele una multa «Aprobada» dentro del plazo de apelación, con un motivo obligatorio de hasta 500 caracteres y, de forma opcional, un archivo de soporte (PDF, JPG o PNG). Una multa MUST poder apelarse una sola vez.

#### Scenario: Apelación dentro del plazo
- **WHEN** el residente envía el motivo antes de que venza el plazo
- **THEN** la multa pasa a «En apelación», queda registrada la apelación con su autor y fecha, y se avisa a la administración

#### Scenario: Apelación sin motivo
- **WHEN** el residente envía la apelación sin motivo
- **THEN** el sistema la rechaza e indica que falta el motivo, y la multa sigue «Aprobada»

#### Scenario: Plazo vencido
- **WHEN** el residente intenta apelar después de que venció el plazo
- **THEN** el sistema responde que el plazo terminó y no registra la apelación

#### Scenario: Segunda apelación
- **WHEN** el residente intenta apelar una multa que ya fue apelada
- **THEN** el sistema responde que ya se apeló y no registra otra

#### Scenario: Multa que no se puede apelar
- **WHEN** el residente intenta apelar una multa «Por aprobar», «Rechazada», «Firme» o «Anulada»
- **THEN** el sistema rechaza la acción

### Requirement: Administración resuelve la apelación
El sistema SHALL permitir que la administración acepte o rechace una apelación, y MUST pedir un motivo en ambos casos. Aceptar MUST dejar la multa «Sin efecto» y sin cobro. Rechazar MUST dejar la multa «Firme». Quien resolvió MUST quedar registrado.

#### Scenario: Aceptar la apelación
- **WHEN** la administración acepta la apelación con un motivo
- **THEN** la multa pasa a «Sin efecto», no se cobra y se avisa al residente con el motivo

#### Scenario: Rechazar la apelación
- **WHEN** la administración rechaza la apelación con un motivo
- **THEN** la multa pasa a «Firme», queda lista para cobrarse y se avisa al residente con el motivo

#### Scenario: Resolver sin motivo
- **WHEN** la administración intenta resolver la apelación sin motivo
- **THEN** el sistema rechaza la acción y la apelación sigue pendiente

#### Scenario: Apelación ya resuelta
- **WHEN** la administración intenta resolver una apelación que ya fue resuelta
- **THEN** el sistema responde que ya fue resuelta y no cambia nada

### Requirement: Plazo de apelación detenido
El sistema MUST NOT pasar a «Firme» una multa mientras tenga una apelación pendiente, aunque el plazo de apelación ya haya vencido.

#### Scenario: Apelación pendiente al vencer el plazo
- **WHEN** vence el plazo de una multa que está «En apelación»
- **THEN** la multa sigue «En apelación» hasta que la administración resuelva

### Requirement: Bandeja de apelaciones
El sistema SHALL ofrecer a la administración la lista de apelaciones pendientes, de la más antigua a la más reciente, con la multa, el motivo del residente y el soporte adjunto.

#### Scenario: Ver una apelación
- **WHEN** la administración abre una apelación pendiente
- **THEN** ve la multa, la evidencia del vigilante, el motivo del residente y el archivo de soporte si lo hay
