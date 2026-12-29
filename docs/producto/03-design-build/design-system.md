# Rexi · Sistema de diseño

Referencia de las reglas **vigentes**. Para saber por qué o cuándo se decidió algo, ver `design-system-cambios.md`.

- **Valores:** `tokens/tokens.json` (W3C DTCG) y su espejo en `prototype/src/app/globals.css`. `npm run tokens:check` falla si se separan.
- **Catálogo vivo:** `/componentes` y `/componentes/vista` en el prototipo. El código está en `prototype/src/components/ui`.
- **Textos:** `contenido.md` (glosario, tono, patrones y formatos).
- **Lo aprobado que falta aplicar:** `ajustes-sistema-pendientes.md`. Aquí se marca con *Por aplicar*.
- **Cómo se mantiene:** cuando cambia una regla, se reescribe aquí y se anota en el registro de cambios. Ninguna regla de este documento debe contradecir a otra.

## 1. Fundamentos

| Fundamento | Regla |
|---|---|
| Color de marca | Principal azul noche, secundario esmeralda, terciario ámbar y rojo para errores. Neutros teñidos |
| Color de estados | Cuatro tonos fijos: verde, ámbar, rojo y neutro (§3 › Estados). Nunca se usan como series de una gráfica |
| Color de gráficas | `--color-chart-1…5` (categórica en orden fijo), `--color-chart-seq-1…5` (secuencial) y grilla, eje y etiqueta (§3 › Gráficas) |
| Superficies | Lienzo `surface-subtle`. Paneles, tablas y tarjetas en blanco, rellenos y sin borde. Fondos azul noche (barra lateral, barra de portería, tarjetas de cuota y saldo) con `data-surface="dark"` |
| Tipografía | Manrope en títulos e Inter en texto. Roles: `display`, `title-1` a `title-3`, `body`, `body-sm`, `body-lg`, `label`, `caption`, `status` y `button-lg`. Pesos 400, 500 y 600; el 700 solo en la marca provisional. Los títulos bajan un paso en celular. Tamaños en `rem` (16 px = 1 rem) para que crezcan con la letra del navegador |
| Alturas de línea | En cuadrícula de 4: 12/16, 14/20, 16/24, 18/28, 20/28, 24/32, 32/40 y 40/48 |
| Números | Tabulares en montos, horas y conteos. Formatos en `contenido.md` §4 |
| Espaciado | Base de 4 px, solo números pares. Etiqueta → control 8, ayuda 8, entre campos 24, entre secciones 24. Márgenes de página 16, 24 y 32 |
| Grilla | Celular de 4 columnas (margen 16, medianil 16), tablet de 8 (24 y 24) y escritorio de 12 (32 y 24). Ancho máximo 1280 |
| Puntos de quiebre | Celular < 768, tablet de 768 a 1279, escritorio ≥ 1280. Se revisa en 390, 768, 1024, 1280 y 1920 |
| Anchos máximos | `max-w-content` 1280, `max-w-index` 960, `max-w-porteria` 720, `max-w-residente` y `max-w-reading` 640, `max-w-sheet` 560, `max-w-dialog` 480, `max-w-filter` 240 |
| Radios | 4, 8, 12 y redondo completo. Radio interno = radio externo − padding |
| Bordes | 2 px |
| Elevación | Una sombra de 2 capas, teñida, solo para lo que flota: hoja, diálogo, aviso flotante y barra fija |
| Capas | Base, barra fija, superposición, diálogo y aviso flotante |
| Opacidad | Deshabilitado al 50 % (`--opacity-disabled`) |
| Movimiento | Rápido 120 ms (controles), medio 200 ms (menús y avisos), lento 300 ms (hojas y diálogos) y énfasis 400 ms solo en momentos clave. Curvas estándar, de entrada y de salida, sin rebotes. Con «reducir movimiento» solo hay cambios de opacidad de 120 ms. Detalle en `motion/motion-spec.md` |
| Iconografía | Phosphor en peso *regular*; *fill* solo en el estado activo y en el resultado de portería. Tamaños 16, 20, 24, 32 y 40. Siempre con texto o nombre accesible. Un ícono por dato (`iconos.ts`) |
| Áreas táctiles | Mínimo 44 × 44 aunque el control se vea más pequeño, y 8 px entre objetivos |
| Foco | Anillo de 2 px en color principal, separado 2 px, solo con teclado (`:focus-visible`). Sobre `data-surface="dark"` el anillo es blanco (`--color-focus-inverse`) |
| Hover | Solo con puntero. Color `surface-hover`, un paso más oscuro que el lienzo |
| Alto contraste | Con `forced-colors`, los enlaces y botones con fondo propio y la página actual del menú llevan un contorno del sistema. Los botones rellenos llevan borde transparente. Todo campo tiene borde, propio o en su caja |
| Modo oscuro | Fuera del MVP 1. Los tokens semánticos ya separan rol y valor, así que se agrega como un segundo modo |

