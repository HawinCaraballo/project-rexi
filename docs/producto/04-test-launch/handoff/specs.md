# Rexi, especificación de componentes (handoff)

Para el ingeniero que construye el producto real. La fuente de verdad es el prototipo: [`03-design-build/prototype/src`](../../03-design-build/prototype/src). Esta ficha se verificó contra el código el 2026-12-12. Donde `design-system.md` decía otra cosa, manda el código y la diferencia queda en «Diferencias con design-system.md» al final.

- Catálogo vivo: `/componentes` y `/componentes/vista` (`npm run dev` en `prototype`).
- Estados y textos por pantalla: [`states-edge-cases.md`](states-edge-cases.md).
- Todos los datos que aparecen aquí son inventados (los del prototipo).

## 1. Tokens

### Dónde viven

| Pieza | Archivo | Qué es |
|---|---|---|
| Fuente única | [`03-design-build/tokens/tokens.json`](../../03-design-build/tokens/tokens.json) | Formato W3C DTCG (`$value`, `$type`, `$description`). Cada token trae `$extensions.codeSyntax.web`: la variable CSS, clase o utilidad que lo usa en código |
| Paso a CSS | [`prototype/src/app/globals.css`](../../03-design-build/prototype/src/app/globals.css) | Tailwind v4 como motor. `@theme` apaga la paleta, fuentes, radios, sombras, curvas y puntos de quiebre de Tailwind (`initial`) y los reemplaza por los de Rexi |
| Revisión | [`prototype/scripts/check-tokens.mjs`](../../03-design-build/prototype/scripts/check-tokens.mjs) | `npm run tokens:check` falla si una variable de `globals.css` no está en `tokens.json`, si un token apunta a una variable que no existe o si el valor no coincide. Hoy: «Tokens sincronizados: 86 variables» |
| Vista | [`03-design-build/tokens/preview.html`](../../03-design-build/tokens/preview.html) | Muestra visual de los tokens |

### Grupos de `tokens.json`

| Grupo | Contenido | En CSS |
|---|---|---|
| `primitive.color` | Valores crudos: `navy`, `ink`, `emerald`, `amber`, `red` | Solo los referencian los semánticos |
| `color` | Semánticos: `primary` (azul noche `#0a2540`), `secondary` (esmeralda), `tertiary` (ámbar, solo advertencias), `danger` (rojo, solo errores), `neutral` (canvas, surface, surface-subtle, surface-hover, divider, border-control, text, text-secondary, text-tertiary, white), `overlay.scrim`, `focus.default` y `focus.inverse` | `--color-*` en `@theme` (clases `bg-primary`, `text-text-secondary`…) |
| `font` | Familias (Manrope títulos, Inter texto), tamaños 12 a 40, pesos 400/500/600/700, alturas de línea pares, `letter-spacing.code` 4 px | `--font-*`, `--text-*`, `--font-weight-*`, `--tracking-code` |
| `typeRole` | Roles de texto | Utilidades `type-*` (`@utility` en `globals.css`) |
| `space` | Base de 4 px y nombres por relación: etiqueta → control 8, ayuda 8, entre opciones 8, entre campos 24, entre secciones 24, título → descripción 4, relleno de tarjeta y margen de página 16 / 24 / 32 | `--spacing: 4px` (escala de Tailwind), `--page-margin`, `--card-inset`, `--grid-gutter` (clases `px-page`, `p-card`) |
| `size` | Controles 36 / 44 / 56, área táctil mínima 44, separación entre objetivos 8, íconos 16 / 20 / 24 / 32 / 40 | `--spacing-control-sm/md/lg`, `--spacing-target`, `--target-gap`, `--size-icon-*` |
| `radius` | 4 / 8 / 12 / redondo | `--radius-sm/md/lg/full` |
| `border` | 2 px (regla de pares) | Clases `border-2` |
| `shadow` | Una sola sombra de 2 capas, solo para lo que flota | `--shadow-floating` |
| `layout` | Puntos de quiebre (tablet 768, escritorio 1280), columnas 4 / 8 / 12, márgenes y medianiles, 8 anchos máximos | `--breakpoint-*`, `--container-*` (clases `max-w-content`, `max-w-porteria`, `max-w-residente`, `max-w-reading`, `max-w-filter`, `max-w-dialog`, `max-w-empty`, `max-w-index`), utilidad `page-grid` |
| `motion` | Duraciones 120 / 200 / 300 / 400 ms, curvas `standard`, `enter`, `exit`, animaciones `spin` y `skeleton` | `--duration-*`, `--ease-*`, `--animate-*`, keyframes en `globals.css` |
| `zIndex` | base 0, sticky 10, overlay 40, dialog 50, toast 60 | `--z-*` |
| `opacity` | Deshabilitado 0,5 | `--opacity-disabled` |
| `usage` | Reglas de uso escritas (estados, etiquetas, íconos, Tailwind) | Sin variable |

### Roles tipográficos (`type-*`)

Los títulos bajan un paso en celular (< 768).

| Utilidad | Celular | Tablet y escritorio | Uso |
|---|---|---|---|
| `type-display` | Manrope 600 32/40 | 40/48 | Palabra del resultado de portería |
| `type-title-1` | Manrope 600 24/32 | 32/40 | Título de pantalla (`PageTitle`) |
| `type-title-2` | Manrope 600 20/28 | 24/32 | Cifra destacada (`Datum strong`) |
| `type-title-3` | Manrope 600 18/28 | 20/28 | Título de `Panel`, diálogo y vacío |
| `type-body` | Inter 400 16/24 | igual | Texto y controles |
| `type-body-lg` | Inter 400 18/28 | igual | Campo grande de portería |
| `type-body-sm` | Inter 400 14/20 | igual | Tablas, avisos, ayudas largas |
| `type-label` | Inter 500 14/20 | igual | Etiquetas y botones sm/md |
| `type-button-lg` | Inter 600 16/24 | igual | Botón de 56 |
| `type-status` | Inter 500 12/16 | igual | Etiqueta de estado con color |
| `type-caption` | Inter 400 12/16 | igual | Ayuda de campo, etiqueta de `Datum` |

### Pregunta abierta para ingeniería

- **Formato de exportación de tokens:** *Dato pendiente*. Hoy salen como variables CSS de Tailwind v4. Si el stack pide otro formato (Style Dictionary, módulo TS, tema de otra librería), se genera desde `tokens.json`, que es la fuente única.
- **Modo oscuro:** fuera del MVP 1. Los semánticos ya separan rol y valor, así que entra como un segundo modo.

## 2. Reglas globales del sistema

