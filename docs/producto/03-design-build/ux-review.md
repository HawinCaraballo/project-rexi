# Revisión UX: Rexi, sistema de diseño mínimo (2026-12-11)

**Alcance:** fundamentos y componentes antes de los wireframes. `03-design-build/design-system.md`, `tokens/tokens.json`, `prototype/src/app/globals.css`, `prototype/src/components/ui/*` y el catálogo `/componentes` (`page.tsx`, `Demos.tsx`). Revisado en código y en el prototipo construido (`npm run build` + `next start -p 3013`) a 390, 768 y 1280 px, con medidas tomadas del DOM (tamaños, estilos calculados, orden de foco).
**Personas y contexto:** administradora en computador (teclado y mouse, sesiones largas) y en celular; vigilante de portería con prisa, de pie, en celular o tablet, a veces sin conexión; residente en celular.
**Referencias:** Nielsen H1–H10, Laws of UX, no negociables de `hrp-ux-principles` (NN1–NN14), `ui-craft.md`, `layout-forms-tables.md`, WCAG 2.2 AA. Contraste calculado con la fórmula WCAG 2.x sobre los valores de los tokens.

## Resumen
- **31 hallazgos:** 0 de severidad 4, 4 de severidad 3, 17 de severidad 2, 10 de severidad 1.
- **Arreglar antes de los wireframes (severidad 3):**
  1. El `Select` hereda el estilo de solo lectura (`:read-only` aplica siempre a `<select>`): borde de 1,25:1 y pierde el borde rojo de error.
  2. El anillo de foco es de un solo color (azul noche) y desaparece en superficies oscuras o de color: 1,11:1 en el aviso de Deshacer y 2,40:1 en el resultado de portería.
  3. No hay acción destructiva rellena: el diálogo «Anular pago» muestra dos botones con borde y fondo blanco que pesan igual.
  4. El resultado de portería solo tiene dos estados (Autorizado o No autorizado); F5 pide además «Autorizado a pie, sin cupo» y la nota «Comunicarse con la administración».
- **Bien resuelto:** Tailwind usado solo como motor (sin colores ni radios por defecto), roles tipográficos como utilidades, hover solo con puntero (verificado en el CSS generado), tabla que pasa a tarjetas en celular sin scroll horizontal de página, diálogo como hoja inferior, todos los textos pasan AA.

## Hallazgos

Severidad: 0 no es problema, 1 cosmético, 2 menor, 3 mayor (arreglar antes de los wireframes), 4 catástrofe.

