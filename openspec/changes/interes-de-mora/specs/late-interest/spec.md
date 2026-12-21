## ADDED Requirements

### Requirement: La administración configura el interés de mora
El sistema SHALL permitir configurar por conjunto el interés de mora como un porcentaje mensual simple o como un valor fijo por día de mora. El sistema MUST rechazar un porcentaje mayor a la tasa máxima legal configurada y valores menores o iguales a cero.

#### Scenario: Porcentaje mensual simple
- **WHEN** la administradora configura 1,5 % mensual simple
- **THEN** el sistema guarda la configuración y la muestra en la pantalla de reglas con su historial

#### Scenario: Valor fijo por día
- **WHEN** la administradora configura $2.000 por día de mora
- **THEN** el sistema guarda la configuración con ese valor

#### Scenario: Tasa por encima del máximo
- **WHEN** la administradora ingresa un porcentaje mayor a la tasa máxima legal
- **THEN** el sistema rechaza el valor con un error en el campo

### Requirement: El interés se calcula sobre la cuota vencida
El sistema SHALL calcular el interés de una cuota vencida con la fecha de vencimiento, la fecha de corte y el saldo vencido, sin capitalizar interés sobre interés. El sistema MUST dejar el interés en 0 si el conjunto no lo configuró o si la cuota no está vencida.

#### Scenario: Cuota vencida con porcentaje mensual
- **WHEN** una cuota de $400.000 lleva 15 días vencida con 1,5 % mensual simple
- **THEN** el interés es el 1,5 % mensual proporcional a esos días y no se capitaliza

#### Scenario: Cuota al día
- **WHEN** la cuota aún no vence
- **THEN** el interés es 0

#### Scenario: Sin configuración
- **WHEN** el conjunto no configuró interés
- **THEN** el interés es 0 en todas las cuotas

### Requirement: El interés se suma a la cuota siguiente y se explica
El sistema SHALL sumar el interés pendiente en la columna de mora de la cuota siguiente, y Mi cuenta y Estado de cuenta MUST mostrar cómo se calculó (base, días y tasa).

#### Scenario: Cuota siguiente
- **WHEN** se genera la cuota del periodo siguiente de una unidad en mora
- **THEN** la cuota incluye el interés calculado en su línea de mora y el total lo suma

#### Scenario: Explicación
- **WHEN** el residente abre Mi cuenta con interés pendiente
- **THEN** ve el saldo, los días de mora y la tasa aplicada
