# Rexi · Revisión de preparación (03b)

## Corrida 2026-12-12 · Antes del handoff (cierre de la etapa 3)

**Alcance:** segunda corrida de la guía, antes de pasar a la etapa 4. Ruta «código primero»: no hay librería de Figma (decisión del 2026-12-12, `ds-orden.md`), así que `scopes`, variables ligadas y componentes desacoplados en Figma **no aplican**. El paquete de entrega (bloque 8) se arma en la etapa 4.
**Qué se revisó:** `tokens/tokens.json` y `globals.css`, `components/ui/*`, las 61 rutas del prototipo, `02-plan/screens.md` y `edge-cases.md`, `design-system.md`, `motion/motion-spec.md` y los 31 hallazgos de `ux-review.md` contra el código actual.
**Cómo:** `npm run tokens:check`, `tsc` y lint; conteo por script de valores sueltos, tamaños de texto, valores impares y `codeSyntax`; lectura de código con número de línea. Un agente de solo lectura revisó los 31 hallazgos y se comprobaron a mano los que quedan abiertos.

Semáforo: ✅ listo · ⚠️ parcial · ❌ falta · — no aplica o va en la etapa 4

| Bloque | Estado | En una línea |
|---|---|---|
| 1 · Tokens | ✅ | 147 tokens en dos capas (primitivos y semánticos) más componentes; 86 variables sincronizadas con el CSS; todos pares; contraste AA medido; sin modo oscuro, decidido por escrito |
| 2 · Uso de tokens | ✅ | Cero colores sueltos; los tamaños de texto, radios y sombras salen de los tokens |
| 3 · Componentes y estados | ⚠️ | Los 4 hallazgos de severidad 3 están resueltos; de los 31, quedan 7 parciales y 10 abiertos |
| 4 · Pantallas y flujos | ✅ | Las 61 rutas cubren A0–A8, B0–B4 y C0–C6; todos los estados de `edge-cases.md` están dibujados; responsive a 390, 768 y 1280 |
| 5 · Contenido y accesibilidad | ⚠️ | Sin lorem; números tabulares en 37 lugares. Fallan avisos al lector de pantalla en portería, tablas y botones |
| 6 · Movimiento | ✅ | Ficha aprobada, tokens de duración y curva, reducir movimiento resuelto. Sin Lottie, por decisión |
| 7 · Prototipo en código | ⚠️ | Compila, `tsc` y lint limpios, con barra de estados por pantalla. No está desplegado para las pruebas |
| 8 · Paquete de entrega | — | Fichas por componente ya en `design-system.md`; specs, tickets y steering del repo del producto se hacen en la etapa 4 |
| Coherencia de documentos | ⚠️ | `ux-review.md` marca los 31 como «Abierto»; `screens.md` y `design-system.md` tienen 4 líneas viejas |

---

## Resultado de los arreglos (2026-12-12)

La líder de diseño aprobó los tres lotes («Aplica todos los lotes A, B, C»). Quedaron aplicados en este mismo PR.

| Bloque | Antes | Después |
|---|---|---|
| 3 · Componentes y estados | ⚠️ | ✅ Los 31 hallazgos de `ux-review.md` están resueltos (ver su sección «Resultado») |
| 5 · Contenido y accesibilidad | ⚠️ | ✅ Por código. Falta probarlo con un lector de pantalla real, en la etapa 4 |
| 7 · Prototipo en código | ⚠️ | ✅ Compila y pasa las verificaciones. Vista previa privada publicada en Vercel el 2026-12-12 (etapa 4) |
| Coherencia de documentos | ⚠️ | ✅ |

- **Lote A:** el resultado de portería se anuncia con `role="alert"`. El aviso de Deshacer se reanuda al soltar el dedo. El botón cargando usa `aria-disabled` y anuncia `loadingLabel`. La tabla avisa la carga. La ayuda sigue bajo el error. El diálogo sin descripción no repite el título. Los avisos fijos ya no se anuncian al cargar (`Banner live`).
- **Lote C:**
  - El botón presionado se hunde un 2 %.
  - Hay un componente nuevo, `ChoiceGroup`, y la casilla obligatoria lleva `*`.
  - La búsqueda de portería tiene un botón para borrar.
  - La hoja inferior ya no tiene agarradera.
  - Los títulos van en 600 y hay tres roles tipográficos nuevos.
  - La tabla se ordena por encabezado, toda la fila lleva al detalle y la columna fija lleva borde.
  - La barra de acciones avisa «N campos por corregir» y lleva al primero.
  - El demo «Anular pago» valida el motivo.
  - La principal queda a la izquierda del grupo desde tablet, en la barra, el pie del diálogo y 19 grupos de botones de 11 pantallas.
  - El aviso de Deshacer dura 10 s en portería.