## 2. Componentes

Cada control tiene normal, hover (solo con puntero), presionado, foco y deshabilitado. En las fichas solo se anotan los estados de más.

### Átomos

| Pieza | Para qué | Variantes | Estados de más | Reglas |
|---|---|---|---|---|
| `Button` | Ejecutar una acción | `primary`, `secondary`, `ghost`, `danger`, `danger-outline`, `danger-ghost`, `inverse` e `inverse-quiet`. Tamaños sm 36 (área de 44), md 44 y lg 56 (portería). Con ícono o solo ícono, con nombre accesible | Cargando: el giro aparece a los 300 ms, usa `aria-disabled` y anuncia «Cargando» | Un primario por pantalla o estado. Presionado: tinte y se hunde un 2 %. `block`: a todo el ancho en celular; `full`: siempre. En tamaño sm, el ícono sale de la acción (`accionDe`) y las que borran o cancelan pasan de `ghost` a `danger-ghost` |
| `ButtonLink` | Navegar con aspecto de botón | Las de `Button` | — | Es un enlace real: no ejecuta acciones. En sm toma el ícono de la acción, como `Button` |
| `Checkbox`, `Radio` | Elegir varias o una | Con ayuda o sin ella | Error | Etiqueta a la derecha; toda la fila de 44 es el área táctil |
| `Switch` | Reglas que se aplican al instante | — | — | Tocar el texto también lo cambia. Si la regla tiene riesgo o efecto legal, se confirma y lleva aviso |
| `Estado` | Mostrar un estado | Tonos `bien`, `espera`, `problema` y `cerrado` | — | Ícono, palabra y color siempre juntos (§3 › Estados). El tono sale del texto con `tonoDeEstado` o se fuerza con `tono` |
| `Status`, `Tag` | Estado de pago y de otros módulos | `Tag` con `error` o `aviso` | — | Son envoltorios de `Estado` |
| `Tooltip` | Explicación corta | Alineado al inicio o al final | Abierto | Se abre con hover, foco o toque; lo cierran Esc o tocar fuera. Ancho 256 |
| `Chulo` | Confirmar que algo quedó hecho | 24 y 40 | — | Se dibuja en 300 ms; con «reducir movimiento» aparece completo |
| `Skeleton` | Carga | Con la forma del contenido | — | Color del divisor, dentro de la misma caja |

### Moléculas

