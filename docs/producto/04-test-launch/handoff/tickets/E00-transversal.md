# E00 Reglas transversales

> Aplican a todas las épicas del MVP 1 y se escriben una sola vez. Los tickets de E01 a E09 las dan por hechas y no las repiten.
> Criterios de aceptación: `E00-transversal.feature`.
> Fuentes: `03-design-build/design-system.md`, `02-plan/edge-cases.md` (E1–E9, aprobado el 2026-12-12), `brief.md` y `STATUS.md` › Registro de decisiones.

Son casi todas **tareas de plataforma** (componentes y utilidades compartidas), no historias de usuario. Se implementan una vez en `@web` y, donde guardan datos, en `@backend`.

---

## CU-1.00.01 Jerarquía de botones
**Tarea** `@web`

- **Qué:** un solo botón principal por estado de pantalla, diálogo o grupo. La acción principal va primera: arriba en celular y a la izquierda desde tablet, y primera en el orden de foco.
- **Reglas:**
  - Acciones de fila: lo que navega («Ver», «Editar», «Revisar») va `ghost`. Lo que cambia algo va con borde. Lo destructivo va `ghost` en la fila y el rojo relleno (`danger`) solo en el diálogo de confirmación. *Fuente:* `STATUS.md` › 2026-12-11 (auditoría de oficio), `design-system.md` › Reglas que dejó la auditoría de oficio.
  - El botón que abre una acción destructiva desde una ficha o diálogo va `danger-outline` («Rechazar», «Revocar acceso», «Retirar»).
  - Si la acción principal no aplica, el principal pasa a ser la salida («Elegir otro mes» en Generar cuotas).
  - Botón cargando: no pierde el foco (`aria-disabled`) y anuncia «Cargando» en una región de estado.
- **Referencia de diseño:** `03-design-build/prototype/src/components/ui/Button.tsx`, `ButtonGroup.tsx`, `ActionBar.tsx`, `Dialog.tsx`. Catálogo en `/componentes`. `design-system.md` › Fichas de componentes.

## CU-1.00.02 Foco y lector de pantalla
**Tarea** `@web`

- **Reglas:**
  - Aviso que aparece por algo que pasó: `role="alert"` si es error, `role="status"` si es información o advertencia. Los avisos fijos (advertencia legal) no se anuncian al cargar. *Fuente:* `Banner.tsx`.
  - Aviso de éxito en línea con ícono de chulo y `role="status"` («Invitación enviada. El enlace vence en 7 días.»).
  - Formulario con errores: no se envía, cada error va bajo su campo con ícono y el foco va al primer campo con error. Los formularios usan `noValidate`: el error es el del sistema, no el del navegador.
  - `ActionBar` con errores: la nota pasa a «1 campo por corregir» o «N campos por corregir» y lleva al primero.
  - Diálogo: atrapa el foco, empieza en el primer campo, Esc cierra y el foco vuelve a su origen. En celular es hoja inferior.
  - Foco visible solo con teclado: anillo de 2 px separado 2 px; blanco sobre superficies oscuras.
  - Área táctil mínima de 44 × 44 px.
- **Referencia de diseño:** `components/ui/Banner.tsx`, `Field.tsx`, `ActionBar.tsx`, `Dialog.tsx`, `UndoToast.tsx`. `design-system.md` › 1. Fundamentos (Foco, Áreas táctiles).

## CU-1.00.03 Dinero en pesos colombianos
**Tarea** `@web` `@backend`

- **Reglas:**
  - Montos en pesos colombianos, sin decimales y con punto de miles: «$ 630.000». *Fuente:* `lib/format.ts` (`formatCOP`), `design-system.md` › Números.
  - El backend guarda y calcula montos en pesos enteros. Los redondeos se hacen por cuota (`Math.round`), como en `data/cuotas.ts`.
  - Cifras tabulares en montos, horas y conteos.
  - Coeficientes en porcentaje con hasta 4 decimales y coma decimal: «2,8125 %» (`formatPct`).
  - Campos de dinero con `MoneyField` («$» y puntos de miles).

## CU-1.00.04 Fechas y horas de Bogotá
**Tarea** `@web` `@backend`

- **Reglas:**
  - Toda fecha y hora se muestra en la zona `America/Bogota`, sin importar la zona del equipo. *Fuente:* `lib/fechas.ts`.
  - Formatos: fecha corta («15 dic»), con año («15 dic 2026»), hora de 24 h («14:05»), periodo («Diciembre de 2026») y duración («2 h 15 min»).
  - El backend guarda fechas ISO con zona. Los cortes de día (vencimientos, días de gracia, 7 días del enlace) se cuentan en días de Bogotá.
- *Supuesto:* la forma exacta de la fecha corta sale de `Intl` con `es-CO`. Ingeniería confirma que el navegador muestre «15 dic» como dicen los comentarios del código y las capturas.

## CU-1.00.05 Registros que no se editan ni se borran
**Historia** `@backend` `@web`

**Como** administradora **quiero** que ningún registro de operación se pueda editar ni borrar **para** tener la trazabilidad que pide la asamblea y la auditoría.

- **Reglas:**
  - La bitácora de portería es de solo lectura. Una corrección es un registro nuevo del tipo «Corrección», con el motivo, y el original se conserva. *Fuente:* F5 (M10), `porteria/bitacora/datos.ts`.
  - Un pago no se borra: se anula con motivo y queda en el historial con el monto tachado. *Fuente:* F2 › Decisión 3.
  - El historial de reglas dice quién cambió qué y cuándo, sin edición. *Fuente:* F9a.
  - Un borrador de cuotas anulado queda en el historial. *Fuente:* F2 › Correcciones.
  - Un vigilante dado de baja conserva su historial en la bitácora. *Fuente:* F9b.
