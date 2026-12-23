## ADDED Requirements

### Requirement: La administración define una cuota extraordinaria
El sistema SHALL permitir a la administradora crear una cuota extraordinaria con nombre, motivo, referencia del acta (opcional), fecha de cobro y una forma de reparto: por coeficiente de copropiedad sobre un valor total, o un valor fijo igual para todas las unidades. El sistema MUST rechazar valores menores o iguales a cero y fechas de cobro anteriores a hoy.

#### Scenario: Reparto por coeficiente
- **WHEN** la administradora crea una extraordinaria de $10.000.000 repartida por coeficiente con fecha de cobro el 1 de marzo
- **THEN** cada unidad queda con su parte proporcional a su coeficiente y la suma de las partes es igual al valor total

#### Scenario: Valor fijo por unidad
- **WHEN** la administradora crea una extraordinaria de $50.000 fijos por unidad
- **THEN** cada unidad del conjunto queda con $50.000

#### Scenario: Valor inválido
- **WHEN** la administradora intenta crear una extraordinaria con valor 0, con un valor que en pesos enteros queda en 0 o con fecha de cobro pasada
- **THEN** el sistema responde con un error de validación en el campo y no crea nada

#### Scenario: Ver el reparto antes de guardar
- **WHEN** la administradora escribe el valor total de una extraordinaria por coeficiente y pide ver cuánto paga cada unidad
- **THEN** ve el valor de cada unidad y la suma exacta, con el mismo cálculo que se usa al guardar, y no se crea nada

### Requirement: La extraordinaria se cobra en la cuota del periodo de su fecha
El sistema SHALL sumar la parte de cada unidad a la cuota del periodo que contiene la fecha de cobro, en la línea de extraordinaria, y MUST incluirla en el total de la cuota. El detalle de la cuota MUST mostrar el nombre de la extraordinaria.

#### Scenario: Generar la cuota del periodo
- **WHEN** se genera la cuota de marzo y hay una extraordinaria con fecha de cobro el 1 de marzo
- **THEN** la cuota de cada unidad incluye su parte como «Extraordinaria» con el nombre de la cuota y el total la suma

#### Scenario: Periodo sin extraordinaria
- **WHEN** se genera la cuota de un periodo sin extraordinarias
- **THEN** la cuota queda igual que antes de este cambio

#### Scenario: Varias extraordinarias en el mismo periodo
- **WHEN** hay dos extraordinarias con fecha de cobro en el mismo periodo
- **THEN** la línea de extraordinaria suma ambas y el detalle las lista por separado

### Requirement: Editar y cancelar mientras no se haya cobrado
El sistema SHALL permitir editar o cancelar una extraordinaria mientras la cuota que la incluye no haya sido enviada. El sistema MUST rechazar la edición o la cancelación de una extraordinaria ya cobrada en una cuota enviada.

#### Scenario: Cancelar antes de enviar
- **WHEN** la administradora cancela una extraordinaria cuya cuota está en borrador
- **THEN** la extraordinaria queda cancelada y las cuotas en borrador se recalculan sin ella

#### Scenario: Cancelar una ya cobrada
- **WHEN** la administradora intenta cancelar una extraordinaria incluida en una cuota enviada
- **THEN** el sistema responde 409 y explica que ya se cobró

### Requirement: Cambios al mismo tiempo que se generan las cuotas
El sistema MUST impedir que una cuota quede con una parte que ya no corresponde a su extraordinaria cuando esta se edita o se cancela al mismo tiempo que se generan las cuotas del mes. Solo SHALL guardarse el primero de los dos cambios; el otro responde 409.

#### Scenario: Las cuotas se generan primero
- **WHEN** las cuotas del mes se generan mientras la administradora edita o cancela la extraordinaria
- **THEN** la edición o la cancelación responde 409 y las cuotas conservan la parte acordada

#### Scenario: El cambio se guarda primero
- **WHEN** la extraordinaria se edita o se cancela mientras se generan las cuotas del mes
- **THEN** la generación responde 409, no crea cuotas, y al repetirla toma lo vigente
