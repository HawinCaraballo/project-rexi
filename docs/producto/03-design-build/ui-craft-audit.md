# Auditoría de oficio (aspecto de IA) · Dirección B

> 2026-12-11. Se hace sobre las 4 pantallas de la dirección B (panel de la administradora, comprobantes, inicio del residente y portería), **antes** de llevar la dirección a todas las pantallas. Así lo que se corrige queda en el sistema y no hay que repetirlo pantalla por pantalla.
> Reglas: `ux-principles/references/ui-craft.md` y la lista de señales de `source-audit.md` §4. Paso 3 de la secuencia de UI final (`03-design-build.md`). 🔒 Einer Rolón.

## 1. Sistema

| # | Elemento | Regla | Hallazgo | Corrección | Estado |
|---|---|---|---|---|---|
| S1 | Ítem activo de la barra lateral | §9 y source-audit §4 («raya gruesa de color a la izquierda»), §8b | Indicador esmeralda de 4 px a la izquierda y relleno blanco al 10 % (**1,35:1**, no llega al 3:1) | Solo relleno `primary-tint` (**13,32:1** contra el azul noche), texto `primary` en semibold e ícono lleno. Sin raya | ✅ |
| S2 | Destino activo en la barra de portería | §8b | Blanco al 10 % sobre `primary-strong` (**1,27:1**) | `primary-tint` (**16,5:1**) | ✅ |
| S3 | Indicadores del panel | source-audit §4 («tarjetas iguales en fila»), §7 | Cuatro tarjetas iguales en fila | El recaudo manda (tarjeta azul noche, cifra grande); los otros tres comparten una sola superficie con divisores | ✅ |
| S4 | Lectura del turno en portería | §7 | Tres tarjetas iguales en fila | Una sola franja con divisores | ✅ |
| S5 | Gráfica de recaudo | §8b (objetos gráficos ≥ 3:1) | «Facturado» en `divider` sobre `surface-subtle` (**1,14:1**): casi no se veía | «Facturado» en `border-control` (3,7:1 contra el blanco) y «Recaudado» en azul noche (**4,06:1** contra «Facturado»); sin pista de fondo | ✅ |
| S6 | Etiquetas de color | source-audit §4 («píldoras en exceso») | «2 vencidas» como píldora en el indicador y otra vez en «Por atender» | Texto rojo en peso medio; las etiquetas quedan solo para estados de fila («Por aprobar») | ✅ |
| S7 | Frases con `|` | §8e | «6 unidades \| 3 con dos cuotas o más» | «6 unidades, 3 con dos cuotas o más.» El `|` queda solo entre datos (zona, hora y unidad) | ✅ |

## 2. Lo que se revisó y pasa

- **Superficies:** cada caja lleva un solo tratamiento; en B es relleno blanco sobre el lienzo gris, sin borde ni sombra. La sombra queda solo para lo que flota.
- **Íconos:** Phosphor en un solo grosor, relleno solo en el estado activo, nunca dentro de cuadros de color. Los accesos del residente llevan el ícono suelto en esmeralda (6,48:1).
- **Números pares:** tamaños, espacios, radios y trazos de las 4 pantallas.
- **Contraste medido:**
  - Texto de la barra lateral al 80 %: 10,32:1.
  - Grupos al 60 %: 6,43:1.
  - Texto secundario: 9,35:1.
  - Etiqueta de error: 7,82:1.
  - Etiqueta de aviso: 8,0:1.
  - Progreso del recaudo contra su pista: 7,2:1.
- **Textos:** lenguaje de PH en Colombia, sin «Bienvenido» genérico, sin degradados y sin mayúsculas espaciadas.

## 3. Pendiente

- **Marca:** la «R» en un cuadro esmeralda es un marcador de posición. *Dato pendiente:* logo de Rexi.
- **Lienzo de B:** el lienzo gris contra las tarjetas blancas mide 1,1:1. Es aceptable porque las tarjetas no son controles, pero si en los mockups se ve plano, se sube un paso el gris del lienzo.
- La auditoría se repite al final de los mockups sobre todas las pantallas.

---

## Auditoría de las 65 pantallas en B (2026-12-11)

Tres agentes revisaron el código y las capturas (1440, 1280 y 390): administradora de finanzas y conjunto, administradora de comunidad y acceso, y residente con portería. Se usaron `ui-craft.md`, `source-audit.md` §4 y las reglas de la líder de diseño. Los hallazgos repetidos entre agentes van una sola vez. **Nada se corrige hasta que se apruebe** 🔒.

