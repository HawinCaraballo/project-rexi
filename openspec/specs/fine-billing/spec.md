# fine-billing Specification

## Purpose

Cobro de las multas firmes en la cuota de administración de la unidad y cómo se ven en la cuenta y en el recibo.

## Requirements

### Requirement: Las multas firmes se cobran en la cuota
El sistema SHALL incluir, al generar la cuota de una unidad, el valor de todas sus multas «Firmes» que aún no se hayan cobrado, como una línea aparte llamada «Multas». El sistema MUST NOT incluir multas en otro estado. La línea de multas MUST sumarse al total de la cuota.

#### Scenario: Unidad con una multa firme
- **WHEN** se genera la cuota de una unidad con una multa firme de $100.000
- **THEN** la cuota muestra la línea «Multas» de $100.000 y su total la incluye

#### Scenario: Unidad con varias multas
- **WHEN** la unidad tiene dos multas firmes sin cobrar
- **THEN** la línea «Multas» suma ambas y el detalle las lista una por una

#### Scenario: Multa que aún no es firme
- **WHEN** la unidad tiene una multa «Aprobada» o «En apelación»
- **THEN** la cuota no la incluye

#### Scenario: Unidad sin multas
- **WHEN** la unidad no tiene multas firmes sin cobrar
- **THEN** la cuota queda igual que antes de este cambio y no muestra la línea «Multas»

### Requirement: Una multa se cobra una sola vez
El sistema SHALL marcar una multa como «Cobrada» cuando la cuota que la incluye se envía a los residentes, y MUST NOT incluirla en ninguna otra cuota.

#### Scenario: Cuota enviada
- **WHEN** la administración envía los recibos de un periodo
- **THEN** las multas incluidas pasan a «Cobrada»

#### Scenario: Cuota anulada antes de enviarse
- **WHEN** la administración anula el borrador de cuotas de un periodo
- **THEN** las multas incluidas vuelven a «Firme» y se cobran en la siguiente cuota que se genere

#### Scenario: Nueva generación del mismo periodo
- **WHEN** se vuelve a generar el borrador de un periodo
- **THEN** cada multa firme aparece una sola vez

### Requirement: Las multas se ven en la cuenta y el recibo
El sistema SHALL mostrar la línea «Multas» en el detalle de la cuota del residente (Mi cuenta), en el estado de cuenta de la administración y en el recibo, de modo que el residente identifique qué parte de lo que paga es una multa.

#### Scenario: Mi cuenta con multa
- **WHEN** el residente abre una cuota que incluye multas
- **THEN** ve la línea «Multas» con el valor y las multas que la componen

#### Scenario: Recibo
- **WHEN** se genera el recibo de un pago que cubre una cuota con multas
- **THEN** el recibo muestra la línea «Multas»

### Requirement: La multa no genera interés por sí sola
El sistema MUST NOT cobrar interés de mora sobre el valor de las multas mientras la administración y el abogado no definan la regla (*Supuesto*). El valor de la multa MUST contarse en el saldo de la cuota como cualquier otro componente.

#### Scenario: Cuota con multa vencida
- **WHEN** una cuota que incluye multas se vence sin pagar
- **THEN** el saldo incluye el valor de las multas y no se le suma interés por ellas
