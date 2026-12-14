# Guion · Prueba con lector de pantalla real

Punto 15 del sistema de diseño. Las revisiones automáticas (`npm run check`) miden lo que se puede medir: nombres, roles, contraste, foco, texto al 200 % y alto contraste. Esta prueba mira lo que no se puede medir: si una persona que no ve la pantalla entiende qué pasó y qué sigue.

- **Quién:** el CEO o una persona del equipo. No hace falta saber de accesibilidad: el guion dice qué hacer y qué se debe oír.
- **Dónde:** la vista previa privada del prototipo, con el modo presentación encendido.
- **Con qué:**
  - **VoiceOver** en un iPhone con Safari. Se activa en Ajustes › Accesibilidad › VoiceOver. Deslizar a la derecha pasa al siguiente elemento y el doble toque activa.
  - **NVDA** en Windows con Chrome o Firefox. Es gratis, en nvaccess.org. Tab pasa entre controles; las flechas leen línea por línea.
- **Tiempo:** unos 20 minutos por lector.
- **Cómo se anota:** en la tabla de resultados, al final. Un paso falla si el lector dice algo distinto de lo esperado, se queda callado o lleva a un lugar que no se esperaba.

Antes de empezar, cierra los ojos o tapa la pantalla después de abrir la primera ruta. El objetivo es llegar al final solo con el oído.

## F2 · Cuotas y pagos

### Residente reporta un pago (iPhone y VoiceOver)
Empieza en `/residente/inicio`.

| # | Haz | Se debe oír |
|---|---|---|
| 1 | Desliza hasta «Reportar pago» y toca dos veces | «Reportar pago, enlace». Se abre Mi cuenta |
| 2 | Desliza por la tarjeta de saldo | «Saldo pendiente», el monto en pesos y el estado (por ejemplo «Vencida») |
| 3 | Toca dos veces «Subir comprobante» | «Subir comprobante», el título del diálogo, y después el primer campo, sin pasar antes por «Cerrar» |
| 4 | Envía el formulario vacío | El error del archivo, con su regla: «Elige la foto o el PDF del comprobante» |
| 5 | Elige un archivo y envía | El diálogo se cierra, el foco vuelve y la tarjeta dice que el pago está en validación |

### Administradora registra un pago (Windows y NVDA)
Empieza en `/administradora/cuotas/estado-de-cuenta`.

| # | Haz | Se debe oír |
|---|---|---|
| 1 | Tab hasta la tabla y recórrela con las flechas | El título de la tabla y, en cada celda, su columna («Pendiente, $ 320.000») |
| 2 | Abre «Registrar pago» | «Registrar pago, diálogo» y el primer campo |
| 3 | Pulsa Esc | El diálogo se cierra y el foco vuelve a «Registrar pago» |

## F4 · Visitante con QR (iPhone y VoiceOver)
Empieza en `/residente/visitantes/nuevo`.

| # | Haz | Se debe oír |
|---|---|---|
| 1 | Recorre el formulario | Cada campo con su etiqueta y si es obligatorio |
| 2 | Abre `/residente/visitantes/nuevo?estado=sin-cupos` y marca que llega en vehículo | El aviso «Ahora no hay cupos de visitantes. Si llega en vehículo, tu visita entra a pie.» se lee al recorrer el formulario |
| 3 | Envía | El código de la visita y la acción para compartirlo |
| 4 | Vuelve a la lista de visitantes | Cada visita con su nombre, fecha y estado en palabras, no solo en color |

## F5 · Búsqueda en portería (Windows y NVDA)
Empieza en `/porteria`. El vigilante usa el celular, pero NVDA permite revisar en menos tiempo el orden y los anuncios.

| # | Haz | Se debe oír |
|---|---|---|
| 1 | La página abre con el foco en el buscador | «Buscar», campo de búsqueda, y la ayuda «Placa, código bajo el QR, documento completo o unidad» |
| 2 | Escribe `DRM556` (placa de una visita de ejemplo) y pulsa Enter | El resultado y su acción principal, que recibe el foco: se sabe si puede entrar sin mirar |
| 3 | Activa la acción principal | «Entrada de … registrada» y la opción «Deshacer» |
| 4 | Busca una placa que no existe, por ejemplo `ZZZ999` | «No se encontró ZZZ999» y las salidas posibles, entre ellas «Elegir la unidad que visita» |
| 5 | Busca una unidad con un vehículo por aprobar | Entra como residente; nunca se oye «No autorizado» para un residente |

## Resultados

| Flujo | Lector | Paso | ¿Pasa? | Qué se oyó o qué pasó |
|---|---|---|---|---|
| F2 residente | VoiceOver | | | |
| F2 administradora | NVDA | | | |
| F4 | VoiceOver | | | |
| F5 | NVDA | | | |

Cada falla se convierte en un hallazgo de `findings.md`, con severidad (`04-test-launch/test-plan.md` › 9) y la ruta exacta.
