## ADDED Requirements

### Requirement: La IA propone categoría y prioridad
El sistema SHALL enviar el texto de la novedad (sin nombres ni documentos) al servicio de triage y guardar la categoría, la prioridad sugerida y una explicación corta, y MUST NOT cerrar ni descartar una novedad por su cuenta.

#### Scenario: Novedad con riesgo
- **WHEN** el reporte dice «huele a gas en el pasillo del piso 4»
- **THEN** la sugerencia es prioridad «Urgente», categoría «Seguridad» y una explicación breve

#### Scenario: Novedad menor
- **WHEN** el reporte dice «el bombillo del pasillo está dañado»
- **THEN** la sugerencia es prioridad «Baja» y categoría «Mantenimiento»

### Requirement: Respaldo sin IA
El sistema SHALL clasificar con reglas de palabras clave o dejar «Sin clasificar» si el servicio de IA falla o no está configurado, y MUST NOT bloquear la creación del reporte.

#### Scenario: Falla el servicio
- **WHEN** el servicio de IA no responde en 10 segundos
- **THEN** la novedad se crea con la clasificación de respaldo y se reintenta en segundo plano

#### Scenario: IA sin configurar
- **WHEN** no hay servicio de IA configurado
- **THEN** la novedad queda «Sin clasificar» y la administración la clasifica

### Requirement: Aviso inmediato de lo urgente
El sistema SHALL avisar de inmediato a la administración cuando una novedad queda en prioridad «Urgente», y MUST dejar claro al residente que una emergencia se reporta llamando a la línea de emergencias.

#### Scenario: Urgente
- **WHEN** una novedad queda «Urgente»
- **THEN** la administración recibe un aviso inmediato

#### Scenario: Mensaje al residente
- **WHEN** el residente abre el formulario
- **THEN** ve el aviso «Si hay peligro, llama al 123»