| Regla | Qué significa en código |
|---|---|
| Solo números pares | Tamaños, alturas de línea, espacios, radios y bordes siempre pares. Borde de 2 px en todo |
| Un primario por estado | Nunca dos botones `primary` en un mismo grupo o pantalla. Si la acción principal no aplica, el primario es la salida |
| La acción principal primero en el DOM | En `ButtonGroup`, `ActionBar` y el pie de `Dialog`, la principal se pasa primero: queda arriba en celular, a la izquierda del grupo desde tablet, y primera en el orden de foco |
| Tarjetas con relleno y sin borde | `Panel`, `DataTable` y las cajas sueltas son blancas (`bg-surface`) sobre el lienzo `surface-subtle`. Una caja lleva un solo tratamiento. Una tabla nunca va dentro de otra caja |
| Vacío dentro de su caja | `EmptyState` va dentro de la tabla o caja vacía, con el encabezado a la vista. Listas que crecen = tabla paginada. Con dos acciones, ambas del mismo ancho: una sobre otra en celular, lado a lado desde tablet |
| Mayúscula después de «:» | También después de «\|» y del punto seguido, en interfaz y en código |
| Una tarjeta destacada por pantalla | Solo el indicador principal de la pantalla va en azul noche con `Brillo` (luz de un solo tono, anillos y grano): «Mi cuota», «Saldo pendiente», «Recaudo de Diciembre» y «Recaudo» del informe. Las demás tarjetas quedan en blanco o gris, con ícono si ayuda. El texto va a la izquierda, sobre el azul liso, y su contraste se mide en el peor píxel. `Brillo` desaparece en alto contraste, con «reducir transparencia» y al imprimir |
| Fechas con calendario propio | Ningún campo usa el selector nativo del navegador. `Field type="date"` abre un desplegable con el mes (`FechaField`): cabecera con mes anterior y siguiente, grilla Lun a Dom, «Hoy» y «Cerrar». Hoy lleva borde azul; el día elegido, fondo azul noche; los días fuera de rango van tachados y en gris. En un diálogo el desplegable va en el flujo para que no lo corte el scroll. Teclado de grilla de fechas: flechas, Inicio y Fin, RePág y AvPág, Enter; Escape cierra solo el desplegable y devuelve el foco al campo. El calendario fijo (`Calendario`, en reservas) usa la misma grilla en una tarjeta, con celdas altas, la cantidad del día en una pastilla y navegación del mes actual a 5 más |
| Acción principal arriba | La acción principal de la pantalla («Nuevo propietario», «Registrar pago», «Nuevo comunicado», «Nuevo vigilante») va en el encabezado, a la derecha y a la altura del título (`PageTitle aside`). En celular queda debajo de la descripción, a todo el ancho |
| Barra de lista en una línea | Sobre una lista, lo de la izquierda (buscador, aviso, «elegir todos», acción) y «Filtrar» a la derecha van en la misma línea desde tablet (`BarraLista`). En celular se apilan y «Filtrar» queda de último. En formularios cortos de una fila, el botón va como última columna |
| Listas que crecen, con buscador | Toda lista que sale de los datos y puede crecer (torres, zonas, unidades, residentes) usa `Combobox`: se escribe para filtrar. Las listas fijas y cortas (horas, duraciones, categorías) siguen en `Select` nativo |
| Lienzo con grano y cajas con sombra suave | El fondo gris (`fondo-lienzo`) lleva un grano muy tenue y una luz azul apenas visible arriba a la derecha. Las cajas blancas llevan `shadow-card` (dos capas muy suaves). Sin grano en alto contraste, con «reducir transparencia» ni al imprimir |
| Días y meses con mayúscula | Completos o abreviados: «Lunes», «Lun», «Diciembre», «Dic» («15 Dic», «Lun a Vie», «Cuota de Diciembre»). Es una regla de marca, distinta de la norma del español. Todo texto de fecha pasa por `lib/fechas.ts` (`conMayuscula`). `check:consistencia` lo revisa |
| Separadores en línea | «\|» o una raya vertical delgada entre datos, nunca «·» |
| Estados siempre en chip | Todo estado conocido va en `Estado` (color, ícono y texto), en tablas, tarjetas, fichas y paneles. Nunca «placa \| Por aprobar» en texto. En una columna de estado, todos los chips miden lo mismo (el más largo). `check:consistencia` lo revisa |
| Una línea por celda | Cada celda de tabla dice una sola cosa y va centrada en vertical; las filas quedan del mismo alto. Un motivo o nota va en su propia columna («Detalle»), no debajo del chip |
| Avisos de fila | Una alerta de la fila (`alertFor` en la columna de estado) va como chip ámbar en la tabla y como franja de color al pie de la tarjeta, antes de las acciones |
| Pie de modal | Máximo 2 botones (principal + secundaria). La destructiva va aparte en `destructive`: roja sin borde, lejos de la principal. `check:consistencia` lo revisa |
| Textos de ayuda | 14 px (`type-body-sm`) en `text-secondary` como mínimo. 12 px (`type-caption`) solo para etiquetas cortas sobre un dato y metadatos («Editado») |
| Nunca solo color | Avisos, errores y resultados llevan ícono y texto |
| Hover solo con puntero | Tailwind v4 envuelve `hover:` en `@media (hover: hover)`. En táctil la señal es el presionado (`active:`) |
| Foco | Anillo de 2 px en `--color-focus`, separado 2 px, solo con `:focus-visible`. Sobre superficies oscuras (`data-surface="dark"`) el anillo es blanco (`--color-focus-inverse`) |
| Área táctil | Mínimo 44 × 44 aunque el control se vea más pequeño (pseudo-elemento `before:`). 8 px entre objetivos |
| Reducir movimiento | Con `prefers-reduced-motion` no hay desplazamientos ni escalas: solo opacidad en 120 ms. El chulo aparece completo |
| Acción de fila | Ícono y palabra, con un ícono fijo por acción (`accionDe` en `iconos.ts`). «Rechazar», «Cancelar», «Anular» y «Quitar» son rojas en todas las tablas. En la tarjeta de celular las acciones van sin borde, con fondo tenue, y sin línea encima: la única línea es la que separa una tarjeta de otra. La principal de la fila va con borde (`secondary`); las demás `ghost`; las que borran o cancelan, `danger-ghost` (rojo sin relleno). El rojo relleno solo va en el diálogo de confirmación. Con tres o más, las secundarias van en `RowMenu` («⋯»). Si la fila tiene detalle, toda la fila lleva a él y «Ver» se queda para el teclado |
| Filtros y vistas | 2 o 3 vistas con `Tabs`; 4 o más opciones con `Filtrar` (menú, y el filtro activo al lado con «×»), al ras del borde derecho de la lista y de 44 px; las fechas entran como un grupo con rangos listos, no como un campo suelto; `Segmented` solo para cambios de modo cortos. Sin contadores |
| Formularios | Campos en `max-w-reading`; los cortos (fecha, número, hora, dinero) en `max-w-filter`. Montos en `MoneyField` |
| Toda pantalla interna lleva «← Volver» | Lo pone `Shell` con la prop `back` |

## 3. Plantillas: shells

Archivo: [`app/_wireframes/Shell.tsx`](../../03-design-build/prototype/src/app/_wireframes/Shell.tsx). Un solo componente `Shell` con la prop `surface`.

| `surface` | Para | Marco | Navegación | Ancho del contenido |
|---|---|---|---|---|
| `administradora` | Back office (A) | Barra lateral azul noche (`bg-primary`, 256 px) solo desde escritorio. Barra superior blanca fija (`z-sticky`) con: menú (celular y tablet), selector del conjunto, búsqueda «Buscar unidad, residente o placa» (desde tablet), notificaciones y avatar con iniciales | Lateral en grupos: Inicio \| Finanzas (Cuotas, Comprobantes, Estado de cuenta) \| Comunidad (Residentes, Comunicados, PQRS, Reservas) \| Acceso (Vehículos, Portería) \| Conjunto (Mis conjuntos, Estructura, Reglas, Informe de asamblea). En celular y tablet, la misma lista en `MenuMovil` | `max-w-content` (1280) |
| `residente` | Web app del residente (C) | Barra superior blanca fija con la marca, el conjunto y notificaciones | Menú inferior fijo de 5: Inicio, Mi cuenta, Visitantes, Reservas, Más. Más queda marcado en Mi hogar, Mis vehículos, Comunicados y PQRS. Define `--bottom-nav: 64px` en celular para que `ActionBar` se apoye encima | `max-w-residente` (640) |
| `porteria` | Portería (B) | Barra oscura (`bg-primary-strong`) con la marca, los destinos grandes y «nombre del vigilante \| conjunto» | Buscar, En el conjunto, Encomiendas, Bitácora (44 de alto, con ícono) | Listas (Adentro, Bitácora, Encomiendas) en `max-w-content`; Buscar y formularios en `max-w-porteria` (720) |
| `acceso` | Antes de iniciar sesión el residente | Solo la marca y el conjunto | Ninguna | `max-w-residente` |
| `porteria-acceso` | Ingreso del vigilante | Solo la marca y el conjunto | Ninguna | `max-w-porteria` |