| Pieza | Para qué | Variantes | Estados de más | Reglas |
|---|---|---|---|---|
| `Field`, `Select`, `TextArea`, `MoneyField` | Capturar datos | md 44 y lg 56 con texto de 18 (portería) | Error, solo lectura | Etiqueta arriba, `*` si es obligatorio, ayuda o error debajo (el error con ícono). Borde de 2 px. Montos en `MoneyField`. `TextArea` con contador opcional, que cuenta también el texto que ya venía. El solo lectura nunca se aplica por `:read-only`. `onClear` borra lo escrito |
| `FieldNote` | Ayuda o error de un campo o grupo | — | Error | La usan los campos y los grupos de opciones |
| `ChoiceGroup` | Grupo de casillas u opciones | — | Error | `fieldset` y `legend` con `*`, ayuda y error del grupo |
| `FileField` | Subir foto o PDF | `cta` dice qué archivo se espera | Con archivo, subiendo, error | Zona punteada; en celular abre cámara o galería. Muestra el nombre y se puede quitar; al quitarlo, el foco vuelve a la zona |
| `Combobox` | Listas de más de 10 opciones | Con pista por opción | Sin resultados, error | Se busca escribiendo; flechas, Enter y Esc. Al salir elige si lo escrito coincide con una sola opción |
| `ChoiceTile` | Elegir un día, un bloque o un tipo | Con `icon` de 24 y `help` (elección de tipo) | Elegida | Radio nativo. Elegida con borde y fondo tenue, sin relleno; el estilo sale del radio (`has-checked`), así sirve sin estado |
| `Tabs` | Cambiar entre 2 o 3 vistas | — | Activa | `tablist` con flechas e Inicio/Fin. Subrayado de 2 px en la activa, sin bordes ni contadores. La vista va dentro de su `tabpanel`. Con letra grande, bajan de línea |
| `Filtrar` | Filtrar con 4 o más opciones | Uno o varios grupos | Filtro activo | Botón con `FunnelSimple` que abre un menú (Radix DropdownMenu). Al lado, cada filtro activo con «×» para volver a la opción por defecto |
| `RowMenu` | Acciones secundarias de una fila | — | Abierto | Botón «⋯» (`DotsThree`) con nombre «Más acciones de…». Cada opción con su ícono; las que borran o cancelan, en rojo |
| `Segmented` | Cambios de modo cortos | — | Elegido | Una parada de tab y flechas. Elegido con tinte y borde azul noche. Sin contadores. Si no caben, bajan de línea. Para filtros y vistas, ver §3 › Filtros |
| `Banner` | Aviso en línea | `info`, `warning`, `error` | Con acción | Ícono y texto. `live` para lo que aparece por algo que pasó; los avisos fijos no se anuncian al cargar |
| `StatusTip` | Estado con explicación | Administradora o residente | Abierto | Textos de `statusHelp` |
| `EmptyState` | Lista vacía | Con acción o sin ella | — | Dentro de su tabla o caja. Textos en `contenido.md` §3 |
| `Steps` | Tareas de varios pasos | — | Paso actual, hecho | En celular solo se lee el nombre del paso actual |
| `Progreso` | Trabajos largos | — | — | «n de total» y barra que avanza en 200 ms |
| `CifraQueCambia` | Saldo que cambia | — | — | La cifra nueva entra en 200 ms |
| `Datum` | Etiqueta y valor | `strong`, `numeric` | — | Etiqueta `caption` en gris terciario. En grillas de resumen, columnas `auto-fit` con mínimo de 9 rem para que la letra grande no desborde |
| `Pagination` | Tablas que crecen | — | Primera o última página | Fuera de la tabla. «1 a 20 de 40» y dos botones con borde. Si todo cabe, no se muestra |
| `ButtonGroup` | Acciones hermanas | `align` inicio o fin, `stretch` | — | Apiladas en celular, en fila desde tablet. La principal va primera en el código |

### Organismos

| Pieza | Para qué | Variantes | Estados de más | Reglas |
|---|---|---|---|---|
| `DataTable` | Listas | Con acciones por fila, `rowHref`, orden por encabezado, `layout="cards"`, `pageSize` | Cargando (anunciado), vacía, fila saliendo | §3 › Tablas |
| `Dialog` | Confirmar o completar algo corto | Con pie de acciones | Error al ejecutar | Centrado a 480 en tablet y escritorio; hoja inferior en celular, sin agarradera. Foco atrapado, foco inicial en el primer campo (Cerrar va al final), Esc cierra y el foco vuelve. Pie fijo con la principal primero; el botón de enviar usa `type="submit"` y `form`. Sin descripción no repite el título |
| `Sheet` | Ver o editar el detalle de una fila sin salir de la tabla | Con pie de acciones | — | Entra por la derecha en tablet y escritorio (máximo 560); hoja inferior en celular. Mismo manejo de foco que `Dialog`. Para confirmar algo corto, `Dialog` |
| `Toast` | Aviso flotante | `exito`, `error`, `info`; acción opcional | Pausado | Éxito e información se van a los 8 s (10 s en portería) y se pausan con puntero, foco o dedo. El error se queda hasta cerrarlo y se anuncia como alerta. Celular: arriba; desde tablet: abajo a la derecha |
| `UndoToast` | Deshacer | — | Pausado | Variante de `Toast` con «Deshacer» |
| `ActionBar` | Acciones de un formulario | Con nota y `pendientes` | — | En celular fija abajo, sobre el menú inferior y con su espacio reservado; desde tablet al final, a la derecha. Principal primero. `pendientes` dice «N campos por corregir» y lleva al primero |
| `Calendario` | Reservas | — | Día elegido, sin cupo | Cada día es un radio con el número de registros en el nombre accesible |
| `GuardResult` | Resultado de portería | Autorizado (verde), a pie (ámbar, sin cupo) y no autorizado (rojo) | Pantalla completa | Color, ícono y palabra; nota de qué hacer; acción `inverse` de 56. Se anuncia con `role="alert"` y vibra en celular |
| `SinConexion`, `TiempoAgotado`, `ResultadoIncierto`, `ErrorAccion`, `NoExiste` | Estados del sistema | — | — | Un solo texto y aspecto por caso (`edge-cases.md` E1–E9) |