**Lo que pasa bien:**
- No hay rayas laterales, cuadros pastel detrás de íconos, degradados, desenfoque, mayúsculas espaciadas ni tres tarjetas iguales en fila.
- Hay un primario por estado, y el vacío va dentro de su caja.
- Los valores son pares.
- Contrastes medidos: texto terciario 5,8:1, borde de control 3,71:1, rojo 6,46:1.

### Sistema (se corrige una vez y llega a todas)

| # | Sev. | Hallazgo | Corrección propuesta |
|---|---|---|---|
| C1 | 4 | En el residente, el menú inferior tapa «Cancelar» de la barra de acciones en 5 formularios (`ActionBar.tsx:12`, `Shell.tsx:232`) | Las pantallas de tarea (con «← Volver») ocultan el menú inferior |
| C2 | 4 | Portería a 720 px corta las tablas: «Entregar» y «Registrar salida» no se ven, y en Bitácora falta «Nota» (`Shell.tsx:289`) | Las listas de portería usan `max-w-content`; 720 queda para Buscar y los formularios |
| C3 | 3 | El encabezado de `DataTable` es del color del lienzo (1,0:1) y la tabla parece empezar en la primera fila (`DataTable.tsx:41`) | Encabezado blanco con divisor de 2 px debajo |
| C4 | 3 | Columnas de botones con borde idénticos («Ver» ×20, «Responder», «Leer») y distinto estilo según la pantalla | Fila entera clicable (`rowHref`) o acción `ghost` alineada a la derecha. El borde queda para acciones que cambian algo |
| C5 | 3 | En celular, el estado de la tarjeta sale en 16 px, más grande que el título de 14, y se muestran etiquetas vacías («Qué sigue» sin valor) (`DataTable.tsx:102-111`) | Estado en `type-body-sm text-text-secondary`. Ocultar el dato vacío |
| C6 | 3 | El hover de ghost, secondary y Segmented es del color del lienzo, así que no se ve (`Button.tsx:11`, `Segmented.tsx:60`) | Token `surface-hover` un paso más oscuro |
| C7 | 3 | El buscador global se ve como un relleno de 1,1:1 sin límite de campo (`Shell.tsx:191`) | Borde de 2 px `border-control` (3,71:1) |
| C8 | 3 | La opción elegida del segmentado lleva el mismo relleno azul noche que el botón principal de encima (`Segmented.tsx:57`) | Elegida en `primary-tint` con borde `primary` y semibold |
| C9 | 3 | `Banner` con acción en celular: el texto queda en 140 px y ocupa 11 renglones (`Banner.tsx:17`) | Acción debajo en celular, al lado desde tablet |
| C10 | 3 | En pantallas cortas el lienzo tiene dos tonos y se ve el corte (`layout.tsx:25`) | `min-h-dvh` en el marco, o el html con fondo `surface-subtle` |
| C11 | 3 | Formularios con campos de 1.070 px y tres anchos en un mismo formulario | Regla de anchos: campos en `max-w-reading` y los cortos (fecha, número, hora) en `max-w-filter` |
| C12 | 2 | Pasos pendientes de `Steps` con contraste de 1,14:1 | `border-control` (3,37:1) |
| C13 | 2 | `Combobox` con borde y sombra a la vez | Solo sombra |
| C14 | 2 | `Datum` aplica cifras tabulares a los códigos («B - 302») | Prop `numeric` solo para montos, horas y conteos |
| C15 | 2 | Barras fijas del residente con tres tratamientos distintos (borde, nada, sombra) | Todas con `shadow-floating` |
| C16 | 2 | Rojo repetido en cada fila: «Anular» pago, «Dar de baja» vigilante, «Anular borrador» y «Cancelar visita» | `ghost` en la fila. El rojo queda en el diálogo, que ya es `danger` |
| C17 | 2 | Montos sin puntos de miles, con la ayuda «En pesos, sin puntos» | `MoneyField` con «$» y puntos al escribir |
| C18 | 2 | Los filtros cambian de patrón según la lista | Hasta 4 opciones, segmentado; más de 4, selector. Una sola fila a la izquierda |
| C19 | 2 | Franjas de resumen y detalles a veces sueltos sobre el lienzo y a veces en `Panel` | Siempre en `Panel` blanco |
| C20 | 2 | El nombre de la regla va en 16 regular en los interruptores y en 14 medio en los selectores | Un solo estilo (`type-label`) |
| C21 | 1 | Destino activo de portería sin semibold. Íconos de 28 y 48, fuera de la escala | Semibold. Íconos de 24, 32 o 40 |
| C22 | 1 | La barra lateral dice «Cartera» y la pantalla «Estado de cuenta» | Un solo nombre |
| C23 | 1 | Ayudas y avisos unas veces con punto y otras sin él | Fragmento sin punto, oración con punto |

