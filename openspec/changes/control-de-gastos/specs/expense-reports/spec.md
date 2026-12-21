## ADDED Requirements

### Requirement: Reporte mensual de gastos
El sistema SHALL ofrecer un reporte por rango de meses con los gastos por categoría, el total, y el recaudo del mismo periodo para compararlos.

#### Scenario: Reporte del año
- **WHEN** la administradora pide enero a diciembre
- **THEN** ve por mes el total de gastos por categoría y el recaudo, con el total del rango

#### Scenario: Mes sin gastos
- **WHEN** un mes no tiene gastos
- **THEN** el reporte muestra el mes con $0 y no lo omite

### Requirement: Fondo de reserva
El sistema SHALL calcular el fondo de reserva con el porcentaje o valor configurado sobre lo recaudado y MUST mostrar su saldo acumulado.

#### Scenario: Fondo con porcentaje
- **WHEN** el fondo es 1 % y se recaudan $50.000.000 en el mes
- **THEN** el fondo suma $500.000 ese mes

#### Scenario: Fondo sin configurar
- **WHEN** el conjunto no configuró el fondo
- **THEN** el reporte no muestra la sección de fondo

### Requirement: Sección de gastos en el informe de asamblea
El sistema SHALL incluir en el informe de asamblea y en su PDF la sección de gastos y ejecución del presupuesto, con solo cifras agregadas y la nota por sección, y MUST mostrar «Sin datos» si no hay gastos.

#### Scenario: Informe con gastos
- **WHEN** la administradora genera el informe de un rango con gastos
- **THEN** el informe y el PDF traen la sección de gastos junto a recaudo y cartera

#### Scenario: Informe sin gastos
- **WHEN** el rango no tiene gastos
- **THEN** la sección sale «Sin datos» y el resto del informe no cambia