- **Ítem activo:** el destino más largo que coincide con la ruta (las subpantallas marcan su sección). Lleva `aria-current="page"`, relleno, peso 600 e ícono `fill`.
- **Marca:** «R» + «Rexi», enlace con nombre accesible «Rexi: cambiar de perfil». En la demo lleva al selector de perfil; en el producto llevará al inicio de cada perfil (*Dato pendiente*, igual que el logo).
- **Selector del conjunto (CEO, 2026-12-29):** abre la lista de conjuntos de la administradora con buscador por nombre o ciudad, porque puede crecer. El activo va marcado; elegir otro mantiene la sección y sale de detalles y formularios. Al final, «Ver todos mis conjuntos».
- **En el prototipo no hacen nada:** la búsqueda global, las notificaciones y el avatar de la barra superior. Su comportamiento es *Dato pendiente*.
- **Prop `states`:** es la barra del prototipo (`StateBar`). No es producto.

### Piezas de la plantilla (mismo archivo)

| Pieza | Props | Anatomía y reglas |
|---|---|---|
| `PageTitle` | `title`, `description?`, `aside?` | `h1` en `type-title-1`, descripción en `type-body` `text-text-secondary` con `max-w-reading`. `aside` (acción de la pantalla) va debajo en celular y a la derecha desde tablet |
| `Panel` | `title?`, `children`, `className?` | `section` blanca, `rounded-lg`, `p-card`, separación 16. Título `h2` en `type-title-3`. Una tabla nunca va dentro |
| `Datum` | `label`, `children`, `strong?`, `numeric?` | `dt` en `type-caption` `text-text-tertiary` y `dd` en `type-body` (o `type-title-2` con `strong`). `numeric` = cifras tabulares, solo en montos, horas y conteos. Va dentro de un `dl` |
| `Volver` (interno) | `href` | Enlace «Volver» con flecha, `type-label` `text-primary`, alto 44 |

### `MenuMovil`

Archivo: [`app/_wireframes/MenuMovil.tsx`](../../03-design-build/prototype/src/app/_wireframes/MenuMovil.tsx). Props: `children`, `claseLateral`.

- Botón de 44 con «Abrir menú» (solo lector), `aria-expanded` y `aria-controls="menu-movil"`. Se oculta desde escritorio.
- Abre un panel a la izquierda (`role="dialog"`, `aria-modal`, `aria-label="Menú"`, 288 px, máximo 80 %) sobre el velo `bg-scrim` (`z-overlay`). Tocar el velo o «Cerrar menú» lo cierra.
- **Accesibilidad:** usa Radix Dialog como `Dialog`. Atrapa el foco, cierra con Esc o tocando afuera y devuelve el foco a «Abrir menú». Elegir un enlace también lo cierra.

## 4. Componentes de `components/ui`

Carpeta: [`prototype/src/components/ui`](../../03-design-build/prototype/src/components/ui). Orden: átomos, moléculas, organismos.

**Estados comunes:** todo control tiene normal, hover (solo con puntero), presionado, foco (anillo de 2 px) y deshabilitado (opacidad 0,5 o colores apagados). En cada ficha solo se anotan los de más y los que cambian.

---

### Átomos

#### Button

[`Button.tsx`](../../03-design-build/prototype/src/components/ui/Button.tsx). Ejecuta una acción en la misma pantalla.

- **Anatomía:** `button` con ícono opcional (Phosphor, el botón le da el tamaño) y texto. Al lado, siempre montado, un `span role="status"` solo para lector.
- **Props:** todas las de `button` más `variant`, `size`, `icon`, `iconOnly`, `label`, `loading`, `loadingLabel` (por defecto «Cargando»), `block`, `full`. `type` por defecto `button`.
- **Variantes:**

| `variant` | Aspecto | Uso |
|---|---|---|
| `primary` | Relleno `primary`, texto blanco | La acción principal. Una por estado |
| `secondary` | Borde 2 px `border-control`, fondo `surface`, texto `primary` | Acción secundaria o de fila que cambia algo |
| `ghost` | Sin fondo, texto `primary` | Navegar en filas, cancelar, destructiva en fila |
| `danger` | Relleno `danger`, texto blanco | Solo para confirmar una destructiva dentro del diálogo |
| `danger-outline` | Borde y texto `danger` | Abre la confirmación de una destructiva |
| `danger-ghost` | Texto `danger`, sin borde ni relleno; hover `danger-tint` | Acción de fila que borra o cancela. En tamaño sm se aplica sola a «Cancelar», «Anular», «Dar de baja», «Quitar» y «Retirar» |
| `inverse` | Fondo blanco, texto `text` | Sobre superficies de color (resultado de portería) |
| `inverse-quiet` | Texto blanco subrayado | Secundaria sobre superficies de color |

- **Tamaños:** `sm` 36 de alto (`px-3`, `type-label`, ícono 16, área táctil de 44 con pseudo-elemento) \| `md` 44 (`px-4`, `type-label`, ícono 20) \| `lg` 56 (`px-6`, `type-button-lg`, ícono 24). Con `iconOnly` es cuadrado.
- **Ancho:** `block` = todo el ancho en celular y natural desde tablet; `full` = todo el ancho siempre.
- **Estados:** hover `primary-strong` o `surface-hover` según variante \| presionado con tinte y `scale-98` (se hunde 2 %) \| deshabilitado con `disabled` y `--opacity-disabled` \| cargando: el giro (`CircleNotch`) aparece a los 300 ms para que una respuesta rápida no parpadee; usa `aria-disabled` (no `disabled`), así conserva el foco; ignora el clic y anuncia `loadingLabel`.
- **Tokens:** `--color-primary`, `--color-primary-strong`, `--color-primary-tint`, `--color-border-control`, `--color-surface-hover`, `--color-danger`, `--color-danger-tint`, `--color-on-danger-tint`, `--spacing-control-sm/md/lg`, `--radius-md`, `--duration-fast`, `--ease-standard`, `--opacity-disabled`.
- **Accesibilidad:** `iconOnly` exige `label`, que pasa a `aria-label`. Cargando se anuncia por la región de estado.
- **Reglas:** un primario por estado. El rojo relleno solo en el diálogo de confirmación. En `sm` sin ícono, el ícono sale de la acción (`accionDe`: Editar, Ver, Revisar, Aprobar, Rechazar, Cancelar, Anular, Dar de baja, Bloquear fechas, Quitar, Retirar, Ver QR, Entregar, Marcar salida). `ButtonLink` hace lo mismo.

#### ButtonLink

[`ButtonLink.tsx`](../../03-design-build/prototype/src/components/ui/ButtonLink.tsx). Navega a otra pantalla con aspecto de botón.

- **Props:** las de `next/link` más `variant`, `size`, `block`, `full`, `icon`. Reusa `buttonClasses()` de `Button`.
- **Estados:** los de `Button`, sin cargando ni deshabilitado.
- **Accesibilidad:** es un enlace real (`a`). No ejecuta acciones.

#### Checkbox y Radio

