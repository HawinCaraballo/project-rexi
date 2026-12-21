## ADDED Requirements

### Requirement: La administración crea una encuesta
El sistema SHALL permitir a la administradora crear una encuesta con pregunta, entre 2 y 10 opciones, audiencia (todo el conjunto o una torre) y fecha de cierre futura, y MUST rechazar encuestas sin opciones suficientes o con cierre pasado.

#### Scenario: Encuesta válida
- **WHEN** la administradora crea «¿Pintamos la fachada de azul o gris?» con dos opciones y cierre en 7 días
- **THEN** la encuesta se publica a su audiencia y queda abierta

#### Scenario: Opciones insuficientes
- **WHEN** la administradora intenta publicar con una sola opción
- **THEN** el sistema rechaza con un error en el campo

#### Scenario: Cierre pasado
- **WHEN** la fecha de cierre es anterior a hoy
- **THEN** el sistema rechaza con un error en el campo

### Requirement: Cada unidad vota una sola vez
El sistema SHALL registrar un voto por unidad mientras la encuesta esté abierta, permitir cambiarlo hasta el cierre y MUST NOT permitir votar a residentes fuera de la audiencia ni a quienes no viven en la unidad.

#### Scenario: Votar
- **WHEN** el propietario que vive en A-103 elige una opción
- **THEN** el voto queda registrado para la unidad A-103

#### Scenario: Segundo voto de la misma unidad
- **WHEN** el arrendatario de A-103 vota después de que lo hizo el propietario
- **THEN** el sistema reemplaza el voto de la unidad y no lo cuenta dos veces

#### Scenario: Fuera de audiencia
- **WHEN** un residente de otra torre intenta votar una encuesta de la torre A
- **THEN** el sistema responde 403

### Requirement: Resultados agregados y voto secreto
El sistema SHALL mostrar resultados agregados (conteo y porcentaje por opción, y participación) al cerrar la encuesta, y MUST NOT mostrar a nadie qué votó cada unidad.

#### Scenario: Encuesta cerrada
- **WHEN** la encuesta cierra con 40 de 100 unidades votando
- **THEN** todos ven el conteo por opción y «Participación 40 %»

#### Scenario: Privacidad
- **WHEN** la administradora abre los resultados
- **THEN** ve cuántas unidades votaron cada opción pero no cuál unidad votó cuál

### Requirement: Cerrar o cancelar
El sistema SHALL cerrar la encuesta automáticamente al llegar la fecha de cierre y permitir a la administradora cerrarla antes o cancelarla con motivo, y MUST NOT aceptar votos después.

#### Scenario: Cierre automático
- **WHEN** llega la fecha de cierre
- **THEN** la encuesta pasa a cerrada y deja de aceptar votos

#### Scenario: Cancelar
- **WHEN** la administradora cancela con motivo
- **THEN** la encuesta queda cancelada sin resultados y los residentes ven el motivo