- **Backend:** tablas de eventos de solo inserción. Ninguna API expone `PUT` ni `DELETE` sobre bitácora, pagos aplicados o historial de reglas (*Supuesto*).

## CU-1.00.06 Deshacer
**Tarea** `@web`

- **Reglas:**
  - El aviso flotante con «Deshacer» dura 8 s y 10 s en portería. Se pausa mientras el puntero, el foco o el dedo están encima. *Fuente:* `UndoToast.tsx`, `design-system.md` › 3. Estructura y contenido.
  - En celular aparece arriba; desde tablet, abajo a la derecha. Su región de anuncio siempre está montada.
  - Sin `onUndo` el aviso solo informa.
  - La acción se confirma en el backend al aplicarla. «Deshacer» dentro del plazo llama a la acción inversa (*Supuesto*: ingeniería decide si se aplaza el guardado o se revierte).

## CU-1.00.07 Una sola cuenta con rol
**Historia** `@backend` `@web`

**Como** usuaria de Rexi **quiero** entrar con una sola cuenta y ver solo lo que mi rol usa **para** no perderme entre funciones que no me tocan.

- **Roles del MVP 1:** administradora (acceso total; un conjunto puede tener varias desde el 2026-12-29, decisión del CEO), residente (propietario o arrendatario, que vive o no en la unidad) y portería (vigilante con correo y contraseña o con usuario y PIN). *Fuente:* `screens.md`, `edge-cases.md` E7 (fuera del MVP: permisos Ver o Editar por módulo).
- **Reglas:**
  - Un correo es una sola cuenta. Si ya existe, la unidad se agrega a esa misma cuenta, no se crea otra. *Fuente:* `design-system.md` › Ajustes de la auditoría de F6 (M01).
  - El propietario con varias unidades elige la unidad en un selector arriba.
  - La administradora con varios conjuntos ve siempre el conjunto activo en el encabezado y en cada confirmación. *Fuente:* `correcciones-plan.md` › A (UX 8).
  - El vigilante tiene un usuario por conjunto y el encabezado nombra el conjunto. *Fuente:* F9 › Casos borde.
  - Invitados y personal de servicio no tienen cuenta. *Fuente:* `brief.md`.
  - Lo que cada rol del residente puede hacer está en E06 (CU-1.06.12).
- **Avisos del MVP 1:** notificación en la app y correo. WhatsApp y SMS quedan fuera. *Fuente:* `brief.md`, decisión del CEO del 2026-12-11.

## CU-1.00.08 Estados compartidos del sistema
**Tarea** `@web`

- **Qué:** un solo texto y un solo aspecto por estado, en `components/ui/Estados.tsx`. *Fuente:* `edge-cases.md` › Patrones compartidos E1–E9.
  - **E1 Error al ejecutar** (`ErrorAccion`): «No se pudo {acción}. Tus datos siguen aquí, intenta de nuevo.» Va dentro del diálogo o sobre la barra de acciones. El diálogo no se cierra.
  - **E2 Tiempo agotado en lectura** (`TiempoAgotado`): «Tardó más de lo normal. Intenta de nuevo en un momento.» con «Reintentar».
  - **E2 Tiempo agotado en acción que no se repite** (`ResultadoIncierto`): «No sabemos si se guardó. Revisa {lista} antes de intentarlo de nuevo.» Sin reintento directo. Aplica a invitar, cambiar propietario, crear vigilante, generar y enviar cuotas, confirmar la importación.
  - **E3 Trabajo largo** (`Progreso`): «{texto}» con «n de total» y barra.
  - **E4 y E5 Sin conexión** (`SinConexion`): «Sin conexión. Datos de las 9:40.» y, si hay cola, «3 registros esperan conexión para enviarse.»
  - **E8 Recurso que no existe** (`NoExiste`): vacío con «Volver».
- **Backend:** las acciones que no se repiten aceptan una llave de idempotencia (*Supuesto*), así un reintento no duplica.

## CU-1.00.09 Fidelidad al prototipo
**Tarea** `@web`

- **Qué:** cada pantalla se construye igual a su componente del prototipo (`03-design-build/prototype/src/app/...`) y a sus estados de la barra de estados. Los textos de la interfaz se copian del código, no se reescriben.
- **Reglas:**
  - Solo tokens de `03-design-build/tokens/tokens.json` (`npm run tokens:check`). Sin la paleta, tipografía ni íconos por defecto de Tailwind.
  - Íconos Phosphor, peso regular.
  - Sin desbordamiento horizontal en 390, 768 y 1280.
  - Movimiento según `03-design-build/motion/motion-spec.md`; con «reducir movimiento» solo opacidad.
  - Capturas de referencia: `03-design-build/direccion-visual/` (`mockups-b/`, `estados/`).
  - Lo que el prototipo marca como *Supuesto* en un comentario no se toma como regla de negocio: se confirma con producto.

---

## Fuera de estos tickets
- Permisos Ver o Editar por módulo para la administradora y acciones «en nombre de» una unidad (`edge-cases.md` E7 y E10, fuera del MVP).
- Modo oscuro (fuera del MVP 1).
- Avisos por WhatsApp y SMS (después del MVP 1).
