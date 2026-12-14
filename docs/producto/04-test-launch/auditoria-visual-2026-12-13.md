# Auditoría visual · 13 de diciembre de 2026

Fuente: revisión del CEO en `rexi-prototipo.vercel.app` (web y celular). Capturas en `inputs/capturas-ceo-2026-12-13/`.

## Por qué se nos pasó

Las revisiones automáticas (`npm run check`) miden accesibilidad: contraste, foco, letra al 200 %, que nada se salga de la pantalla. No miden **consistencia visual**: si dos botones con el mismo papel se ven distinto, si una fila está desalineada o si un estado quedó en texto plano. Eso lo veía una revisión a ojo que no hicimos pantalla por pantalla antes de cada PR.

**Propuesta de proceso:** sumar a `npm run check` tres revisiones automáticas de consistencia (estados en texto plano, pie de modal con más de 2 botones, tooltips dentro de cajas con scroll) y, antes de cada PR, una pasada con capturas a 390 y 1280 px de cada pantalla tocada.

## Hallazgos y propuesta

La mayoría nace en un componente compartido: se arregla una vez y se corrige en todas las pantallas.

| # | Qué se ve | Causa | Propuesta | Dónde |
|---|---|---|---|---|
| 1 | Modal con 3 botones que se sale de la pantalla (Comprobante) | El pie del modal no baja de línea y la pantalla pone 3 acciones al mismo nivel | **Regla: máximo 2 botones en el pie** (principal + secundaria). La acción destructiva va sola a la izquierda como botón rojo sin borde. En Comprobante: «Validar pago» y «Dejar en espera» a la derecha, «Rechazar» rojo a la izquierda. El pie baja de línea antes de salirse. | `Dialog`, Comprobantes |
| 2 | Filas de distinto alto y contenido que no se ve centrado (estado con texto debajo, fecha suelta) | La celda de estado mete el motivo debajo del chip; las celdas con ícono no comparten la misma línea | **Una línea por celda.** El motivo pasa a su propia columna («Detalle»). Toda celda centrada en vertical y filas del mismo alto. En una columna de estado, todos los chips miden lo mismo. | `DataTable`, Estado de cuenta, Vehículos |
| 3 | Las alertas de la tabla no llaman la atención | Son texto con un ícono pequeño | Chip ámbar con ícono de alerta, igual que la franja de la tarjeta en celular. «Sin alertas» queda en gris. | Vehículos (`alertFor` también en la tabla) |
| 4 | Filtros desalineados bajo el título («Filtrar» y la fecha a distinta altura) | La fecha tiene etiqueta arriba y el botón no | **La fecha entra a «Filtrar» como un grupo más.** Un solo control, a la derecha, al ras del borde de la tabla y de 44 px. Los filtros activos se ven como chips. | `Filtrar`, Vehículos y demás listas con fecha |
| 5 | Estados en texto plano fuera de las tablas («WXY904 \| Por aprobar») | El barrido del punto 3 cubrió tablas, no paneles ni fichas | Chip de estado en todas partes. Barrido de: Ficha (vehículos), Detalle de vehículo, Detalle de comunicado, Detalle de PQRS, Bandeja PQRS, Portería, Inicio del residente. | `Datum`, listas en paneles |
| 6 | El tooltip del pin sale cortado en la tabla de comunicados | El tooltip se dibuja dentro de la caja con scroll de la tabla | El tooltip se dibuja por encima de todo (portal) y se acomoda solo si no cabe. Aplica a todos los tooltips. | `Tooltip` |
| 7 | «Rechazar» del mismo color que «Aprobar» (Reservas) | En la lista de acciones, «Rechazar» no estaba marcada como destructiva | «Rechazar» rojo sin borde en todas las tablas, como «Cancelar» y «Quitar». «Aprobar» igual en todas: botón con borde e ícono. | `iconos.ts › porAccion` |
| 8 | Estado vacío con 2 botones de distinto ancho | Cada botón toma su propio ancho | Los dos con el mismo ancho: uno sobre otro en celular, lado a lado desde tablet. El principal primero. | `EmptyState` |
| 9 | Textos grises pequeños poco legibles y avisos importantes que no resaltan (Reglas: «Con riesgo legal. Viene apagada.») | Ayudas en `type-caption` (12 px) gris; el aviso es texto ámbar suelto | **Ayudas en 14 px como mínimo**; 12 px solo para metadatos (fechas, «Editado»). Los avisos importantes como chip ámbar con ícono. Datos clave («Hoy afecta a 3 unidades») en color de texto y semibold. | Reglas y barrido de 50 usos de `type-caption` gris |
| 10 | El informe (Cartera y mora, PQRS) se ve como datos sueltos, como un wireframe | Los números van en una grilla sin cajas ni jerarquía | **Tarjetas de indicador:** cada cifra principal en su caja, con la etiqueta arriba y el número grande. Los desgloses (por tipo de PQRS, por cuotas vencidas) en una lista con barra proporcional. | Informe de asamblea |
| 11 | Botón «Quitar» con borde y fondo, y doble separador en las tarjetas | La tarjeta toma la variante con borde del botón; la tarjeta dibuja una línea sobre las acciones y otra entre tarjetas | **Acciones de tarjeta siempre sin borde**, con fondo tenue (como «Cancelar»). Se quita la línea sobre las acciones: queda solo la de entre tarjetas. | `DataTable` (tarjetas) |
| 12 | Fecha y hora torcidas en iPhone | Safari dibuja el valor arriba de la caja | Ya está en el PR #41 (relleno vertical). Falta verlo en iPhone. | `Field` |

## Estado

El CEO pidió hacer los 12 puntos con las propuestas por defecto, sin OK por punto (13 de diciembre). Hechos en la rama `fix/conjunto-360-inputs-alertas` (PR #41). Las reglas nuevas quedaron en `handoff/specs.md` › Reglas globales y la revisión automática en `npm run check:consistencia`.

Detalles de cómo quedó:
- #1 `Dialog` tiene `destructive`; en Comprobante el pie dice «Validar pago» y «Dejar en espera», y «Rechazar» va rojo sin borde a la derecha.
- #4 En Vehículos, «Registrado desde» pasó a «Filtrar › Registrado» con «Últimos 7 días» y «Últimos 30 días».
- #6 El tooltip se dibuja encima de todo; se cierra al desplazar.
- #10 El informe usa tarjetas de indicador y barras de desglose en PQRS y zonas comunes.

## Lo que necesitaba decisión del CEO (se tomó la propuesta)

- **#2 chips del mismo ancho:** dentro de una columna, todos al ancho del más largo (propuesta), o cada uno a su medida con la columna fija.
- **#4 fecha dentro de «Filtrar»** (propuesta), o fecha y «Filtrar» lado a lado, alineados abajo y del mismo alto.
- **#1 tercera acción del Comprobante:** «Dejar en espera» como secundaria (propuesta), o dentro de un menú «Más acciones».

## Cómo se entrega

En lotes, cada uno con capturas antes y después a 390 y 1280 px, y `npm run check` completo:

1. Componentes compartidos: #1, #2, #3, #6, #7, #8, #11.
2. Pantallas: #4, #5, #9, #10.
3. Revisiones automáticas de consistencia (sección de proceso).