[`Choice.tsx`](../../03-design-build/prototype/src/components/ui/Choice.tsx). Elegir varias o una opción.

- **Anatomía:** `label` de 44 de alto que envuelve el `input` nativo (20 × 20, `accent-primary`) y el texto en `type-body`. Ayuda opcional debajo, alineada con el texto (`type-caption` `text-text-tertiary`). `*` rojo si es obligatorio.
- **Props:** las de `input` menos `type`, más `label` y `help?`.
- **Estados:** deshabilitado con texto `text-tertiary` y cursor bloqueado. No tienen error propio: el error va en el grupo (`ChoiceGroup`).
- **Accesibilidad:** toda la fila es área táctil. La ayuda se enlaza con `aria-describedby`. El `*` es `aria-hidden`; el obligatorio lo da `required`.

#### Switch

[`Choice.tsx`](../../03-design-build/prototype/src/components/ui/Choice.tsx). Reglas que se aplican al instante (A8 Reglas, modo presentación).

- **Anatomía:** fila de 44 con la etiqueta (`type-label`) a la izquierda y el interruptor (44 × 24, perilla de 20) a la derecha. Ayuda opcional debajo.
- **Props:** `label`, `help?`, `checked`, `onChange(v)`, `disabled?`.
- **Estados:** encendido `bg-primary`, apagado `bg-border-control` \| la perilla se desliza en 120 ms \| deshabilitado con etiqueta `text-tertiary` y opacidad 0,5.
- **Accesibilidad:** `button role="switch"` con `aria-checked`, nombre por `aria-labelledby` y ayuda por `aria-describedby`. Tocar el texto también lo cambia. Área táctil ampliada con pseudo-elemento.
- **Reglas:** si la regla tiene riesgo legal, se confirma en un diálogo antes de aplicarla (ver A8 en `states-edge-cases.md`).

#### Status y Tag

[`Status.tsx`](../../03-design-build/prototype/src/components/ui/Status.tsx). Envoltorios de [`Estado.tsx`](../../03-design-build/prototype/src/components/ui/Estado.tsx): estado de pago (`Status`) y de otros módulos (`Tag`).

- **Props:** `Status`: `value` = `pagado` \| `pendiente` \| `en-validacion` \| `en-mora`. `Tag`: `tone?` = `error` \| `aviso`, `children` (texto; si llega en partes, como «Vencida hace {duración}», se une).
- **Tonos de `Estado`:** chip con ícono, palabra y color, siempre juntos.

| Tono | Ícono | Color | Ejemplos |
|---|---|---|---|
| `bien` | `CheckCircle` | Verde | Pagada, aprobado, vigente, adentro, activo |
| `espera` | `Clock` | Ámbar | Por pagar, en validación, por aprobar, en trámite, invitado |
| `problema` | `WarningCircle` | Rojo | Vencida, en mora, rechazado, enlace vencido |
| `cerrado` | `MinusCircle` | Neutro | Cancelada, dado de baja, retirado, desactivada |

- **Cómo se elige el tono:** `tonoDeEstado` busca la raíz del texto (`raices` en `Estado.tsx`); `Tag tone="error"` fuerza `problema` y `tone="aviso"` fuerza `espera`. Un texto sin tono se ve plano y lleva `data-estado-sin-tono`.
- **Dónde se aplica solo:** la columna de estado de `DataTable` (`mobile: "status"` o clave `estado`) y el dato «Estado» de `Datum`, cuando el valor es texto.

#### Tooltip

[`Tooltip.tsx`](../../03-design-build/prototype/src/components/ui/Tooltip.tsx). Explicación corta.

- **Props:** `trigger`, `children` (el texto), `label?` (nombre accesible si el disparador es solo un ícono), `align?` = `start` \| `end`, `triggerClassName?`.
- **Anatomía:** el disparador es un `button`. La burbuja: fondo `text`, letra blanca `type-body-sm`, ancho 256 (tope de 100 vw − 32), `rounded-md`, `shadow-floating`, `z-overlay`, 8 px debajo.
- **Comportamiento:** se abre al pasar el mouse, al enfocar o al tocar (alterna). Lo cierran Esc, tocar fuera, quitar el mouse o perder el foco.
- **Accesibilidad:** `role="tooltip"`, enlazado con `aria-describedby`, `aria-expanded` en el disparador. Cerrado queda `sr-only`, así el lector lo lee siempre.
- **Usos:** `StatusTip` y el ícono «Importante» de comunicados.

#### Chulo

[`Movimiento.tsx`](../../03-design-build/prototype/src/components/ui/Movimiento.tsx). Confirma que algo quedó hecho (comprobante enviado, cuenta activada, contraseña guardada).

- **Props:** `size?` (por defecto 40; se usa en 24 y 40), `className?`.
- **Comportamiento:** círculo al 12 % y chulo que se dibuja en `--duration-slow` (300 ms) con `--ease-enter`. Con reducir movimiento aparece completo.
- **Accesibilidad:** `aria-hidden`. El texto que lo acompaña dice qué pasó.

#### Skeleton

[`DataTable.tsx`](../../03-design-build/prototype/src/components/ui/DataTable.tsx). Bloque de carga con la forma del contenido.

- **Props:** `className` (da el tamaño).
- **Tokens:** `--color-divider`, `--animate-skeleton` (pulso de opacidad a 0,5 en 1,6 s), `--radius-sm`.
- **Accesibilidad:** `aria-hidden`. La carga se anuncia en el contenedor (`DataTable` o la pantalla), no en cada bloque.

---

### Moléculas

#### Field, TextArea, Select y MoneyField

[`Field.tsx`](../../03-design-build/prototype/src/components/ui/Field.tsx). Capturar datos.

- **Anatomía común:** etiqueta arriba (`type-label`, `*` rojo si es obligatorio), control, y debajo `FieldNote`: error con ícono `WarningCircle` en `text-danger` y la ayuda en `text-tertiary` (`type-caption`). Con error la ayuda sigue debajo. Separación etiqueta → control 8.
- **Control (`controlClass`):** borde 2 px, `rounded-md`, `bg-surface`, `px-3`, `type-body`.

| Estado | Aspecto |
|---|---|
| Normal | Borde `border-control` |
| Hover (puntero) | Borde `text-secondary` |
| Foco | Borde `primary` + anillo |
| Error | Borde `danger`, `aria-invalid` |
| Solo lectura | Borde `divider`, fondo `surface-subtle` (se pasa como dato, no con `:read-only`, porque todo `select` lo cumple) |
| Deshabilitado | Borde `divider`, fondo `surface-subtle`, texto `text-tertiary` |

| Componente | Props propias | Notas |
|---|---|---|
| `Field` | `label`, `help?`, `error?`, `fieldSize?` = `md` (44) \| `lg` (56, `type-body-lg`), `ref?`, `onClear?` + las de `input` | `onClear` muestra un botón «Borrar {etiqueta}» cuando hay texto; quien lo usa limpia el valor y devuelve el foco (búsqueda de portería) |
| `TextArea` | `label`, `help?`, `error?`, `maxLength?` + las de `textarea` | 4 filas, mínimo 96. Con `maxLength` muestra «n / máx» con `aria-live="polite"` |
| `Select` | `label`, `help?`, `error?`, `controlClassName?` + las de `select` | Nativo (en celular abre el del sistema), 44 de alto, flecha `CaretDown`. `controlClassName` limita solo el control (por ejemplo `max-w-filter`) |
| `MoneyField` | `label`, `help?`, `error?`, `value?` / `defaultValue?` (solo dígitos), `onValueChange(digitos)` | «$» fijo, puntos de miles al escribir (`$ 1.840.000`), cifras tabulares, `inputMode="numeric"`. Conserva la posición del cursor. Si va en un formulario con `name`, el valor enviado lleva puntos: hay que quitarlos al leerlo. Va en `max-w-filter` |