### Plantillas

| Pieza | Para qué | Reglas |
|---|---|---|
| `Shell` | Marco de cada superficie | Administradora: barra lateral azul noche con grupos que se pliegan: Finanzas, Solicitudes y multas, Comunidad, Acceso y reservas y Conjunto, y barra superior con conjunto, búsqueda, notificaciones y cuenta. Residente: barra superior y menú inferior (Inicio, Mi cuenta, Visitantes, Reservas y Más). Portería: barra oscura con los destinos y el vigilante de turno; en celular, los destinos van en un menú inferior (Buscar, En el conjunto, Encomiendas y Más). El ítem activo es el destino más largo que coincide con la ruta |
| `PageTitle`, `Panel` | Título de pantalla y caja de sección | Toda pantalla interna lleva «Volver». `Panel` va blanco, relleno y sin borde. El título del panel lleva el ícono de su sección (`iconoDeSeccion`), o el de `icon`; `icon={false}` lo quita. Los mensajes y la portería van sin ícono |
| `MenuMovil` | Menú lateral en celular | Radix Dialog: atrapa el foco, Esc o tocar afuera lo cierran, se cierra al elegir un enlace |

**Solo del prototipo:** `StateBar` y todo lo que lleva `data-wireframe` (se esconde en modo presentación), el selector de rol del residente y el almacén de la demo (`lib/demo/store.ts`).

## 3. Patrones

### Estados
- Todo estado lleva **ícono, palabra y color**, con el componente `Estado`:
  - **verde (`bien`), `CheckCircle`:** lo resuelto. Pagada, aprobado, vigente, adentro;
  - **ámbar (`espera`), `Clock`:** lo que espera algo. Por pagar, en validación, por aprobar;
  - **rojo (`problema`), `WarningCircle`:** lo vencido o rechazado. Vencida, en mora, rechazado;
  - **neutro (`cerrado`), `MinusCircle`:** lo terminado sin problema. Cancelada, dado de baja, retirado.
- La palabra va en el género del objeto (`contenido.md` §3).
- Llevan chip la columna de estado de las tablas (la de `mobile: "status"` o con clave `estado`), el dato «Estado» de las fichas (`Datum`) y `Tag`, aunque el texto llegue en partes. Un texto que no tiene tono se ve plano y lleva `data-estado-sin-tono`, para encontrarlo.
- En la columna de estado solo van estados: fechas y cambios van en su propia columna.

### Tablas
- Encabezado suave, cifras a la derecha, nada cortado. En tablet y escritorio, primera columna fija con desplazamiento lateral y borde al desplazar.
- **En celular pasan a tarjetas de fila:** título con ícono en recuadro de 40 px, estado arriba y máximo 4 datos con ícono de 16 px.
- La tabla nunca va dentro de otra caja. Vacío y cargando van dentro de la misma caja, con el encabezado a la vista.
- Si la fila tiene detalle, toda la fila lleva a él (`rowHref`) y conserva «Ver» para el teclado.
- La columna `emphasis` resalta el valor en semibold, sin agrandarlo.
- Orden por encabezado (`sortValue`, `ordenar()` antes de paginar). Paginación debajo de las listas que crecen.
- **Residente:** sus pantallas son angostas, así que usan tarjetas en todos los tamaños (`layout="cards"`).
- **Administradora:** los textos largos («Qué sigue», «Motivo», `wide`) bajan de línea con un mínimo de 192 px. Si la tabla no cabe, la columna de acciones queda fija a la derecha con una línea que marca el corte; las acciones de la fila van en una sola línea.
- **Paginación:** `pageSize={20}` en las listas que crecen; la tabla pagina sola y pone `Pagination` debajo. No hace falta en las listas cortas por naturaleza (Zonas, Mis vehículos, Mi hogar). El estado «Muchos» de Comprobantes y el historial de visitas de noviembre sirven para verla en la demo.

