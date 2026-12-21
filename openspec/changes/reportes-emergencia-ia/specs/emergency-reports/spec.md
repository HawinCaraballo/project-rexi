## ADDED Requirements

### Requirement: Aviso de emergencia siempre visible
El sistema SHALL mostrar en toda pantalla del chat de emergencia el aviso «Si hay peligro, llama al 123» y el teléfono de la entidad sugerida, y MUST NOT presentarse como sustituto de la llamada.

#### Scenario: Abrir el chat
- **WHEN** el residente abre el chat de emergencia
- **THEN** ve el aviso «Si hay peligro, llama al 123» antes de escribir

#### Scenario: Entidad sugerida
- **WHEN** la IA sugiere bomberos
- **THEN** el chat muestra el teléfono de bomberos junto al reporte

### Requirement: Chat guiado
El sistema SHALL guiar al residente con preguntas mínimas (qué ocurre, dónde, si hay personas afectadas, si hay riesgo ahora) y MUST permitir terminar con lo que tenga sin obligarlo a responder todo.

#### Scenario: Relato completo
- **WHEN** el residente responde las preguntas
- **THEN** el sistema genera el borrador del reporte

#### Scenario: Relato incompleto
- **WHEN** el residente tiene solo una parte de los datos y toca «Generar con lo que tengo»
- **THEN** el sistema genera el borrador y marca lo que falta

### Requirement: Reporte estructurado por entidad
El sistema SHALL redactar un reporte con entidad sugerida, resumen, ubicación (conjunto, torre y unidad), personas afectadas, riesgo y hora, y MUST dejar al residente editarlo y elegir otra entidad antes de usarlo.

#### Scenario: Reporte para ambulancia
- **WHEN** el residente cuenta que su vecino se desmayó
- **THEN** el borrador sugiere «Ambulancia» con ubicación, descripción y la hora

#### Scenario: Cambiar la entidad
- **WHEN** el residente cambia la entidad sugerida a «Policía»
- **THEN** el borrador se reformula para esa entidad

### Requirement: Revisión y entrega
El sistema SHALL requerir que el residente confirme el borrador antes de entregarlo, ofrecer copiarlo o compartirlo, registrar el reporte y avisar a la administración, y MUST NOT enviar nada a una entidad externa sin integración aprobada.

#### Scenario: Confirmar y copiar
- **WHEN** el residente confirma el borrador
- **THEN** puede copiarlo o compartirlo y queda registrado, y la administración recibe un aviso

#### Scenario: Sin confirmación
- **WHEN** el residente sale sin confirmar
- **THEN** el borrador no se registra como reporte

### Requirement: Respaldo sin IA
El sistema SHALL ofrecer un formulario con plantilla si el servicio de IA no responde, y MUST seguir mostrando el aviso y el teléfono.

#### Scenario: IA no disponible
- **WHEN** el servicio de IA falla
- **THEN** el residente completa una plantilla con los mismos campos y el aviso del 123