- **Accesibilidad:** `label` con `htmlFor`. Ayuda y error en un mismo nodo enlazado por `aria-describedby`. Error con `aria-invalid`. El `*` es `aria-hidden`; el obligatorio lo da `required`.
- **Errores de formulario:** al enviar, el foco va al primer campo con error (lo hace cada pantalla y `ActionBar` con `pendientes`).

#### ChoiceGroup

[`Choice.tsx`](../../03-design-build/prototype/src/components/ui/Choice.tsx). Grupo de opciones o casillas.

- **Props:** `legend`, `required?`, `help?`, `error?`, `children`, `className?`.
- **Anatomía:** `fieldset` + `legend` (`type-label`, `*` si es obligatorio), luego ayuda y error del grupo (antes de las opciones) y las opciones con 8 entre sí.
- **Accesibilidad:** `aria-describedby` a la nota y `aria-invalid` en el `fieldset`. `ActionBar` lleva el foco a la primera opción de un grupo con error.

#### ChoiceTile

[`ChoiceTile.tsx`](../../03-design-build/prototype/src/components/ui/ChoiceTile.tsx). Elegir un día, un bloque horario o un tipo.

- **Props:** `name`, `value`, `checked?` o `defaultChecked?`, `disabled?`, `onChange?()`, `label` (nombre accesible completo, como «dom 13 de dic» o «15:00 a 18:00, ocupado»), `icon?`, `help?`, `children?`.
- **Con ícono (elección de tipo):** ícono de 24 arriba, etiqueta y ayuda opcional en `type-caption`, alineados al inicio y con relleno de 16. Se usa en Carro o Moto, tipo de PQRS, zona al reservar y medio de pago.
- **Estados:** el estilo de elegida sale del radio (`has-checked`), así sirve en formularios sin estado. No elegida con borde `border-control` y fondo `surface` \| elegida con borde `primary`, fondo `primary-tint` y texto `primary` (sin relleno sólido: el primario de la pantalla es el botón de enviar) \| deshabilitada con borde `divider`, fondo `surface-subtle`, texto `text-tertiary` \| foco: anillo en la caja (`has-focus-visible`).
- **Accesibilidad:** radio nativo escondido (`sr-only`): flechas para moverse y el lector la anuncia como opción con su `label`; la ayuda va por `aria-describedby`. Alto mínimo 44.

#### Combobox

[`Combobox.tsx`](../../03-design-build/prototype/src/components/ui/Combobox.tsx). Listas de más de 10 opciones (unidades, residentes).

- **Props:** `label`, `options` (`{ value, label, hint? }`), `value`, `onChange(v)`, `placeholder?` («Escribe para buscar»), `help?`, `error?`, `required?`, `className?`.
- **Anatomía:** campo con flecha. Debajo, la lista (`shadow-floating`, sin borde, máximo 288 de alto, filas de 44, pista en `type-body-sm` `text-tertiary`, chulo en la elegida).
- **Comportamiento:** escribir filtra por etiqueta y pista. ↑ ↓ recorren (y abren), Enter elige, Esc cierra y descarta lo escrito. Al salir: si lo escrito coincide exacto con una opción o hay un solo resultado, la elige; si no, muestra el error «Elige una opción de la lista».
- **Estados:** abierta, opción activa (`surface-subtle`), «Sin resultados», error.
- **Accesibilidad:** patrón ARIA combobox: `role="combobox"`, `aria-expanded`, `aria-controls`, `aria-autocomplete="list"`, `aria-activedescendant`; lista `role="listbox"` con `role="option"` y `aria-selected`. «Sin resultados» se anuncia en una región `aria-live="polite"`.

#### FileField

[`FileField.tsx`](../../03-design-build/prototype/src/components/ui/FileField.tsx). Subir foto o PDF (comprobante, importación, tarjeta de propiedad).

- **Props:** `label`, `accept?`, `help?`, `error?`, `required?`, `name?`, `cta?` (por defecto «Elegir foto o PDF»), `onFile(file | null)`, `subiendo?`.
- **Anatomía:** zona punteada de 2 px (mínimo 96 de alto) con ícono y `cta`. Al elegir, la zona cambia por una fila con el nombre del archivo y «Quitar {nombre}» (44 × 44).
- **Estados:** vacío \| hover `surface-hover` \| foco en la zona \| con archivo \| subiendo: barra fina indeterminada (`role="progressbar"`, «Subiendo {nombre}») \| error: borde `danger` y nota con ícono.
- **Comportamiento:** en celular abre cámara o galería (input nativo). Quitar limpia el input y devuelve el foco a la zona.
- **Accesibilidad:** el input nativo es `sr-only` dentro del `label`; nombre por `aria-labelledby`, nota por `aria-describedby`, `aria-invalid` con error.
- **Supuesto:** adjuntos PDF, JPG o PNG de hasta 10 MB (`edge-cases.md`).

#### Segmented

[`Segmented.tsx`](../../03-design-build/prototype/src/components/ui/Segmented.tsx). Cambios de modo cortos (Estructura por torre, Importar). Para vistas, `Tabs`; para filtrar con 4 o más opciones, `Filtrar`.

- **Props:** `label`, `options` (`{ value, label }`), `value`, `onChange(v)`.
- **Anatomía:** fila de botones de 36 (área táctil de 44), 8 entre sí. Solo etiqueta, sin contadores.
- **Estados:** elegido con borde `primary`, fondo `primary-tint`, peso 600 (no compite con el botón principal) \| no elegido con borde `border-control` y fondo `surface`.
- **Responsive:** en celular ocupa todo el ancho y reparte el espacio; si no cabe (letra grande), las opciones bajan de línea.
- **Accesibilidad:** `role="radiogroup"` con `aria-label`; cada opción `role="radio"` con `aria-checked`. Una sola parada de tab (la elegida); ← → ↑ ↓, Inicio y Fin cambian la opción y mueven el foco.

#### Tabs

[`Tabs.tsx`](../../03-design-build/prototype/src/components/ui/Tabs.tsx). Cambiar entre 2 o 3 vistas de la misma pantalla.

- **Props:** `label`, `options` (`{ value, label }`), `value`, `onChange(v)`, `children` (la vista activa).
- **Anatomía:** fila de pestañas de 44 de alto, 24 entre sí, sobre una línea de 2 px `divider`. Activa: subrayado de 2 px `primary`, peso 600, texto `primary`. Inactiva: `text-secondary`; con puntero, subrayado `border-control`. Sin bordes ni contadores. 24 entre la fila y la vista.
- **Responsive:** si no caben (letra grande), bajan de línea.
- **Accesibilidad:** patrón ARIA: `role="tablist"` con `aria-label`; cada pestaña `role="tab"` con `aria-selected` y `aria-controls`; la vista va en `role="tabpanel"` con `aria-labelledby`. Una sola parada de tab; ← →, Inicio y Fin cambian la vista y mueven el foco.
- **Dónde:** Mis reservas, Reservas, Portería, Comunicados y Encomiendas.

#### Filtrar

[`Filtrar.tsx`](../../03-design-build/prototype/src/components/ui/Filtrar.tsx). Filtrar una lista con 4 o más opciones. Usa Radix DropdownMenu.