- **Lote B:** `ux-review.md`, `screens.md` (C0, A8 y nota de `/direccion`), `design-system.md` (componente firma, «Rechazar» y la sección «Cambios de la revisión de preparación») y la portada del prototipo.
- **Verificación:**
  - `tsc`, lint, build y `tokens:check` pasan sin errores.
  - En el navegador se probaron:
    - el orden de la tabla;
    - la fila que abre la ficha;
    - el diálogo que no cierra sin motivo;
    - «1 campo por corregir», que lleva a la primera opción;
    - el botón para borrar la búsqueda, que devuelve el foco;
    - el anuncio del resultado de portería.
  - Barrido de las 62 rutas a 390, 768 y 1280 px: 186 vistas sin scroll horizontal ni errores en la consola.
  - Las capturas están en `direccion-visual/preparacion/`.
  - **Se encontró y corrigió:** la región de anuncio del botón se estiraba dentro de los grupos `[&>*]:w-full` y daba 15 px de scroll horizontal en celular.

## Lo que bloquea el handoff

Son fallas que el equipo de desarrollo copiaría tal cual. Todas son pequeñas y están en componentes compartidos.

### Lote A · Avisos y accesibilidad (bloquea)

| # | Qué pasa | Evidencia | Arreglo |
|---|---|---|---|
| A1 | El resultado de portería no se anuncia: la región viva se monta ya con su contenido | `GuardResult.tsx:38-39`; `porteria/Buscar.tsx:292` | Región viva estable en la vista de portería que recibe el resultado (hallazgo 10) |
| A2 | Al tocar el aviso de Deshacer se pausa y nunca se reanuda: queda en pantalla para siempre | `UndoToast.tsx:27` (no hay `onTouchEnd`) | Reanudar al soltar el dedo (falla nueva, ligada al hallazgo 9) |
| A3 | El botón cargando se desactiva: pierde el foco y el lector no anuncia nada | `Button.tsx:105-106` | `aria-disabled` en vez de `disabled`, bloqueo del clic y texto de carga anunciado (hallazgo 13) |
| A4 | La tabla cargando no avisa al lector de pantalla | `DataTable.tsx:43`, `:61-71` | `aria-busy` y «Cargando…» oculto (hallazgo 11) |
| A5 | Con error, la ayuda del campo desaparece | `Field.tsx:29`, `:40` | Error y, debajo, la ayuda (hallazgo 22) |
| A6 | El diálogo sin descripción repite el título como descripción | `Dialog.tsx:61` | `aria-describedby={undefined}` (hallazgo 24) |
| A7 | Todo aviso en línea es `alert` o `status`, también los fijos como la advertencia legal: el lector los lee al cargar | `Banner.tsx:17` | Prop `live`, apagada por defecto (hallazgo 31) |

### Lote B · Documentos al día (bloquea)

| # | Qué | Arreglo |
|---|---|---|
| B1 | `ux-review.md` marca los 31 hallazgos como «Abierto» | Columna de estado con el resultado de esta corrida |
| B2 | `screens.md`: C0 dice que falta la contraseña nueva (ya existe en `/residente/ingresar`) y A8 apunta a E7, que quedó fuera del MVP | Corregir las dos filas |
| B3 | `design-system.md:72` dice «componente firma *a definir*», y en `:313` «Rechazar» confirma con `primary` en un caso y con `danger` en otro | Nombrar el resultado de portería como componente firma y dejar `danger` en las dos |
| B4 | Las propuestas `/direccion/[v]` siguen en el prototipo | Marcarlas como historial de decisión, fuera del handoff |

## No bloquea: ajustes de severidad 1–2 (decide la líder de diseño)

Afinan el sistema, pero ninguno rompe una tarea. Se pueden hacer ahora o esperar a lo que digan las pruebas de la etapa 4.

| # | Hallazgo | Qué falta |
|---|---|---|
| C1 | 12 · Presionado | El presionado de los botones mide 1,24:1 y 1,17:1: en el celular casi no se nota |
| C2 | 16 · Casillas y opciones | No hay `ChoiceGroup` con error del grupo, ni `*` en la casilla obligatoria |
| C3 | 19 · Búsqueda de portería | Falta el botón para borrar el campo |
| C4 | 25 · Hoja inferior | La agarradera no se puede arrastrar: quitarla o hacer que cierre |
| C5 | 28 · Roles tipográficos | Faltan `type-button-lg` y `type-status`; decidir si los títulos van en 600 |
| C6 | 29 · Tabla | No tiene orden por columna ni fila con chevrón, y la columna fija no lleva borde al desplazar |
| C7 | 30 · Barra de acciones | «2 campos por completar» debería ser un enlace que lleve al primer error |
| C8 | 8 · Catálogo | El demo «Anular pago» cierra sin validar el motivo (las pantallas sí validan) |
| C9 | 5 · Orden de foco en tablet | En tablet y escritorio, el tab recorre la barra de acciones de derecha a izquierda |
| C10 | 9 · Aviso de Deshacer | 8 s fijos; en portería se pedían 10 s |

## Va en la etapa 4

- **Vista previa desplegada** para las pruebas con administración, residentes y portería. Es lo primero de la etapa 4 y necesita tu aprobación, porque publica el prototipo.
- **Paquete de entrega:** `specs.md` por componente (las fichas de `design-system.md` son la base), `states-edge-cases.md`, `tickets.md` en Gherkin con su línea «Diseño», y las fichas de pantalla en el steering del repo del producto.
- ***Dato pendiente* visible en la interfaz:** el canal de contacto para el tratamiento de datos (`residente/activar/Activar.tsx:48`). Lo define la administradora del piloto con el abogado.
- **60 *Supuestos*** marcados en el código, para confirmar en las pruebas o con el negocio.

