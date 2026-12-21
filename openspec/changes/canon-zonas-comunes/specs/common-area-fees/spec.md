## ADDED Requirements

### Requirement: Una zona puede tener canon
El sistema SHALL permitir a la administradora definir un canon (valor por reserva, mayor que cero) en cada zona común o dejarla sin canon. El sistema MUST mostrar el canon al residente antes de confirmar la reserva.

#### Scenario: Zona con canon
- **WHEN** la administradora define un canon de $80.000 en el salón social
- **THEN** Reservar muestra «$80.000» para esa zona antes de confirmar

#### Scenario: Zona sin canon
- **WHEN** la zona no tiene canon
- **THEN** Reservar no muestra valor y la reserva no genera cobro

#### Scenario: Canon inválido
- **WHEN** la administradora ingresa un canon negativo o con letras
- **THEN** el sistema muestra un error en el campo y no guarda

### Requirement: La reserva congela el canon
El sistema SHALL guardar en la reserva el canon vigente al momento de reservar, y MUST NOT cambiarlo si la zona cambia de canon después.

#### Scenario: Cambia el canon de la zona
- **WHEN** el canon del salón pasa de $80.000 a $100.000 después de una reserva
- **THEN** la reserva anterior conserva $80.000 y las nuevas usan $100.000

### Requirement: El canon se cobra en la cuota
El sistema SHALL incluir, al generar la cuota de una unidad, el canon de sus reservas con canon que ya ocurrieron y no se cobraron, como una línea aparte llamada «Zonas comunes», y MUST NOT cobrar reservas canceladas, rechazadas ni futuras.

#### Scenario: Reserva realizada
- **WHEN** una reserva aprobada con canon ya ocurrió y se genera la cuota del periodo siguiente
- **THEN** la cuota incluye la línea «Zonas comunes» con el canon y el total la suma

#### Scenario: Reserva cancelada a tiempo
- **WHEN** el residente cancela dentro del plazo
- **THEN** la reserva no genera cobro

#### Scenario: Reserva futura
- **WHEN** la reserva aún no ha ocurrido
- **THEN** la cuota del periodo no la incluye

### Requirement: El canon se cobra una sola vez
El sistema SHALL marcar el canon como cobrado cuando la cuota que lo incluye se envía, y MUST NOT incluirlo en otra cuota.

#### Scenario: Cuota enviada
- **WHEN** la administración envía los recibos del periodo
- **THEN** los canones incluidos quedan como cobrados