### Acciones de fila
- Ícono y palabra, nunca solo el ícono. Un ícono fijo por acción en todo el sistema.
- La principal de la fila va con borde (`secondary`) y las demás discretas (`ghost`).
- Las que quitan o cancelan van en rojo sin relleno (`danger-outline` o `ghost` en rojo).
- El rojo relleno solo va en el diálogo que confirma.
- Con tres o más acciones, las secundarias van en un menú «⋯».
- **Íconos por acción** (`iconos.ts` › `accionDe`): Editar `PencilSimple`, Ver o Revisar `Eye`, Aprobar `Check`, Rechazar `X`, Cancelar y Anular `XCircle`, Dar de baja `Prohibit`, Bloquear fechas `CalendarX`, Quitar y Retirar `Trash`, Ver QR `QrCode`, Entregar `HandArrowUp`, Marcar salida `SignOut`. Los botones pequeños los toman solos de su primera palabra.
- Hoy ninguna fila tiene tres acciones o más; `RowMenu` está listo y se ve en `/componentes`.

### Filtros y vistas
- **Dos o tres vistas:** pestañas (`Tabs`), con subrayado de 2 px en la activa.
- **Cuatro o más opciones:** botón «Filtrar» que abre un menú. Al lado se ve el filtro activo, con la opción de quitarlo.
- Los filtros van en una sola fila, a la izquierda. `Segmented` queda para cambios de modo cortos.
- **Dónde va cada uno:** pestañas en Mis reservas, Reservas, Portería, Comunicados y Encomiendas; «Filtrar» en Mis visitantes, PQRS, Residentes y Vehículos; `Segmented` en Estructura (torres) e Importar.

### Formularios
- Una columna en celular. Campos en `max-w-reading`; los cortos (fecha, número, hora y dinero) en `max-w-filter`.
- Los formularios usan `noValidate`: el error es el del sistema, bajo el campo, y el foco va al primero con error. Con error, la ayuda sigue debajo.
- Las acciones van en `ActionBar`, o en el pie del diálogo o de la hoja.

### Acciones destructivas
- El botón que abre la confirmación va con borde rojo (`danger-outline`). El que confirma va con relleno rojo (`danger`) y repite el verbo.
- Nada se borra sin rastro: se anula, se retira o se da de baja (`contenido.md` §1). Lo que se puede deshacer ofrece «Deshacer» en un aviso flotante.

### Superficies oscuras
- Todo contenedor con fondo `bg-primary` o `bg-primary-strong` lleva `data-surface="dark"`: el anillo de foco pasa a blanco y las acciones usan `inverse` o `inverse-quiet`.

### Gráficas
- Categórica en orden fijo, nunca rotada; el color sigue a la entidad, no a su posición. Con dispersión o mapas, máximo 3 series.
- Secuencial de un solo tono para magnitudes.
- Un solo eje. Leyenda con 2 series o más, nombre junto a la serie cuando caben, y una tabla con los mismos datos.
- Texto en los colores de texto, nunca en el de la serie. Grilla y ejes recesivos (`chart-grid`, `chart-axis`, `chart-label`).
- En código, clases completas (`bg-chart-1`): Tailwind solo publica las variables que alguna clase usa.

## 4. Contenido
Las reglas de textos viven en `contenido.md`:
- glosario y verbos de acción;
- tono por perfil;
- patrones de errores, confirmaciones, éxito, vacíos, estados y avisos legales;
- formatos de Colombia.

Dos reglas de forma que se aplican en los componentes:
- la ayuda que es un fragmento va sin punto, y la que es una oración, con punto;
- los avisos flotantes siempre llevan punto.

## 5. Accesibilidad y revisiones
- WCAG 2.2 AA:
  - texto ≥ 4,5:1 y controles y foco ≥ 3:1;
  - áreas táctiles de 44;
  - nombre accesible que empieza por el texto visible.
- `npm run check` (después de `npx next build`) corre en las 73 rutas:
  - `tokens:check`;
  - `check:layout` (sin desplazamiento horizontal ni controles fuera de su caja o escondidos, a 390, 768 y 1280);
  - `check:focus` (anillo ≥ 3:1);
  - `check:a11y` (axe sin infracciones serias);
  - `check:texto` (letra al 200 %);
  - `check:contraste` (alto contraste de Windows).
- *Estado al 2026-12-12:* `check:layout` y `check:texto` aún fallan por los puntos 6 y 7; los demás dan 0.
- Prueba con lector de pantalla real: `04-test-launch/guion-lector-pantalla.md`.

## 6. Pendiente de validar
- Navegación de portería en tablet fija de pared o en el celular del vigilante (*Dato pendiente*, F9).
- Logo de Rexi (*Dato pendiente*).
- Variables en Figma: no por ahora. Si se arma la librería, se importa `tokens.json`.
