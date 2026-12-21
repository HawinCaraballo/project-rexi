## ADDED Requirements

### Requirement: Registrar un gasto
El sistema SHALL permitir a la administradora registrar un gasto con categoría, descripción, proveedor, fecha, valor mayor que cero y un soporte opcional (PDF, JPG o PNG hasta 10 MB), y MUST rechazar gastos con fecha futura.

#### Scenario: Gasto con soporte
- **WHEN** la administradora registra «Aseo» por $2.500.000 con la factura adjunta
- **THEN** el gasto queda guardado en el mes de su fecha con el soporte descargable

#### Scenario: Valor inválido
- **WHEN** la administradora ingresa un valor de 0 o una fecha futura
- **THEN** el sistema rechaza con errores en los campos y no guarda

#### Scenario: Corregir un gasto
- **WHEN** la administradora edita un gasto del mes
- **THEN** el cambio queda en el historial con quién y cuándo

### Requirement: Presupuesto anual por categoría
El sistema SHALL permitir definir el presupuesto del año por categoría y MUST mostrar, por categoría, lo presupuestado, lo ejecutado y la diferencia.

#### Scenario: Ejecución por categoría
- **WHEN** hay presupuesto de $30.000.000 en «Aseo» y gastos por $12.000.000
- **THEN** la pantalla muestra el 40 % ejecutado y $18.000.000 disponibles

#### Scenario: Gasto sin presupuesto
- **WHEN** se registra un gasto en una categoría sin presupuesto
- **THEN** el sistema lo guarda y lo marca «Sin presupuesto»

### Requirement: Anular un gasto
El sistema SHALL permitir anular un gasto con motivo, dejándolo en el historial sin contarlo en los totales.

#### Scenario: Anular
- **WHEN** la administradora anula un gasto con motivo
- **THEN** deja de sumar en los totales y sigue visible en el historial
