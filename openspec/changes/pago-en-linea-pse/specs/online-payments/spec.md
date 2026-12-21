## ADDED Requirements

### Requirement: El residente inicia un pago en línea
El sistema SHALL permitir a quien paga la cuota de una unidad iniciar un pago en línea por el saldo completo de sus cuotas enviadas, crear una intención de pago con una referencia única y llevarlo a la página del proveedor. El sistema MUST rechazar el pago si la unidad no tiene saldo.

#### Scenario: Iniciar pago
- **WHEN** el propietario toca «Pagar en línea» con $400.000 de saldo
- **THEN** el sistema crea la intención con una referencia única y lo lleva al proveedor

#### Scenario: Sin saldo
- **WHEN** la unidad no tiene saldo
- **THEN** el sistema no crea la intención y muestra «Estás al día»

### Requirement: La confirmación del proveedor aplica el pago
El sistema SHALL recibir la notificación del proveedor, verificar su firma y, si el pago fue aprobado, aplicar un `Payment` con origen «pasarela» por el valor confirmado y generar el recibo. El sistema MUST ignorar notificaciones con firma inválida y MUST NOT aplicar dos veces la misma referencia.

#### Scenario: Pago aprobado
- **WHEN** llega una notificación firmada de pago aprobado
- **THEN** el pago queda aplicado, el saldo baja y se genera el recibo

#### Scenario: Firma inválida
- **WHEN** la notificación llega con una firma que no coincide
- **THEN** el sistema la rechaza y no cambia ningún saldo

#### Scenario: Notificación repetida
- **WHEN** el proveedor envía dos veces la misma confirmación
- **THEN** el pago se aplica una sola vez

### Requirement: Pagos rechazados o sin respuesta
El sistema SHALL marcar la intención como fallida si el proveedor la rechaza y MUST permitir reintentar. El sistema SHALL consultar al proveedor las intenciones sin respuesta después de un tiempo y conciliarlas.

#### Scenario: Pago rechazado
- **WHEN** el proveedor informa que el pago fue rechazado
- **THEN** la intención queda fallida, el saldo no cambia y el residente puede reintentar

#### Scenario: Sin respuesta
- **WHEN** una intención lleva más de 30 minutos sin confirmación
- **THEN** el sistema consulta su estado al proveedor y la concilia