- **Props:** `grupos` (`{ label, options, value, onChange(v), porDefecto }[]`).
- **Anatomía:** botón `secondary` sm con `FunnelSimple` y «Filtrar». El menú (`shadow-floating`, borde 2 px `divider`) tiene un grupo por criterio con su nombre en `type-caption` y opciones de 44 con chulo en la elegida. Al lado del botón, un chip por cada filtro activo (borde `primary`, fondo `primary-tint`, «×»).
- **Comportamiento:** elegir una opción filtra al instante. El chip vuelve el grupo a `porDefecto`; la opción por defecto no se muestra como chip.
- **Accesibilidad:** menú con `menuitemradio`, flechas, Esc y foco de vuelta al botón. El chip se llama «Quitar el filtro {opción}».
- **Dónde:** Mis visitantes, PQRS, Residentes y Vehículos.

#### Banner

[`Banner.tsx`](../../03-design-build/prototype/src/components/ui/Banner.tsx). Aviso en línea.

- **Props:** `tone?` = `info` \| `warning` \| `error`, `children`, `action?`, `live?` (por defecto encendido solo en `error`).

| `tone` | Fondo / texto | Ícono |
|---|---|---|
| `info` | `primary-tint` / `primary` | `Info` |
| `warning` | `tertiary-tint` / `on-tertiary-tint` | `Warning` |
| `error` | `danger-tint` / `on-danger-tint` | `WarningOctagon` |

- **Anatomía:** ícono de 20, texto `type-body-sm`, acción opcional (en celular debajo del texto, desde tablet al lado). `rounded-md`, `px-4 py-3`. Entra con opacidad en 200 ms.
- **Accesibilidad:** con `live`, `role="alert"` en error y `role="status"` en los demás. Los avisos fijos de la pantalla (advertencia legal, pago en validación) van sin `live` y se leen en su orden. Un aviso informativo que aparece tras una acción debe pasar `live`.

#### StatusTip

[`StatusTip.tsx`](../../03-design-build/prototype/src/components/ui/StatusTip.tsx). Estado de pago con su explicación.

- **Props:** `value` (`PaymentStatus`), `align?`, `audience?` = `administradora` \| `residente`.
- **Textos:** salen de un solo diccionario por público.

| Estado | `statusHelp` (administradora) | `statusHelpResidente` |
|---|---|---|
| Pagado | «La unidad no debe nada a la fecha.» | «Estás al día.» |
| Pendiente | «Tiene una cuota del mes sin pagar y aún no vence.» | «Tienes una cuota del mes por pagar y aún no vence.» |
| En validación | «Subió un comprobante. Mientras se valida, los bloqueos por mora quedan suspendidos.» | «Subiste un comprobante. Mientras la administración lo valida, los bloqueos por mora quedan suspendidos.» |
| En mora | «Tiene cuotas vencidas. Genera interés simple y puede activar bloqueos según las reglas del conjunto.» | «Tienes cuotas vencidas. Generan interés simple y pueden bloquear reservas según las reglas del conjunto.» |

- **Comportamiento:** `Tooltip` con `Status` como disparador; subrayado punteado al pasar el mouse. Área táctil de 44 de alto.

#### EmptyState

[`DataTable.tsx`](../../03-design-build/prototype/src/components/ui/DataTable.tsx). Lista o caja vacía.

- **Props:** `title`, `description?`, `action?`.
- **Anatomía:** centrado en `max-w-empty` (360): título `type-title-3`, descripción `type-body-sm` `text-secondary`, acción 8 px debajo.
- **Reglas:** va dentro de su tabla o caja, nunca suelto en el lienzo.

#### Steps

[`Steps.tsx`](../../03-design-build/prototype/src/components/ui/Steps.tsx). Tareas de varios pasos en una pantalla (Generar cuotas, Importar).

- **Props:** `steps` (nombres), `current` (índice), `label?` («Pasos»).
- **Estados por paso:** hecho (círculo `primary` con chulo, entra con `result-in`) \| actual (borde `primary`, nombre en `text`) \| pendiente (borde `border-control`, número en `text-tertiary`). Raya de unión que pasa a `primary` en 300 ms.
- **Responsive:** en celular solo se lee el nombre del paso actual; los demás quedan para el lector.
- **Accesibilidad:** `ol` con `aria-label`; el actual con `aria-current="step"`; los hechos dicen «(hecho)» al lector.

#### Progreso

[`Estados.tsx`](../../03-design-build/prototype/src/components/ui/Estados.tsx). Trabajos largos (E3: importar, enviar recibos, PDF del informe).

- **Props:** `texto`, `actual`, `total`.
- **Anatomía:** texto y «1.200 de 3.000» (cifras tabulares, formato `es-CO`) arriba; barra de 8 de alto en `divider` con relleno `primary` que avanza en 200 ms.
- **Accesibilidad:** `role="progressbar"` con `aria-valuemin`, `aria-valuemax`, `aria-valuenow` y `aria-label` = `texto`.
- **Regla de pantalla:** pasados unos 10 s aparece «Sigue generándose…» (o el texto de cada pantalla) con «Cancelar».

#### CifraQueCambia

[`Movimiento.tsx`](../../03-design-build/prototype/src/components/ui/Movimiento.tsx). Saldo o conteo que cambia tras una acción.

- **Props:** `valor` (texto ya formateado), `className?`.
- **Comportamiento:** la cifra nueva entra con 4 px de desplazamiento y opacidad en 200 ms (`value-in`).

#### Pagination

[`Pagination.tsx`](../../03-design-build/prototype/src/components/ui/Pagination.tsx). Tablas que crecen. Ayudante `pagina(rows, page, pageSize)`.

- **Props:** `page`, `pageSize`, `total`, `onChange(page)`, `label?` («Páginas»).
- **Anatomía:** «1 a 20 de 40» a la izquierda y dos botones `secondary` solo ícono de 44 («Página anterior», «Página siguiente»).
- **Estados:** anterior deshabilitado en la primera página, siguiente en la última. Si todo cabe en una página, no se muestra.
- **Accesibilidad:** `nav` con `aria-label`; el rango se anuncia con `aria-live="polite"`.
- **Reglas:** va debajo de la tabla, fuera de su caja. Las pantallas usan 20 filas por página.

#### ButtonGroup

[`ButtonGroup.tsx`](../../03-design-build/prototype/src/components/ui/ButtonGroup.tsx). Acciones hermanas.

- **Props:** `align?` = `start` \| `end`, `stretch?`, `className?`, `children`.
- **Comportamiento:** apiladas con 8 en celular y en fila con 16 desde tablet. La principal va primera en el código. `stretch` = cada botón a todo el ancho en celular. Desde tablet el grupo no se encoge.

---

### Organismos

#### DataTable

[`DataTable.tsx`](../../03-design-build/prototype/src/components/ui/DataTable.tsx). Listas.