## Bien resuelto

- **Tokens:** una sola fuente (`tokens.json`) con verificación automática contra el CSS (`npm run tokens:check`).
- **Código:** cero colores sueltos. Los 50 valores arbitrarios de Tailwind son variables de tokens, áreas seguras o grillas. Los 7 estilos en línea son anchos que salen de datos (barras de progreso y vista del catálogo).
- **Estados:** cada pantalla elige su estado o escenario desde su barra. Hay piezas compartidas para sin conexión, tiempo agotado, resultado incierto, error al ejecutar y no existe.
- **Hallazgos de severidad 3:** los cuatro, resueltos (selector, foco sobre fondos oscuros, destructivo relleno solo en el diálogo y el tercer resultado «Autorizado a pie»).

## No verificado

- Lector de pantalla real (VoiceOver o TalkBack) y teclado completo: el lote A sale de leer el código.
- Celular real: área segura, selector nativo y vibración. Todo se probó en emulación.
- Librería de Figma: no aplica por decisión.

---

## Corrida 2026-12-11 · Sistema de diseño mínimo en código, antes de los wireframes

**Alcance:** ruta "código primero". Todavía no hay Figma de UI ni pantallas, así que los puntos que dependen de Figma (`scopes`, variables sin ligar, componentes desacoplados), de pantallas (inventario, rutas por pantalla) o del paquete de entrega van como **no aplica aún** y no cuentan como falla.
**Qué se revisó:** `tokens/tokens.json`, `prototype/src/app/globals.css`, `prototype/src/components/ui/*` (10 archivos, 15 componentes exportados), `/componentes` y `/componentes/vista`, y `design-system.md`.
**Cómo:** lectura de código con número de línea, script de contraste WCAG sobre los 21 colores, `npm run build` y `npm run lint`, y medición en el navegador con `next start -p 3014` a 390, 768 y 1280 px (servidor detenido al terminar).

Semáforo: ✅ listo · ⚠️ parcial · ❌ falta · — no aplica aún

| Bloque | Estado |
|---|---|
| 1 · Tokens | ⚠️ |
| 2 · Uso de tokens en el código | ⚠️ |
| 3 · Componentes y estados | ❌ |
| 4 · Pantallas y flujos | — (el comportamiento responsive sí está decidido: ✅) |
| 5 · Contenido y accesibilidad | ❌ |
| 5b · Layout y responsive | ⚠️ |
| 6 · Movimiento | ✅ |
| 7 · Prototipo (compila y pasa el lint) | ✅ |
| 8 · Paquete de entrega | — |
| Coherencia con `design-system.md` | ⚠️ (5 "✅" no se cumplen en el código) |

---

## Bloqueantes (se cierran antes de empezar los wireframes)