| # | Componente o fundamento | Problema | Principio | Sev. | Evidencia | Arreglo concreto | Estado |
|---|---|---|---|---|---|---|---|
| 1 | Selector (`Select`) | `controlClass` aplica `read-only:border-divider read-only:bg-surface-subtle`; en CSS `<select>` siempre coincide con `:read-only`, así que todo selector se ve como campo de solo lectura: borde #e1e6ef sobre blanco **1,25:1** (pide 3:1) y relleno 1,10:1. El variante `read-only` también gana sobre `border-danger`, así que un selector con error no se pone rojo | WCAG 1.4.11, NN12, H4, H9 | 3 | `Field.tsx:14` y `:75`. Estilo calculado en `/componentes`: `select` borde `rgb(225,230,239)`, fondo `rgb(241,244,250)`, `matches(':read-only') = true` | Limitar el estilo a los campos de texto: `[&:is(input,textarea)]:read-only:…` o una prop `readOnly` explícita que agregue la clase. Probar el selector en normal, error y deshabilitado | Resuelto |
| 2 | Foco (fundamento) | Un solo anillo `outline: 2px solid primary` para todo. Sobre el aviso de Deshacer (`bg-text` #0b1c30) mide **1,11:1**; sobre el resultado de portería verde o rojo mide **2,40:1**. Con teclado no se ve dónde está el foco en «Deshacer» | WCAG 2.4.7 y 1.4.11, NN12 | 3 | `globals.css:263-266`; `UndoToast.tsx:23-29`; `GuardResult.tsx:22` con los botones de `page.tsx:187` y `:193` | Agregar un token `--color-focus-on-dark: #ffffff` y usarlo en superficies oscuras o de color (`[data-surface=dark] :focus-visible { outline-color: … }`), o anillo doble (2 px blanco + 2 px azul noche), que pasa en cualquier fondo | Resuelto |
| 3 | Botón peligro y diálogo de confirmación | `danger` es solo borde rojo sobre blanco, igual que `secondary` con borde gris. En el diálogo «¿Anular el pago…?» no hay botón relleno: Cancelar y Anular compiten con el mismo peso | NN4, Von Restorff, H5 | 3 | `Button.tsx:13`; `Demos.tsx:76-85`; medido a 768: ambos con fondo `rgb(255,255,255)` y borde de 2 px | Agregar `danger` relleno (`bg-danger text-white`, 6,46:1) como acción principal destructiva y dejar el borde rojo como `danger-quiet` para disparar el diálogo. En el diálogo: Anular relleno y Cancelar como botón discreto (texto) | Resuelto |
| 4 | Resultado de portería (`GuardResult`) | Solo `authorized: boolean`. F5 pide «Autorizado a pie, sin cupo de visitantes, aviso al residente» (C5) y la nota discreta «Comunicarse con la administración» al residente en mora (sin montos). Hoy no hay forma de mostrar un autorizado con condición ni la nota sin inventarla en cada pantalla | H1, H4, NN6 | 3 | `GuardResult.tsx:9-16`; `02-plan/flows/F5-busqueda-porteria.md:31,60,67` | Cambiar a `result: "authorized" \| "conditional" \| "denied"` con `reason` y `note` opcionales; «conditional» en verde con una franja o línea de condición en ámbar (ícono + texto), sin convertirlo en No autorizado | Resuelto |
| 5 | Barra de acciones y pie del diálogo en celular | `flex-col-reverse`: con el DOM [Cancelar, Guardar] la principal queda **arriba** (y=732) y Cancelar abajo, en la zona del pulgar (y=784). El tab va de abajo hacia arriba: orden de foco distinto al visual | NN8, NN12, Fitts, WCAG 2.4.3 | 2 | `ActionBar.tsx:12`; `Dialog.tsx:69`; medido a 390 px | Decidir una regla: principal abajo a todo el ancho (no negociable 8) con `flex-col` y DOM [secundaria, principal]. Si se prefiere arriba, invertir el orden del DOM en vez de usar `-reverse` | Resuelto |
| 6 | Diálogo | Al abrir, el foco cae en «Cerrar» (la X) y no en el primer campo («Motivo») | H7, NN12 | 2 | Medido a 768: `document.activeElement` = botón `aria-label="Cerrar"`; `Dialog.tsx:61` | `onOpenAutoFocus` que lleve el foco al primer campo o a la acción principal; la X al final del orden de tab | Resuelto |
| 7 | Diálogo (hoja inferior) | Todo el contenido, pie incluido, hace scroll dentro de `max-h-[90dvh]`. En una hoja larga las acciones quedan fuera de vista | NN8, H1 | 2 | `Dialog.tsx:42`, `:69` | Cuerpo con `overflow-y-auto` y pie fijo dentro del panel (con área segura) | Resuelto |
| 8 | Catálogo: diálogo «Anular pago» | Los dos botones son `DialogClose`: «Anular pago» cierra aunque «Motivo» (obligatorio) esté vacío. El catálogo enseña un patrón sin validación | NN1, H9, H5 | 2 | `Demos.tsx:78-87` | Demo con validación en el mismo diálogo: error bajo «Motivo», el diálogo no cierra, el foco va al campo | Resuelto |
| 9 | Aviso con Deshacer | 8 s fijos; se pausa con mouse o foco pero no al tocar (el vigilante usa celular). Fijo a 16 px del borde sin área segura, y encima de la barra de acciones fija. `role="status"` se monta con el texto ya puesto, así que varios lectores no lo anuncian | WCAG 2.2.1 y 4.1.3, H3, NN6 | 2 | `UndoToast.tsx:13`, `:18`, `:23` | Región `aria-live` permanente en el layout y el aviso se inyecta adentro; pausa también con `onPointerDown`/`onTouchStart`; `bottom: max(16px, env(safe-area-inset-bottom))` y subirlo sobre la `ActionBar` cuando exista; duración configurable (10 s en portería) | Resuelto |
| 10 | Resultado de portería | `aria-live="assertive"` en una sección que se monta con su contenido: no se anuncia. `design-system.md` dice que «ocupa la pantalla en celular» y el componente es una tarjeta de 358 × 224. Los botones de acción son `<button>` sueltos sin el componente `Button` (sin hover, foco a 2,40:1) | WCAG 4.1.3, H4, NN6 | 2 | `GuardResult.tsx:20-22`; `page.tsx:187`, `:193`; medido a 390 px | Región viva estable en la vista de portería; prop `fullScreen` en celular; variante de botón `on-color` (blanco con texto oscuro y foco blanco) | Resuelto |
| 11 | Tabla: estado cargando | Esqueleto `surface-subtle` sobre blanco **1,10:1** y la animación lo lleva a 1,05:1: casi no se ve. Además no hay `aria-busy` ni texto «Cargando…» para lectores | H1, NN6, Doherty | 2 | `DataTable.tsx:55-65`, `:123-124` | Esqueleto en `divider` (#e1e6ef, 1,25:1) o un tono nuevo de ~1,4:1; `aria-busy="true"` en la tabla y texto oculto «Cargando unidades»; después de 1 s, texto visible | Resuelto |
| 12 | Botón: presionado | El presionado del principal (`primary-strong` vs `primary`) mide 1,24:1, y el del secundario (`primary-tint` vs blanco) 1,17:1. En táctil (sin hover) casi no hay respuesta al tocar | H1, Doherty | 2 | `Button.tsx:10-13` | Presionado más marcado (por ejemplo `scale-[0.98]` sin animación con reducir movimiento, o `primary-tint` más oscuro, de ~1,4:1) y probarlo en un teléfono | Resuelto |
| 13 | Botón: cargando | `loading` pone `disabled`: el botón pierde el foco y `aria-busy` en un botón no se anuncia. El texto «Guardando» depende de quien lo use | H1, WCAG 4.1.3 | 2 | `Button.tsx:64-65`; `Demos.tsx:132` | Usar `aria-disabled` en vez de `disabled` mientras carga (sigue enfocable y sin doble envío), prop `loadingLabel` y texto oculto en una región viva | Resuelto |
| 14 | Botón pequeño solo con ícono | Área táctil de **40 × 44** (el pseudo-elemento solo amplía en alto). Es el botón «Editar» de cada fila y de cada tarjeta en celular | NN8, Fitts, `design-system.md` (áreas táctiles 44) | 2 | Medido: 40 × 36 visible; `Button.tsx:21` (`before:-inset-y-1` sin `inset-x`) | `before:-inset-1` (los 4 lados) en `sm`, o `iconOnly` siempre de 44 | Resuelto |
| 15 | Interruptor | La etiqueta es un `<span>`: tocar el texto no cambia el interruptor; solo el control de 44 × 24 (con área de 44) | Fitts, NN8 | 2 | `Choice.tsx:47-58` | Toda la fila clicable (`<label>` que envuelve, o `onClick` en la fila) | Resuelto |
| 16 | Casillas y opciones | No hay componente de grupo con error (`fieldset` + `legend` + error del grupo); la casilla obligatoria no muestra `*`; la opción deshabilitada («Efectivo en administración») no dice por qué | H9, H1, NN12 | 2 | `Choice.tsx:9-25`; `page.tsx:153-162` | Componente `ChoiceGroup` con leyenda, ayuda y error con ícono; `*` en `Choice` cuando es `required`; ayuda obligatoria cuando la opción está deshabilitada | Resuelto |
| 17 | Estado «en validación» | El estado de pago usa ámbar (tokens: «terciario, en validación»), pero el aviso del catálogo «Tu pago está en validación» usa el tono informativo azul | H4 | 2 | `Status.tsx:17-18`; `page.tsx:205`; `tokens.json` (`tertiary.$description`) | Aviso en validación con `tone="warning"`, o definir en el diccionario de estados qué tono lleva cada uno | Resuelto |
| 18 | Selector segmentado (demo de la tabla) | `role="radiogroup"` hecho con botones: no responde a las flechas (el patrón ARIA lo exige) y cada botón es una parada de tab. Tampoco existe como componente, y los filtros de las pantallas lo van a necesitar | H4, WCAG 2.1.1, Jakob | 2 | `Demos.tsx:37-42` | Componente `Segmented` sobre Radix `ToggleGroup` (flechas, una parada de tab), seleccionado relleno y no seleccionado con borde (15,5:1 y 3,71:1) | Resuelto |
| 19 | Campo de búsqueda de portería | F5 se basa en un solo campo de búsqueda con prisa; el sistema tiene botón de 56 para portería pero el campo solo existe en 44 | NN8, Fitts, H7 | 2 | `Field.tsx:53` (`h-control-md`); `design-system.md` §2 | Tamaño `lg` (56, texto de 18) para `Field`, con ícono de búsqueda, botón de borrar y teclado adecuado (`inputMode`, `autoCapitalize="characters"` para placas) | Resuelto |
| 20 | Señales premium (ui-craft §10) | El sistema pasa §9 pero aún no tiene ninguna señal de §10: el componente firma está «a definir en mockups». Hoy queda correcto pero plano | NN13, ui-craft §10 | 2 | `design-system.md` §4 | Decidir antes de los mockups: candidato natural, el resultado de portería (hallazgo 4) como componente firma, y para la administradora una cifra de cartera con escala dramática (`type-display`) | Resuelto |
| 21 | Tooltip de estado | Los estados con color («En mora», «En validación») no explican qué significan ni qué hacer; está pendiente para F2 | layout §4b, H10, H2 | 2 | `Status.tsx`; `design-system.md` §2 («pendiente, sale con F2») | Construirlo con Radix Tooltip/Popover (mouse, foco y toque; Esc cierra) y un diccionario único de estados antes de los wireframes de F2 | Resuelto |
| 22 | Campo: ayuda y error | Cuando hay error, la ayuda desaparece (`error ?? help`): «Escríbela sin guiones» se pierde justo cuando hace falta | H6, H9 | 1 | `Field.tsx:19` | Mostrar el error y, debajo, la ayuda; o un error que incluya el formato esperado | Resuelto |
| 23 | Campo: placeholder | El placeholder se usa como instrucción («Como aparece en el documento») y se borra al escribir | H6, patrones (formularios) | 1 | `page.tsx:143` | Pasarlo a `help`; el placeholder solo para ejemplos («Ej.: …») | Resuelto |
| 24 | Diálogo sin descripción | Si no hay descripción, el diálogo usa el título como descripción oculta: el lector lo lee dos veces | WCAG 4.1.2 | 1 | `Dialog.tsx:57-58` | Sin descripción, pasar `aria-describedby={undefined}` al `Content` | Resuelto |
| 25 | Hoja inferior | La agarradera sugiere que se puede arrastrar para cerrar, pero no hay gesto | H4, Jakob | 1 | `Dialog.tsx:51` | Quitarla o implementar arrastrar para cerrar (vaul o similar) | Resuelto |
| 26 | Botón solo con ícono | `px-0` pierde frente a `px-3`/`px-4` en el CSS generado: los botones solo con ícono no son cuadrados (40 × 36 y 56 × 44) | ui-craft §8 | 1 | Medido en `/componentes`; `Button.tsx:21-22`, `:72` | Definir el relleno por tamaño según `iconOnly` en vez de sobrescribirlo (`size-control-sm`, `size-control-md`) | Resuelto |
| 27 | Números pares | `--radius-full: 9999px` (regla de la casa: pill = 1000); `mt-px` (1 px) en el ícono del aviso; tokens `line-height.tight 1.2` y `normal 1.5` sin unidad, que dan alturas impares o con decimales (16 × 1,2 = 19,2) | ui-craft §0 | 1 | `globals.css:93`; `Banner.tsx:18`; `tokens.json` (`font.line-height`) | `1000px`; `mt-0.5` (2 px) o centrar con la altura de línea; quitar los factores sin unidad y dejar solo `lineHeight` por tamaño | Resuelto |
| 28 | Tipografía por roles | El botón grande usa `text-md font-semibold` y el estado `text-xs`/`text-sm` en vez de roles. El token `bold` dice «solo cifras grandes», pero `display` y `title-1` usan 700. En la página conviven 4 pesos (400, 500, 600, 700; ui-craft §5 pide máximo 3) | ui-craft §5 y §11, H4 | 1 | `Button.tsx:23`; `Status.tsx:16-19`; `globals.css:150,160`; medido: pesos únicos en `main` = 400, 500, 600, 700 | Agregar un rol `type-button-lg` y `type-status`; decidir títulos en 600 y 700 solo para cifras, o actualizar la descripción del token | Resuelto |
| 29 | Tabla de datos | En celular toma los 4 primeros datos (la regla: los 3 primeros y el último); la primera columna fija no tiene borde ni sombra al desplazar; aún no hay fila clicable (hover, foco, chevrón), orden ni paginación | layout §4 | 1 | `DataTable.tsx:31`, `:43`, `:70` | `[...d.slice(0,3), d.at(-1)]`; borde derecho de 2 px en la columna fija cuando hay scroll; props `onRowClick` y `pagination` al construir F2 | Resuelto |
| 30 | Barra de acciones | La nota «2 campos por completar» es texto: no lleva al primer campo pendiente | layout §3, H9 | 1 | `page.tsx:215`; `ActionBar.tsx:11` | Que la nota sea un botón de texto que enfoca el primer error | Resuelto |
| 31 | Aviso en línea | `role="status"`/`"alert"` también en avisos estáticos (por ejemplo, la advertencia legal): los lectores los anuncian sin que haya pasado nada | WCAG 4.1.3, H8 | 1 | `Banner.tsx:17` | Prop `live` (por defecto apagada); solo los avisos que aparecen después de una acción llevan rol vivo | Resuelto |

## Resultado (2026-12-12)

Los 31 hallazgos quedaron resueltos: 14 antes de los wireframes y los mockups, y 17 en la revisión de preparación del 2026-12-12 (`handoff-readiness.md` › Corrida 2026-12-12, lotes A y C). Tres se resolvieron distinto al arreglo propuesto:

| # | Cómo quedó |
|---|---|
| 3 | Destructiva rellena solo en el diálogo; en la fila va en `ghost` y en la ficha abre con borde rojo (`design-system.md` › Reglas de la auditoría de oficio) |
| 4 | Tercer resultado «Autorizado a pie» en ámbar completo, en lugar de verde con franja ámbar |
| 5 | La principal va primera en el DOM: arriba en celular y a la izquierda del grupo desde tablet (orden de Fluent), para que el tab siga la vista |
| 10 | El resultado lleva un `role="alert"` con su texto, que se anuncia al entrar al DOM; la sección ya no es región viva |
| 19 | Botón para borrar dentro del campo (`Field onClear`); la lupa se queda en el botón Buscar |
| 25 | Se quitó la agarradera: la hoja no se arrastra, cierra con la X, Esc o tocando fuera |
| 29 | Orden por encabezado (`sortValue`, `ordenar()`), fila que lleva al detalle (`rowHref`, el botón «Ver» se queda para el teclado) y borde en la columna fija al desplazar. El «3 primeros + último» no aplica: el `slice(0, 4)` es el máximo de datos en la tarjeta de celular |

## Contraste medido (WCAG 2.x, valores de los tokens)

| Par | Uso | Razón | Pide | Resultado |
|---|---|---|---|---|
| `text` #0b1c30 / `surface` #ffffff | Texto principal | 17,17:1 | 4,5 | ✅ |
| `text` / `canvas` #f8f9ff | Texto sobre el lienzo | 16,34:1 | 4,5 | ✅ |
| `text-secondary` #43474d / blanco | Descripciones | 9,35:1 | 4,5 | ✅ |
| `text-secondary` / `surface-subtle` #f1f4fa | Encabezado de tabla (12 px) | 8,48:1 | 4,5 | ✅ |
| `text-tertiary` #5f6670 / blanco | Ayudas, notas y placeholder (12–16 px) | 5,80:1 | 4,5 | ✅ |
| `text-tertiary` / `surface-subtle` | Texto en campos deshabilitados o de solo lectura | 5,26:1 | 4,5 | ✅ |
| `on-primary` #ffffff / `primary` #0a2540 | Botón principal | 15,54:1 | 4,5 | ✅ |
| `primary` / blanco | Botón secundario y discreto, enlaces | 15,54:1 | 4,5 | ✅ |
| `primary` / `primary-tint` #e5eeff | Aviso informativo | 13,32:1 | 4,5 | ✅ |
| blanco / `secondary` #006c49 | Resultado Autorizado | 6,48:1 | 4,5 | ✅ |
| blanco / `danger` #ba1a1a | Resultado No autorizado | 6,46:1 | 4,5 | ✅ |
| `danger` / blanco | Texto y borde de error, `*`, botón peligro | 6,46:1 | 4,5 / 3 | ✅ |
| `on-danger-tint` #93000a / `danger-tint` #ffe5e2 | Etiqueta «En mora», aviso de error | 7,82:1 | 4,5 | ✅ |
| `on-tertiary-tint` #613f1c / `tertiary-tint` #ffe9d6 | Etiqueta «En validación», aviso de advertencia | 8,00:1 | 4,5 | ✅ |
| `on-secondary-tint` #005236 / `secondary-tint` #dff5ea | Resultado positivo suave | 8,14:1 | 4,5 | ✅ |
| `tertiary` #8a5a2b / blanco | Ámbar como texto | 5,87:1 | 4,5 | ✅ |
| blanco / `text` #0b1c30 | Aviso de Deshacer | 17,17:1 | 4,5 | ✅ |
| `border-control` #7d8594 / blanco | Borde de campos, secundario, interruptor apagado | 3,71:1 | 3 | ✅ |
| `border-control` / `surface-subtle` | Borde de campo sobre zona agrupada | 3,37:1 | 3 | ✅ (justo) |
| blanco (perilla) / `border-control` | Interruptor apagado | 3,71:1 | 3 | ✅ |
| `primary` / blanco | Interruptor encendido, opción elegida, botón seleccionado | 15,54:1 | 3 | ✅ |
| Borde nativo de casilla y opción (Chrome #767676) / blanco | Casilla sin marcar | 4,54:1 | 3 | ✅ en Chrome (ver *No verificado*) |
| `divider` #e1e6ef / blanco | Borde del **selector** y de campos de solo lectura | **1,25:1** | 3 | ❌ selector (hallazgo 1); solo lectura aceptable si no se edita |
| `surface-subtle` / blanco | Relleno de solo lectura; hover del secundario | 1,10:1 | n/a | Solo apoyo |
| Esqueleto `surface-subtle` / blanco | Cargando | **1,10:1** (1,05:1 al pulsar) | n/a | ⚠️ Casi invisible (hallazgo 11) |
| `primary-strong` / `primary` | Presionado del principal | 1,24:1 | n/a | ⚠️ Poca respuesta (hallazgo 12) |
| `primary-tint` / blanco | Presionado del secundario | 1,17:1 | n/a | ⚠️ Poca respuesta (hallazgo 12) |
| Foco `primary` / blanco o lienzo | Anillo sobre superficies claras | 15,54:1 | 3 | ✅ |
| Foco `primary` / `text` #0b1c30 | Anillo en el aviso de Deshacer | **1,11:1** | 3 | ❌ (hallazgo 2) |
| Foco `primary` / `secondary` o `danger` | Anillo en el resultado de portería | **2,40:1** | 3 | ❌ (hallazgo 2) |
| Botón principal deshabilitado (50 %) | Deshabilitado | 3,18:1 | Exento | — |

Las razones que dicen las descripciones de `tokens.json` (16,3; 8,9; 5,8; 6,5; 3,7) coinciden con las medidas sobre el lienzo.

## Tamaños medidos (áreas táctiles)

| Control | Visible | Área táctil | Resultado |
|---|---|---|---|
| Botón mediano | alto 44 | 44 | ✅ |
| Botón grande (portería) | alto 56 | 56 | ✅ |
| Botón pequeño con texto | alto 36 | alto 44 (pseudo-elemento) | ✅ |
| Botón pequeño solo con ícono («Editar») | 40 × 36 | 40 × 44 | ⚠️ ancho < 44 (hallazgo 14) |
| Interruptor | 44 × 24 | 64 × 44 | ✅ |
| Casilla y opción (fila) | 20 × 20 | fila de 44 | ✅ |
| Cerrar del diálogo | 44 × 44 | 44 × 44 | ✅ |
| Deshacer | alto 44 | 44 | ✅ |

## Responsive verificado
- **390 px:** sin scroll horizontal de página (ancho del documento 390); tabla en tarjetas de fila con identificador y estado arriba; barra de acciones fija abajo (alto 156, el `main` deja 192 abajo); títulos un paso más pequeños (`title-1` 24, `display` 32).
- **768 px:** tabla visible con 701 px dentro de su caja, sin desbordar; diálogo centrado de 480; barra de acciones estática a la derecha.
- **1280 px:** tabla de 6 columnas que llena el ancho (1197 px), sin hueco a la derecha; sin scroll horizontal.

## Señales premium (ui-craft §10)
Todavía no hay pantallas clave; se deja la señal prevista por componente para que los mockups la tomen.

| Pieza | Señal prevista | Estado |
|---|---|---|
| Resultado de portería | Componente firma (color + ícono + palabra a 40 px, acción de 56) | Candidato; falta el estado con condición (hallazgo 4) |
| Resumen de cartera (administradora) | Escala tipográfica dramática con `type-display` para la cifra | Sin construir |
| Decisiones secundarias en celular | Hoja inferior (`Dialog`) | ✅ existe |
| Registrar entrada o pago | Microinteracción breve que respeta reducir movimiento | Sin definir (hallazgo 12) |

## Lo que está bien (no perder en los arreglos)
- **Tailwind solo como motor:** `@theme` apaga colores, fuentes, tamaños, radios, sombras, curvas, puntos de quiebre y animaciones por defecto (`globals.css:9-21`). Ningún `slate` ni `rounded-2xl` puede colarse.
- **Roles tipográficos** como utilidades propias (`type-display` … `type-caption`) que bajan un paso en celular; Manrope en títulos e Inter en texto cargadas con `next/font`.
- **Hover solo con puntero:** verificado en el CSS generado (`@media (hover:hover)`), con `active:` para el táctil.
- **Reducir movimiento** global (`globals.css:268-276`) y movimiento con 3 duraciones y curvas con nombre.
- **Paleta mínima y estados con sentido:** lo normal («Pagado», «Pendiente») como texto; solo «En mora» y «En validación» llevan etiqueta, nunca solo color.
- **Campos accesibles:** etiqueta visible con `htmlFor`, `aria-invalid` y `aria-describedby`, error con ícono y texto debajo del campo, valor conservado.
- **Diálogo con Radix:** foco atrapado, Esc cierra y el foco vuelve al botón; hoja inferior en celular con área segura.
- **Tabla:** encabezado con `caption` oculto, `scope="col"`, cifras a la derecha con `tabular-nums`, nada cortado (`whitespace-nowrap` + scroll horizontal), vacío y cargando dentro de la misma caja, tarjetas de fila en celular.
- **Superficies:** una sola separación por caja (tarjeta y tabla con borde porque el blanco sobre el lienzo da 1,05:1; avisos solo con relleno; sombra de 2 capas teñida solo en lo que flota).
- **Todos los pares de texto pasan AA** y el borde de control pasa 3:1 sobre blanco, lienzo y zona agrupada.
- **Íconos Phosphor** de un solo peso, con `aria-hidden` y nombre accesible en los botones solo con ícono.

## No verificado
- **Capturas visuales:** el panel del navegador estaba oculto y no generaba imágenes; la revisión visual se hizo con estilos calculados, tamaños y orden del DOM, no con capturas.
- **Lectores de pantalla reales** (VoiceOver en iOS y macOS, TalkBack): los problemas de anuncio (hallazgos 9, 10, 13 y 31) salen del código, no de una prueba.
- **Safari y iOS:** contraste del borde nativo de casillas y opciones con `accent-color` (medido solo en Chrome: 4,54:1); comportamiento de `env(safe-area-inset-bottom)` en un equipo real.
- **1024 y 1920 px**, texto al 200 % y la emulación real de «reducir movimiento» (solo se revisó la regla CSS).
- **Figma:** no hay archivo de componentes para comparar; la fuente es el código.
- **Estados aún no construidos:** tooltip de estado, selector con buscador, fechas, carga de archivos, pestañas, paginación y navegación (`design-system.md` §4).

## Fuera de alcance a propósito
- Pantallas y flujos (no hay wireframes todavía).
- Modo oscuro (fuera del MVP 1 por decisión del 2026-12-11).
- Elección de tipografía y paleta: aprobadas por el CEO el 2026-12-11; no se reabre la elección de Inter aunque ui-craft §9 la marque como señal genérica, porque va en par con Manrope.
