## ADDED Requirements

### Requirement: Los módulos emiten eventos y el servicio los entrega
El sistema SHALL ofrecer un servicio único de notificaciones al que cada módulo (encomiendas, comunicados, PQRS, reservas, vehículos, visitas, cuotas) le entregue el evento, y el servicio MUST decidir destinatarios, texto y canales según las preferencias.

#### Scenario: Llega una encomienda
- **WHEN** portería registra una encomienda para la unidad A-103
- **THEN** quienes reciben por esa unidad tienen una notificación «Llegó una encomienda» en la app

#### Scenario: Sin destinatarios
- **WHEN** el evento no tiene a quién avisar (unidad sin residente)
- **THEN** el servicio no crea notificaciones y lo registra en el log

### Requirement: Canales y reintentos
El sistema SHALL entregar por cada canal elegido (app, correo, push), y MUST reintentar con espera creciente los envíos fallidos sin duplicar la notificación en la app.

#### Scenario: Falla el correo
- **WHEN** el proveedor de correo falla temporalmente
- **THEN** el servicio reintenta y la notificación en la app sigue una sola vez

#### Scenario: Proveedor sin configurar
- **WHEN** no hay proveedor de correo configurado
- **THEN** el servicio entrega por la app y deja el envío por correo en el log

### Requirement: Alerta en tiempo real a portería
El sistema SHALL avisar en tiempo real a portería los eventos que requieren acción inmediata (visita por llegar, urgencia), y MUST seguir funcionando sin tiempo real al refrescar la lista.

#### Scenario: Urgencia registrada
- **WHEN** se registra una urgencia
- **THEN** la pantalla de portería la muestra sin recargar

#### Scenario: Sin conexión en tiempo real
- **WHEN** se pierde la conexión
- **THEN** portería ve los eventos al recargar o con el botón «Actualizar»