| # | Bloqueante | Evidencia | Arreglo propuesto | Dueño |
|---|---|---|---|---|
| B1 | **El selector siempre se ve como "solo lectura" y pierde el borde rojo de error.** `:read-only` coincide con todo `<select>` (no es editable como texto), así que `read-only:border-divider read-only:bg-surface-subtle` se aplica siempre y, como la variante va después en la cascada, también tapa `border-danger`. | `prototype/src/components/ui/Field.tsx:14` (clase) y `:75` (se usa en `Select`). Medido en el navegador: `select.matches(':read-only') = true`, borde `rgb(225,230,239)` (divider) y fondo `rgb(241,244,250)`; un campo normal da borde `rgb(125,133,148)` y fondo blanco. | Cambiar `read-only:` por `read-only:not-[select]:` o mejor pasar el estado como prop (`readOnly`) y aplicar las clases solo a `input`/`textarea`. Ordenar el error después de las variantes (`aria-invalid:border-danger`). | Diseño (código del prototipo) |
| B2 | **El foco no se ve sobre fondos oscuros o de color.** Hay un solo anillo, `--color-primary` (#0a2540), para todo. Sobre el aviso flotante (fondo `bg-text`, #0b1c30) da **1,11 : 1**; sobre el resultado de portería verde o rojo da **2,40 : 1**. WCAG 2.4.7 / 2.4.13 y 1.4.11 piden ≥ 3 : 1. | `prototype/src/app/globals.css:265-268`; `components/ui/UndoToast.tsx:23,29`; `components/ui/GuardResult.tsx:22`; acciones en `app/componentes/page.tsx:187,193`. Contraste calculado con la fórmula WCAG. | Agregar un token `color.focus-inverse` (blanco) y una clase `focus-visible:outline-white` (o variable `--focus-ring` que cambie dentro de superficies oscuras). Verificar ≥ 3 : 1 en cada superficie. | Diseño |
| B3 | **El botón pequeño solo ícono mide 40 × 36 y su área táctil queda en 40 × 44.** El pseudo-elemento solo crece en vertical (`before:inset-x-0 before:-inset-y-1`). Es el botón de "Editar" de cada fila de la tabla. | `components/ui/Button.tsx:21` y `:72`. Medido a 390 px: 4 botones "Editar …" de 40 × 36, `::before` con `left/right: 0px`. | En `iconOnly` + `sm` usar `before:-inset-x-1` (o `min-w-target` en el pseudo-elemento) para llegar a 44 × 44, o usar `size="md"` en filas en celular. | Diseño |
| B4 | **El resultado de portería no cumple lo que promete `design-system.md`.** Dice "acción de 56; ocupa la pantalla en celular" (✅), pero el componente no ocupa la pantalla y la acción no es un componente: son dos `<button>` escritos a mano en el catálogo, sin hover, con `text-md font-semibold` suelto y sin estado de foco visible (ver B2). | `components/ui/GuardResult.tsx:20-23` (sin `min-h-dvh`/`fixed` en celular); `app/componentes/page.tsx:187,193`; `design-system.md` § 3 fila "Resultado de portería". | Agregar a `Button` una variante `inverse` (fondo blanco, texto `text`, foco blanco) y que `GuardResult` reciba `actionLabel`/`onAction` y la dibuje con `Button size="lg" block`. En celular: `fixed inset-0` o `min-h-dvh`. | Diseño |
| B5 | **Los nombres de tokens no son 1 : 1 entre `tokens.json` y `globals.css`, y faltan tokens que el código necesita.** No hay `codeSyntax` (ni `$extensions`) que diga cómo se llama cada token en código, y no hay capa de primitivos con alias (0 referencias `{…}` en el JSON), lo que choca con el objetivo "re-marcable". | Ver tabla 1.b (17 diferencias). JSON: `tokens/tokens.json` (0 alias; 0 `codeSyntax`). CSS: `globals.css:22-129`. | (1) Agregar `$extensions.codeSyntax.web` por token o renombrar para que el nombre CSS salga del JSON. (2) Pasar al JSON lo que solo está en CSS (scrim, opacidades, blanco) y al CSS lo que solo está en el JSON (espacios por relación, tamaños de ícono, separación entre objetivos, ancho máximo). (3) Agregar primitivos (`color.navy.900`, `color.emerald.700`, …) y hacer que los semánticos sean alias. | Diseño |

**Orden recomendado:** B5 (tokens: todo depende de ellos) → B2 (token de foco inverso, sale de B5) → B1 → B3 → B4 (usa la variante nueva del botón y el foco de B2). Después, los ⚠️ de los bloques 3 y 5b.

---

## 1 · Tokens

### 1.a Lista de control

| Punto | Estado | Evidencia | Qué falta | Dueño |
|---|---|---|---|---|
| Capas primitivos → semánticos | ❌ | `tokens.json`: 0 valores con referencia `{…}`. Los 21 colores son hex directos con nombre semántico (`color.primary.default` = `#0a2540`, línea 6 en adelante). | Capa de primitivos y semánticos como alias. Sin esto, re-marcar implica editar cada semántico. | Diseño |
| Color | ✅ | 21 tokens: principal (4), secundario (3), terciario (3), error (3), neutros (8). | — | — |
| Tipografía: familias, tamaños, pesos | ✅ | `font.family` (2), `font.size` (8, 12–40), `font.weight` (4). | — | — |
| Alturas de línea | ⚠️ | Hay **dos** grupos: `font.line-height` (1.2 y 1.5, sin unidad, línea 169) y `font.lineHeight` (8 valores en px, línea 178). Los de 1.2/1.5 no se usan en CSS y contradicen la regla de px pares. Los nombres mezclan kebab y camelCase. | Borrar `font.line-height` y dejar uno solo, en kebab-case. | Diseño |
| Roles tipográficos | ⚠️ | `typeRole` (línea 355) son textos (`"Manrope 700 40/48; celular 32/40"`), no tokens DTCG `typography`. En CSS los roles repiten valores en px en vez de leer `--text-*` (`globals.css:151-216`). | Tokens `typography` compuestos con alias a familia/tamaño/peso/altura, y utilidades `type-*` que usen `var(--text-…)`. | Diseño |
| Espaciado | ⚠️ | Escala 4–64 (9 pasos) ✅. Espacios por relación (`space.semantic`, 8 tokens, línea 237) **no existen en CSS**: el código usa `gap-2`, `gap-6` sueltos. | Exponer `--spacing-field-gap`, `--spacing-label-control`, etc. (o documentar que `gap-2 = label-control`). | Diseño |
| Grilla y columnas | ✅ | `layout.columns` 4/8/12, `layout.gutter`, `layout.margin`; en CSS `page-grid` (`globals.css:219`) y `--grid-gutter`/`--page-margin` por punto de quiebre. Medido: 12 columnas y medianil 24 a 1280. | `layout.columns` sin `$type` (línea 393). | Diseño |
| Puntos de quiebre | ✅ | JSON 768 / 1280 = CSS `--breakpoint-tablet/desktop` (`globals.css:84-85`). | — | — |
| Ancho máximo | ⚠️ | `layout.max-width` 1280 en JSON (línea 428), sin variable CSS; el catálogo usa `max-w-[1280px]` (`app/componentes/page.tsx:58`). | `--container-page: 1280px` en `@theme`. | Diseño |
| Radios | ⚠️ | 4/8/12 ✅. `radius.full` = `9999px` (línea 284) es impar. | Cambiar a `999px` o `calc(infinity * 1px)` para cumplir la regla de pares. | Diseño |
| Bordes | ⚠️ | `border.width` 2px (línea 433) ✅ valor; sin variable CSS (se usa `border-2` de Tailwind). | Aceptable; dejar escrito que `border-2` es el token. | Diseño |
| Elevación | ✅ | `shadow.floating` de 2 capas = `--shadow-floating` (`globals.css:94`). | — | — |
| Capas (z-index) | ⚠️ | JSON 5 (`base`, `sticky`, `overlay`, `dialog`, `toast`); CSS 4 (`globals.css:126-129`), falta `--z-base`. | Agregar `--z-base: 0`. | Diseño |
| Movimiento | ✅ | 3 duraciones y 3 curvas iguales en JSON y CSS (`globals.css:97-99`, `123-125`). | Las animaciones de giro (1s) y esqueleto (1.6s) (`globals.css:100-101`) no están en el JSON. | Diseño |
| Iconos | ⚠️ | `size.icon` 16–40 en JSON (línea 330); sin variable CSS; en código son números sueltos (`size={16}` ×1, `{20}` ×3, `{24}` ×1, `{40}` ×1). | Constante `iconSize` en TS generada del JSON, o al menos usarla en `Button` y `Banner`. | Diseño |
| Tamaños de control | ✅ | 36/44/56 en JSON (`size.control-*`) y CSS (`--spacing-control-*`, `globals.css:112-114`). Nombre distinto (ver 1.b). | — | — |
| Áreas táctiles | ⚠️ | `size.target-min` 44 = `--spacing-target` ✅. `size.target-gap` 8 (línea 327) no existe en CSS. | Exponerlo. | Diseño |
| Opacidad | ❌ | No hay tokens de opacidad; el código usa `opacity-50` (`Button.tsx:69`, `Choice.tsx:62`) y `white/10`, `white/20` (`UndoToast.tsx:29`). | `opacity.disabled`, `opacity.hover-inverse`, `opacity.pressed-inverse`. | Diseño |
| Scrim y blanco | ❌ | `--color-scrim` (#0b1c3066) y `--color-white` solo están en CSS (`globals.css:52-53`). | Pasarlos al JSON. | Diseño |
| Modos | ✅ | Solo claro; modo oscuro fuera del MVP 1, decidido por escrito (`design-system.md` § 5, 2026-12-11). | — | — |
| Solo valores pares | ⚠️ | Impares: `radius.full` 9999px (JSON 284); `mt-px` = 1px (`Banner.tsx:18`). Paso no permitido por la propia regla del JSON ("se quitan 2,5"): `before:-inset-2.5` (`Choice.tsx:61`, 10 px). | Corregir esos 3. | Diseño |
| Contraste AA | ✅ | 30 pares calculados. Mínimos: `text-tertiary`/`surface-subtle` 5,26; `tertiary`/`tertiary-tint` 5,00; `danger`/`danger-tint` 5,40; blanco sobre `secondary` 6,48 y sobre `danger` 6,46; `border-control`/`surface` 3,71 (no texto, ≥ 3). Todos pasan. **Excepción: anillo de foco (B2).** | — | — |
| `scopes` y `codeSyntax` | — / ❌ | `scopes` es de Figma: no aplica aún. `codeSyntax`: 0 tokens, y en código primero es lo que garantiza el nombre en CSS (B5). | Ver B5. | Diseño |
| Exportado en DTCG y versionado | ✅ | `tokens/tokens.json` en el repo, con `$type` por grupo. | — | — |

### 1.b Nombres JSON ↔ CSS que no coinciden (17)

| JSON | CSS | Problema |
|---|---|---|
| `color.primary.on` | `--color-on-primary` | Orden invertido |
| `color.secondary.on-tint` | `--color-on-secondary-tint` | Orden invertido (igual en `tertiary` y `danger`) |
| `color.neutral.*` (8) | `--color-canvas`, `--color-text`, … | Se pierde `neutral` |
| `size.control-sm/md/lg` | `--spacing-control-sm/md/lg` | `size` → `spacing` |
| `size.target-min` | `--spacing-target` | Nombre distinto |
| `size.target-gap` | — | Falta en CSS |
| `size.icon.*` (5) | — | Falta en CSS |
| `space.semantic.page-margin` | `--page-margin` / `--spacing-page` | Dos nombres |
| `space.semantic.card-inset` | `--card-inset` / `--spacing-card` | Dos nombres |
| `space.semantic.*` (otros 6) | — | Faltan en CSS |
| `layout.gutter.*` | `--grid-gutter` / `--spacing-gutter` | Dos nombres |
| `layout.max-width` | — | Falta en CSS |
| `font.lineHeight.*` | `--text-*--line-height` | Convención distinta (aceptable por Tailwind, pero documentarlo) |
| `font.line-height.tight/normal` | — | Sobran en el JSON |
| `motion.duration.*` | `--duration-*` | OK, pero en `:root` y no en `@theme`, por eso se escribe `duration-(--duration-fast)` |
| `zIndex.base` | — | Falta en CSS |
| — | `--color-scrim`, `--color-white` | Faltan en el JSON |

## 2 · Uso de tokens en el código

| Punto | Estado | Evidencia | Qué falta | Dueño |
|---|---|---|---|---|
| Colores hex sueltos en componentes | ✅ | 0 hex en `*.tsx` (grep `#[0-9a-f]{3,8}`). Todos los colores salen de `@theme`. | — | — |
| Valores arbitrarios `[…]` | ⚠️ | 13 fuera de animaciones: `max-w-[960px]` (`app/page.tsx:5`), `max-w-[640px]` (`app/page.tsx:7`, `componentes/page.tsx:19,61`), `max-w-[1280px]` (`componentes/page.tsx:58`), `max-w-[720px]` (`:203`), `max-w-[480px]` (`Demos.tsx:61`), `max-w-[360px]` (`DataTable.tsx:129`), `tablet:w-[480px]` y `max-h-[90dvh]` (`Dialog.tsx:46,42`), `pb-[max(16px,…)]` (`Dialog.tsx:43`, `ActionBar.tsx:10`). | Tokens de ancho de lectura (`--container-prose: 640px`, `--container-dialog: 480px`) y usar `p-4` en el `max()` vía `var(--spacing-page)`. | Diseño |
| Tamaños de texto fuera de los roles | ⚠️ | En componentes: `text-xs`/`text-sm` + `font-medium` en `Status.tsx:16,18,19`; `text-md font-semibold` en `Button.tsx:23`; `type-label` + `font-semibold` en el mismo botón (`Button.tsx:22,67`: el rol dice 500 y queda 600); `type-caption font-medium` en `DataTable.tsx:41`. En páginas: `componentes/page.tsx:187,193`. | Que cada uno use un rol (`type-caption`, `type-label`) o crear el rol `type-button` y `type-button-lg`. | Diseño |
| Opacidades sueltas | ❌ | `opacity-50` ×2, `white/10`, `white/20` (ver 1.a). | Tokens de opacidad. | Diseño |
| Márgenes de página | ⚠️ | El catálogo usa `px-page` ✅, pero la portada usa `px-8` (`app/page.tsx:5`). | Cambiar a `px-page`. | Diseño |
| Sombras | ✅ | Solo `shadow-floating` (Dialog, ActionBar, UndoToast). | — | — |
| Variables ligadas en Figma | — | No hay Figma de UI. | — | — |

## 3 · Componentes y estados

### 3.a Componente × estado

✅ existe · ❌ falta · ⚠️ existe con problema · · no aplica

| Componente | Normal | Hover | Foco | Presionado | Deshab. | Cargando | Error | Vacío | Selecc. | Solo lect. |
|---|---|---|---|---|---|---|---|---|---|---|
| `Button` (4 variantes × 3 tamaños) | ✅ | ✅ | ⚠️ global; no se ve sobre fondos oscuros (B2) | ✅ `active:` | ✅ | ✅ `loading` + `aria-busy` | · | · | ❌ sin `pressed`/`selected` (el catálogo lo imita cambiando de variante, `Demos.tsx:39`) | · |
| `Field` | ✅ | ✅ | ✅ borde + anillo | · | ✅ | · | ✅ ícono + `aria-invalid` + `aria-describedby` | ✅ placeholder | · | ⚠️ al pasar el mouse toma el borde de hover (la regla `read-only:` va antes del bloque `hover` en la cascada) |
| `TextArea` | ✅ | ✅ | ✅ | · | ✅ | · | ✅ | ✅ | · | ⚠️ igual que `Field`. **Contador: ❌** (no hay prop) |
| `Select` | ❌ se ve como solo lectura (B1) | ⚠️ | ✅ | · | ✅ | · | ❌ el borde rojo queda tapado (B1) | · | · | ❌ no se distingue (B1) |
| `Checkbox` / `Radio` | ✅ nativo | ❌ | ✅ nativo + anillo | ✅ nativo | ✅ | · | ❌ sin prop `error` | · | ✅ nativo | · |
| `Switch` | ✅ | ❌ | ✅ | · | ✅ | ❌ (la regla "se aplica al instante" necesita guardando / no se guardó) | ❌ | · | ✅ `aria-checked` | · |
| `Status` | ✅ 4 valores | · | · | · | · | · | · | · | · | · |
| `DataTable` | ✅ | ❌ sin hover de fila | · | · | · | ⚠️ esqueleto sin `aria-busy` ni texto para lector de pantalla | ❌ | ✅ dentro de la caja | ❌ sin selección de filas | · |
| `EmptyState` / `Skeleton` | ✅ | · | · | · | · | ✅ | · | ✅ | · | · |
| `Dialog` | ✅ | ✅ botón Cerrar | ✅ atrapado y vuelve al origen (medido: foco en "Cerrar" al abrir, vuelve a "Anular pago" con Esc) | ✅ | · | ❌ sin estado "confirmando" | ❌ (se puede meter un `Banner`, pero no está previsto) | · | · | · |
| `Banner` | ✅ info, advertencia, error | · | · | · | · | · | ✅ `role="alert"` | · | · | · |
| `UndoToast` | ✅ 8 s, pausa con mouse y foco | ✅ | ❌ invisible (1,11 : 1, B2) | ✅ | · | · | · | · | · | · |
| `GuardResult` | ✅ autorizado / no autorizado | · | ❌ (B2) | · | · | ❌ "verificando" | · | · | · | · |
| `ActionBar` | ✅ | · | · | · | · | · | · | · | · | · |

**Huecos que suman:** 1 componente roto (`Select`), 6 estados de error faltantes (Checkbox, Radio, Switch, DataTable, Dialog, GuardResult/carga), 3 de cargando (Switch, Dialog, GuardResult), 2 de seleccionado (Button, DataTable), hover faltante en Checkbox/Radio/Switch/filas.

### 3.b Props y nombres

| Punto | Estado | Evidencia | Qué falta |
|---|---|---|---|
| Nombres en inglés y estilo React | ✅ | `variant`, `size`, `icon`, `loading`, `block`, `tone`, `open`/`onOpenChange`. | — |
| Consistencia de `onChange` | ⚠️ | `Switch` usa `onChange(v: boolean)` (`Choice.tsx:41`); `Checkbox`/`Radio`/`Field` usan el evento nativo. | Llamarlo `onCheckedChange(v)` como Radix, o aceptar el evento. |
| `className`, `id`, `name` | ⚠️ | `Switch` no acepta `className`, `id` ni `name` (`Choice.tsx:31-43`); `Banner`, `GuardResult` y `ActionBar` no aceptan `className`. | Aceptarlos. |
| Obligatorio | ⚠️ | `Field` muestra `*` con `required`; `Checkbox` con `required` no lo muestra (`componentes/page.tsx:161`). | Mismo `*` en `Choice`. |
| Variante para fondo de color | ❌ | No existe; ver B4. | `variant="inverse"`. |
| Íconos como componentes | ✅ | Phosphor, `icon` recibe el componente y el botón pone el tamaño. | — |

## 4 · Pantallas y flujos

| Punto | Estado | Evidencia |
|---|---|---|
| Inventario `screens.md` vs Figma vs rutas | — | No hay Figma de UI ni rutas de pantalla (rutas actuales: `/`, `/componentes`, `/componentes/vista`). Empieza con los wireframes de F2, F5 y F4. |
| Estados de `edge-cases.md` por pantalla | — | Igual. |
| Comportamiento responsive decidido | ✅ | `design-system.md` § 1 (puntos de quiebre y grilla) y § 3; `brief.md:65-66`. |

## 5 · Contenido y accesibilidad

| Punto | Estado | Evidencia | Qué falta | Dueño |
|---|---|---|---|---|
| Sin lorem ni textos de relleno | ✅ | Textos en español con datos de ejemplo del dominio (`Demos.tsx:18-23` marcados como ficticios). | — | — |
| Áreas táctiles ≥ 44 | ❌ | Medido a 390 px: botón solo ícono pequeño 40 × 36 con área de 40 × 44 (B3). Botones `sm` con texto: 36 de alto con `::before` de −4 px → 44 ✅. `Switch` 44 × 24 con `::before` de −10 px → 64 × 44 ✅. Casillas 20 × 20 dentro de una fila de 44 con `label` ✅. | B3. | Diseño |
| Foco visible | ❌ | B2. | Token de foco inverso. | Diseño |
| Etiquetas y nombres accesibles | ✅ | `label htmlFor` en campos, `aria-label` en botón solo ícono y en Cerrar, `caption` en tabla, `aria-labelledby` en Switch. | — | — |
| Orden de lectura | ⚠️ | `ActionBar` y el pie del `Dialog` usan `flex-col-reverse`: en celular la acción principal se ve arriba pero en el DOM va última (`ActionBar.tsx:12`, `Dialog.tsx:69`; medido: "Guardar cambios" top 732, "Cancelar" top 784). El comentario de `ActionBar.tsx:5` dice "primera en orden de lectura", y no es así. | Decidir: o el comentario se corrige, o se ordena el DOM con la principal primero y se usa `flex-row-reverse` en tablet. | Diseño |
| Números tabulares | ✅ | `tabular-nums` en columnas numéricas (`DataTable.tsx:70,109`) y en el catálogo. `formatCOP` sin decimales (`lib/format.ts:1-10`). | — | — |
| Anuncios | ⚠️ | `Banner` info/advertencia usa `role="status"` aunque sea un aviso fijo (se anuncia al montar). `UndoToast` sin botón de cerrar; depende de 8 s con pausa (cumple 2.2.1 por la pausa). | Usar `role="status"` solo en avisos que aparecen por una acción. | Diseño |

## 5b · Layout y responsive

| Punto | Estado | Evidencia (medido en el navegador) | Qué falta | Dueño |
|---|---|---|---|---|
| Tabla → tarjetas en celular | ✅ | 390 px: tabla `display:none`, 4 tarjetas con identificador y estado arriba y máx. 4 datos (`DataTable.tsx:29-31`). 768 px: tabla visible, primera columna fija, sin cortar (701/701). | — | — |
| Diálogo → hoja inferior en celular | ✅ | 390 px: ancho 390, pegado abajo (top 512, bottom 844), radio superior 12, área segura en `pb`. 768 px: 480 de ancho, centrado (left 144). | — | — |
| Acciones a todo el ancho en celular | ✅ | `ActionBar` 358 px por botón a 390; pie del diálogo 358; `Button block` ocupa la columna en celular y 136 px (natural) en tablet. | — | — |
| Sin scroll horizontal de página | ✅ | `scrollWidth` = ancho de ventana a 390 (390), 768 (753, sin desborde) y 1280 (1265). 0 elementos que se salen. | — | — |
| Hover solo con puntero | ✅ | Las 8 reglas `:hover` del CSS compilado están dentro de un solo `@media (hover:hover)`. | — | — |
| Barra de acciones fija sin tapar contenido | ⚠️ | En celular es `fixed` y no reserva espacio; el catálogo lo resuelve a mano con `pb-48` (`componentes/page.tsx:58`). | Que `ActionBar` deje un espaciador del mismo alto, o una utilidad `pb-action-bar`. | Diseño |
| Aviso flotante y barra de acciones | ⚠️ | A 390 px el aviso (776–836) queda encima de la barra de acciones (desde 688); además usa `bottom-4` sin área segura (`UndoToast.tsx:23`). | En celular, subir el aviso sobre la barra (variable `--action-bar-height`) y sumar `env(safe-area-inset-bottom)`. | Diseño |
| Títulos que bajan un paso | ✅ | `h1` 24/32 en celular y 32/40 a 768 (`globals.css:162-172`). | — | — |
| "Ocupa la pantalla en celular" (portería) | ❌ | B4. | — | Diseño |

## 6 · Movimiento

| Punto | Estado | Evidencia | Qué falta |
|---|---|---|---|
| Ficha de movimiento | ✅ | `design-system.md` § 1 y catálogo: rápido 120 / medio 200 / lento 300, curvas estándar, entrada y salida; qué se anima en cada caso. | — |
| Reducir movimiento | ✅ | `globals.css:270-277`: animaciones y transiciones a 1 ms y una sola iteración (el esqueleto y la hoja quedan quietos). | Nota: el giro del botón cargando también se detiene; el estado sigue anunciado por `aria-busy`, pero conviene mostrar texto ("Guardando") como en `Demos.tsx:132`. |
| Lottie u otros archivos | — | No hay animaciones de archivo. | — |

## 7 · Prototipo en código

| Punto | Estado | Evidencia |
|---|---|---|
| Compila | ✅ | `npm run build` (Next.js 16.5.1, Turbopack): compilado en 314 ms, TypeScript sin errores, 4 rutas estáticas. |
| Lint | ✅ | `npm run lint` (eslint): 0 avisos, 0 errores. |
| Consola | ✅ | 0 errores en `/componentes` a 1280. |
| Stack | ✅ | Next.js en vez de React + Vite, decidido por el CEO (STATUS, etapa 3). |
| Rutas por pantalla y selector de escenarios | — | Sale con los wireframes. Datos de ejemplo tipados ya existen en `src/data/`. |

## 8 · Paquete de entrega

— No aplica aún (specs, tickets, steering y Storybook se revisan antes del handoff de la etapa 4).

---

## Coherencia con `design-system.md`

Lo que dice ✅ y no se cumple en el código:

| Fila de `design-system.md` | Dice | Código |
|---|---|---|
| § 2 Área de texto | "con contador opcional" ✅ | No hay prop de contador (`Field.tsx:58-66`). |
| § 2 Selector | "✅ base" | Se ve siempre como solo lectura y pierde el error (B1). |
| § 1 Áreas táctiles | "Mínimo 44 × 44 … 8 px entre objetivos" ✅ | Botón solo ícono pequeño 40 × 44 (B3); los 8 px no tienen token en CSS. |
| § 1 Foco | "Anillo de 2 px en color principal" ✅ | Correcto en fondos claros; invisible en el aviso flotante y bajo en portería (B2). |
| § 3 Resultado de portería | "acción de 56; ocupa la pantalla en celular" ✅ | No ocupa la pantalla y la acción no es componente (B4). |

Lo que sí coincide: color, tipografía por roles, alturas de línea, números tabulares, espaciado (valores), grilla, puntos de quiebre, radios, bordes, elevación, capas (salvo `base`), movimiento, iconografía (familia y pesos), hover, botón, campo de texto, casilla y opción, interruptor, estado de pago, tabla, vacío, cargando, barra de acciones, diálogo, avisos y Deshacer.

## No verificado

- Navegación con teclado completa y lector de pantalla real (VoiceOver/NVDA): solo se midió el foco programático y el atrapado del diálogo.
- Celular real (área segura, selector nativo de iOS/Android): solo emulación de 390 px.
- 1024 y 1920 px: se midió 390, 768 y 1280.
- `scopes`, variables ligadas y componentes en Figma: no aplica aún (ruta código primero).