### Pantalla (locales)

| Superficie | Sev. | Hallazgos |
|---|---|---|
| Administradora | 3 | **Panel:** conteos repetidos en la franja, en «Por atender» y en el botón. **Informe de asamblea:** 5 cuadros de nota vacíos; mejor «Agregar nota» por sección. **Vehículos:** las placas no alinean porque van en la casilla. |
| Administradora | 2 | **Reglas:** el selector de 240 parte la etiqueta. **Datos del conjunto:** título repetido. **Asamblea:** cifras de dos tamaños en la misma fila. **Estructura:** «Editar» desalinea la cifra. **Unidad:** grilla de parqueadero y depósito en diagonal. **Panel:** tarjetas estiradas en 1440; en 390 la unidad se corta en «B-». **Toasts:** minúscula después de «:». **Comprobantes:** tres líneas antes de la tabla. **Importar:** dos enlaces a `/`. **Portería:** vigilantes sin alerta en «Bloqueado» y «Falta PIN». **PQRS y reservas:** «\|» con frases. **Comunicados:** chincheta ámbar sin tooltip; «Lo leyeron» suelto. **Ficha:** dos títulos seguidos. **PQRS detalle:** datos sueltos, «Radicada» dos veces y «Enviar» a la izquierda. **Zonas/editar:** 14 etiquetas repetidas. |
| Residente | 3 | **Mi cuenta en mora:** caja ámbar para un estado rojo. Mejor `Banner` de error, y la cifra en la tarjeta azul noche como en Inicio. |
| Residente | 2 | **Comunicados:** el sin leer solo se nota por el peso. **Volver:** sobra en Reservas; Comunicados, PQRS, Mi hogar y Vehículos vuelven a Más. **Reserva nueva:** «\|» con frase y nota «se confirma al instante» antes de elegir zona. **PQRS detalle:** el texto original va dentro del historial. **Mi hogar:** títulos en otro tamaño. |
| Residente | 1 | **Detalles** sueltos sobre el lienzo. **«Ver mi cuenta»:** usar `ButtonLink inverse`. **Visitante:** «Máximo 24 horas» repetido. **Copys:** «Nada por aquí». **Vehículos:** clase `tracking-wide` muerta. |
| Portería | 2 | **Volver:** sobra en Adentro, Bitácora y Encomiendas, que son destinos de la barra. **Visita vencida:** avisada tres veces y con una píldora hecha a mano. **Encomiendas:** «\|» con frase. |
| Administradora | 1 | **Estructura:** «Volver» siendo destino de la barra lateral. **Comprobante:** marcador con borde punteado y relleno. |

### Decisión pendiente de la líder de diseño

- **«Rechazar» en cada fila** (comprobantes y reservas). Ya se aprobó que sea siempre rojo (`danger-outline`). Los agentes señalan que el rojo repetido en cada fila deja de ser excepción.
  - **A:** se mantiene rojo en la fila.
  - **B:** `ghost` en la fila y rojo solo en el diálogo, igual que en C16.

### Resultado (2026-12-11)

Aprobada completa por la líder de diseño, con «Rechazar» en `ghost` en la fila (opción B). Corregido:

- **Sistema:** de C1 a C23. Además, el segmentado se desliza en horizontal en celular cuando las opciones no caben (pasaba en la bandeja de PQRS a 390).
- **Componentes nuevos:**
  - `MoneyField` (en `Field.tsx`).
  - Prop `controlClassName` en `Select`.
  - Prop `numeric` en `Datum`.
  - Token `surface-hover`.
- **Pantallas:** todos los hallazgos locales, aplicados por tres agentes, uno por zona.
- **Verificación:**
  - 195 vistas sin scroll horizontal ni errores.
  - `tsc`, lint y build sin errores.
  - Capturas en `direccion-visual/mockups-b/`.
- **Quedó igual, a propósito:**
  - En Estado de cuenta, el saldo se queda grande y el estado y el propietario en tamaño normal, porque no son cifras.
  - En Zonas/editar, la fila de días se alinea arriba para que los errores no la desalineen.