- **Props:** `columns` (`{ key, header, numeric?, mobile?, wide?, render(row), sortValue? }`), `rows`, `rowKey`, `caption`, `actions?(row)`, `loading?`, `empty?`, `saliendo?` (claves de filas que salen), `sort?` (`{ key, dir }`), `onSort?`, `rowHref?(row)`, `layout?` (`table` \| `cards`), `pageSize?`. Ayudante `ordenar(rows, columns, orden)`: la pantalla ordena todas las filas antes de paginar.
- **Tablet y escritorio:** tabla blanca `rounded-lg`, encabezado `type-caption` 500 `text-secondary`, celdas `type-body-sm` con `px-4 py-3`, filas separadas por 2 px `divider`. Cifras a la derecha y tabulares. Las celdas no bajan de línea, salvo los textos largos («Qué sigue», «Motivo» o `wide`), que bajan con un mínimo de 192. Scroll horizontal con la primera columna fija; al desplazar, muestra un borde. Si la tabla no cabe, la columna de acciones queda fija a la derecha con una línea de 2 px que marca el corte, y sus acciones van en una sola línea.
- **`layout="cards"`:** tarjetas en todos los tamaños. Lo usan las pantallas del residente, que son angostas.
- **`pageSize`:** la tabla pagina sola y pone `Pagination` debajo (fuera de la caja). Si un filtro deja menos filas, la página se ajusta a la última que existe. Se usa con 20 en las listas que crecen.
- **Estado:** el texto de la columna de estado (`mobile="status"` o clave `estado`) se pinta con `Estado`. En esa columna solo van estados.
- **Celular:** cada fila es una tarjeta. Arriba la columna `mobile="title"` y la `mobile="status"`; debajo hasta 4 datos (`mobile="detail"`) en dos columnas; `hidden` no se muestra. Un dato vacío no muestra su etiqueta. Acciones al final.
- **Estados:** cargando (3 filas de `Skeleton`, `aria-busy`, y «Cargando {caption}» en una región de estado siempre montada) \| vacía (`empty` dentro de la caja, con el encabezado a la vista) \| fila que sale (se apaga en 200 ms con `useSalida`) \| fila con detalle (hover `surface-hover`, cursor de mano) \| encabezado ordenable (botón con flechas, `aria-sort`).
- **Comportamiento de `rowHref`:** la fila entera abre el detalle con el puntero o el dedo, salvo que se toque un control. El botón «Ver» se queda: es el camino del teclado y del lector.
- **Accesibilidad:** `caption` `sr-only`, `th scope="col"`, columna de acciones con «Acciones» para el lector, lista de celular con `aria-label` = `caption`.
- **Reglas:** nunca dentro de otra caja. Al llegar los datos entran con opacidad en 200 ms.

#### RowMenu

[`RowMenu.tsx`](../../03-design-build/prototype/src/components/ui/RowMenu.tsx). Acciones secundarias de una fila con tres acciones o más. Usa Radix DropdownMenu.

- **Props:** `que` (para el nombre accesible), `acciones` (`{ label, onSelect(), destructiva? }[]`).
- **Anatomía:** botón `ghost` sm de solo ícono (`DotsThree`), alineado al final. Menú con opciones de 44, ícono de 16 de su acción y texto `primary` 600; las que borran o cancelan, en `danger`.
- **Accesibilidad:** el botón se llama «Más acciones de {que}». Flechas, Esc y foco de vuelta al botón.

#### Dialog

[`Dialog.tsx`](../../03-design-build/prototype/src/components/ui/Dialog.tsx). Confirmar o completar algo. Usa Radix Dialog.

- **Props:** `trigger?`, `title`, `description?`, `children?`, `footer?`, `open?`, `onOpenChange?`. Exporta `DialogClose`.
- **Anatomía:** velo `bg-scrim` (`z-overlay`), caja blanca (`z-dialog`, `shadow-floating`, máximo 90 % del alto). Título `type-title-3`, descripción `type-body-sm`, contenido que se desplaza y pie fijo con borde superior de 2 px. «Cerrar» (X, 44 × 44) arriba a la derecha.
- **Responsive:** celular = hoja inferior a todo el ancho, sin agarradera (no se arrastra), con el área segura. Tablet y escritorio = centrado, `max-w-dialog` (480).
- **Pie:** la principal primero: arriba en celular, a la izquierda desde tablet. Cada botón a todo el ancho en celular. En diálogos con formulario, el botón del pie usa `type="submit"` y `form={id}`.
- **Movimiento:** hoja entra en 300 ms y sale en 200 ms; centrado entra y sale en 200 ms con 8 px.
- **Estados de más:** error al ejecutar (E1): `ErrorAccion` dentro del diálogo, que no se cierra y conserva los datos.
- **Accesibilidad:** Radix atrapa el foco, Esc cierra y el foco vuelve al disparador. El foco inicial cae en el primer campo, porque «Cerrar» va al final del DOM. Sin descripción no se repite el título (`aria-describedby` desligado).

#### UndoToast

[`UndoToast.tsx`](../../03-design-build/prototype/src/components/ui/UndoToast.tsx). Aviso flotante tras una acción, con «Deshacer» opcional.

- **Props:** `open`, `message`, `onUndo?`, `onClose()`, `duracion?` (por defecto 8000 ms; portería usa 10 000).
- **Anatomía:** caja oscura (`bg-text`, texto blanco `type-body-sm`, `shadow-floating`, `z-toast`) con el mensaje y «Deshacer» subrayado de 44 de alto.
- **Responsive:** celular arriba a todo el ancho (no tapa la barra de acciones); desde tablet abajo a la derecha.
- **Comportamiento:** se cierra solo al cumplir `duracion`. Se pausa con el puntero, el foco o el dedo encima y se reanuda al soltar.
- **Accesibilidad:** región `role="status"` `aria-live="polite"` siempre montada, así el mensaje se anuncia al aparecer. `data-surface="dark"` para el foco blanco.
- **Reglas de texto:** siempre con punto final.

#### ActionBar

[`ActionBar.tsx`](../../03-design-build/prototype/src/components/ui/ActionBar.tsx). Acciones de un formulario.

- **Props:** `children` (botones, la principal primero), `note?`, `pendientes?` (campos con error).
- **Responsive:** celular = fija abajo a todo el ancho, sobre el menú inferior (`--bottom-nav`), con el área segura y sombra flotante; reserva 160 px de espacio para no tapar el contenido. Tablet y escritorio = al final del contenido, a la derecha, con la nota a la izquierda.
- **`pendientes`:** la nota pasa a «1 campo por corregir» o «N campos por corregir» en rojo subrayado, y al tocarla lleva el foco al primer control con `aria-invalid` (campo o primera opción de un grupo).

#### Calendario

[`Calendario.tsx`](../../03-design-build/prototype/src/components/ui/Calendario.tsx). Elegir un día (reservas).

- **Props:** `mes` («2026-12»), `onMes`, `dia`, `onDia`, `marcas` (día → número de registros), `textoMarca(n)` («2 reservas»), `desde`, `hasta` (meses navegables).
- **Anatomía:** encabezado con «Mes anterior», nombre del mes («Diciembre de 2026», `type-title-3`) y «Mes siguiente» (botones `ghost` sm solo ícono). Grilla de 7 columnas, lunes primero, con iniciales «lun» a «dom». Cada día es un `ChoiceTile` con el número y la cantidad de registros.
- **Estados:** día elegido \| mes en el límite (flecha deshabilitada).
- **Accesibilidad:** `fieldset` con leyenda «Día, {mes}». El nombre de cada día incluye el número de registros («13 de diciembre, 2 reservas»). El nombre del mes se anuncia al cambiar (`aria-live`).

#### GuardResult

[`GuardResult.tsx`](../../03-design-build/prototype/src/components/ui/GuardResult.tsx). Resultado de portería (F5). Pieza firma de Rexi.

- **Props:** `outcome` = `autorizado` \| `a-pie` \| `no-autorizado`, `detail`, `note?`, `actions`, `fullscreen?`, `vibrar?` (por defecto encendido).

| `outcome` | Palabra | Fondo | Ícono |
|---|---|---|---|
| `autorizado` | «Autorizado» | `secondary` (esmeralda) | `CheckCircle` |
| `a-pie` | «Autorizado a pie» | `tertiary` (ámbar) | `PersonSimpleWalk` |
| `no-autorizado` | «No autorizado» | `danger` | `XCircle` |

- **Anatomía:** ícono `fill` de 40 y palabra en `type-display`, detalle en `type-body`, nota de qué hacer en `type-label`, acciones abajo (`Button variant="inverse" size="lg" full` y `inverse-quiet`). Texto blanco.
- **Comportamiento:** el color aparece en 120 ms y el ícono crece de 88 % a 100 % (`result-in`). `fullscreen` ocupa toda la pantalla en celular, con las acciones en el área segura; desde tablet vuelve a caja. Vibra en celular: una vez si entra, dos (120-80-120 ms) si no. No vibra con reducir movimiento, sin un toque previo, ni con la regla «Vibrar con el resultado en portería» apagada (`Vibrar.tsx`).
- **Accesibilidad:** `section` con `aria-label` = palabra y `data-surface="dark"`. El texto («Palabra. Detalle. Nota») va en un `p role="alert"` `sr-only` que se anuncia al montar; el bloque visual es `aria-hidden`. Las pantallas llevan el foco a la acción principal.

#### Estados del sistema

[`Estados.tsx`](../../03-design-build/prototype/src/components/ui/Estados.tsx). Un solo texto y aspecto para cada estado compartido de `edge-cases.md`. Detalle de uso por pantalla en `states-edge-cases.md`.

| Pieza | Props | Texto | Aspecto y accesibilidad |
|---|---|---|---|
| `SinConexion` (E4, E5) | `pendientes?`, `children?` | «Sin conexión. Datos de las 9:40.» + «1 registro espera conexión para enviarse.» o «N registros esperan…» + texto propio | Franja ámbar con `WifiSlash`, `role="status"`. La hora sale de `HORA_COPIA` |
| `TiempoAgotado` (E2 lectura) | `reintentar` (href) | «Tardó más de lo normal. Intenta de nuevo en un momento.» + «Reintentar» | `Banner` de error (`role="alert"`) con `ButtonLink` sm |
| `ResultadoIncierto` (E2 acción) | `revisar`, `href`, `etiqueta` | «No sabemos si se guardó. Revisa {revisar} antes de intentarlo de nuevo.» + botón a la lista | `Banner` de advertencia con `live`. Sin reintento directo |
| `ErrorAccion` (E1) | `que`, `children?` | «No se pudo {que}. Tus datos siguen aquí, intenta de nuevo.» | `Banner` de error. Dentro del diálogo o sobre la barra de acciones |
| `NoExiste` (E8) | `titulo`, `descripcion?`, `volver`, `etiqueta` | Por ejemplo «Esta visita ya no existe» + «Volver a mis visitantes» | `EmptyState` en caja blanca con `ButtonLink` `secondary` |
| `Progreso` (E3) | Ver arriba | | |

#### useSalida

[`Movimiento.tsx`](../../03-design-build/prototype/src/components/ui/Movimiento.tsx). Gancho para que una fila salga de la lista (K5).

- **Devuelve:** `saliendo` (para `DataTable`), `sacar(id, luego)` (marca la fila, espera 200 ms, o 120 ms con reducir movimiento, y ejecuta `luego`) y `cancelar()` (para «Deshacer» durante la salida).

#### Vibrar

[`Vibrar.tsx`](../../03-design-build/prototype/src/components/ui/Vibrar.tsx). Lógica interna de `GuardResult`, sin interfaz. Props: `patron` (ms).

## 5. Solo de la demo (`components/demo` y prototipo)

No se construyen en el producto. Se documentan para entender el prototipo.

| Pieza | Archivo | Qué hace |
|---|---|---|
| `ModoPresentacion` | [`components/demo/ModoPresentacion.tsx`](../../03-design-build/prototype/src/components/demo/ModoPresentacion.tsx) | `Switch` «Modo presentación», ayuda «Oculta las barras de estados del prototipo y la lista de pantallas.». Pone o quita `data-presentacion` en `html` y lo recuerda en `localStorage` (`rexi-presentacion`). Viene encendido. Un script en `app/layout.tsx` lo aplica antes de pintar. La regla CSS oculta todo lo que lleva `data-wireframe` |
| `ReiniciarDemo` | [`components/demo/ReiniciarDemo.tsx`](../../03-design-build/prototype/src/components/demo/ReiniciarDemo.tsx) | Botón `secondary` «Reiniciar demo». Abre el diálogo «¿Reiniciar la demo?» («Se borra lo que se registró en este navegador: vehículos, visitas, pagos y encomiendas vuelven a los datos de ejemplo.») con «Reiniciar» y «Cancelar». Al confirmar anuncia «Listo: la demo volvió a los datos de ejemplo.» |
| `StateBar` | [`app/_wireframes/States.tsx`](../../03-design-build/prototype/src/app/_wireframes/States.tsx) | Barra punteada con los estados y escenarios de cada pantalla (`?estado=…`). Lleva `data-wireframe` |
| Selector de rol del residente | [`app/residente/rol.tsx`](../../03-design-build/prototype/src/app/residente/rol.tsx) | Cambia el rol (propietario que vive, que no vive, arrendatario) para ver E6. El vacío por rol (`SinAccesoRol`) sí es producto |

## 6. Diferencias con design-system.md

Encontradas al verificar contra el código. Manda el código. Las filas 1, 2 y 4 ya se corrigieron; las demás quedan como aclaración de la ficha.

| # | Dónde | Dice | El código hace |
|---|---|---|---|
| 1 | `tokens.json` › `typeRole.display` y `typeRole.title-1` | Manrope 700 | **Resuelto (2026-12-12):** `tokens.json` dice 600, como el código, y `tokens:check` ahora compara los roles de texto |
| 2 | `tokens.json` › `typeRole` | Ocho roles | **Resuelto (2026-12-12):** se agregaron `body-lg`, `button-lg` y `status` (11 roles) |
| 3 | Ficha `Átomos/Status` | «Tipografía `type-caption`» | Las etiquetas de color usan `type-status` (12/16 en 500); pagado y pendiente van en `type-body-sm` |
| 4 | Ficha `Plantillas/MenuMovil` | «Atrapa el foco y Esc lo cierra» | **Resuelto (2026-12-12):** ahora usa Radix Dialog y hace las tres cosas |
| 5 | Ficha `Plantillas/Shell` | «Barra superior con buscador» | Solo la administradora tiene buscador, y no hace nada. Residente y portería no lo tienen |
| 6 | Ficha `Organismos/Calendario` | Estado «sin cupo» | `Calendario` no deshabilita días; el cupo se resuelve en los bloques horarios de la pantalla (`ChoiceTile disabled`) |
| 7 | Ficha `Átomos/Checkbox`, `Radio` | Estado de más «Error» | No tienen prop de error: el error va en `ChoiceGroup` |
| 8 | Ficha `Moléculas/Field…` | md 44 y lg 56 para `Field`, `Select`, `TextArea`, `MoneyField` | Solo `Field` tiene `fieldSize="lg"` |
| 9 | Ficha `Átomos/Skeleton` | «Brillo de 1,6 s» | Es un pulso de opacidad (a 0,5) en 1,6 s, sin brillo que recorre |
| 10 | Ficha `Átomos/Chulo` | Tamaños 24 y 40 | Acepta cualquier `size`; por defecto 40 |
| 11 | §2 Selector segmentado | «En celular… cada opción toma el ancho de su texto» | En celular cada opción crece para repartir el ancho (`flex-auto`) y la fila se desliza si no cabe |
| 12 | `Switch` | Deshabilitado con el token de opacidad | Usa `opacity-50` literal en lugar de `--opacity-disabled` (mismo valor) |
| 13 | Ficha `Moléculas/Pagination` | Estados «Primera o última página» | Además, si todo cabe en una página no se muestra |
