# Rexi, sistema de diseño · Registro de cambios

Historia del sistema, en orden de fechas: qué se decidió, cuándo y por qué. **No es la referencia.** Las reglas vigentes están en `design-system.md`; si algo de aquí lo contradice, manda la referencia.

Cómo se lleva desde el 2026-12-12:
- Cada cambio de regla se anota aquí, con fecha, decisión y PR, y se actualiza la regla en `design-system.md`.
- Una regla reemplazada se borra de la referencia y queda solo aquí.

| Fecha | Cambio | PR |
|---|---|---|
| 2026-12-12 | Revisiones automáticas (`npm run check`) y arreglo del build de `/componentes` (punto 12) | #36 |
| 2026-12-12 | Guía de contenido (`contenido.md`), tokens de gráficas, aviso flotante general y hoja lateral, letra en `rem`, revisiones de texto al 200 % y de alto contraste, guion de lector de pantalla y esta separación entre referencia y registro (puntos 11, 13 a 16) | Lote 2 |

---

Lo que sigue es el documento tal como estaba hasta el 2026-12-12, cuando hacía de referencia y de registro a la vez.

## Texto original

Base mínima que debe existir **antes de los wireframes**. Lo que crece con el producto se agrega después, sobre estas mismas reglas.
Fuente de valores: `tokens/tokens.json`; en código, `prototype/src/app/globals.css`. Catálogo vivo: `/componentes` y `/componentes/vista` en el prototipo.

## Cómo se definió (para que sea robusto, no inventado)

1. **Estándares de referencia** como lista de lo que un sistema mínimo debe cubrir. No se copian sus valores; se usan para no dejar huecos:
   - Material Design 3 (m3.material.io): fundamentos, movimiento, estados.
   - Apple Human Interface Guidelines (developer.apple.com/design/human-interface-guidelines): áreas táctiles, hojas inferiores.
   - Fluent 2 de Microsoft (fluent2.microsoft.design): tamaños de control y densidad.
   - IBM Carbon (carbondesignsystem.com) y Shopify Polaris (polaris.shopify.com): tablas de datos y formularios de backoffice.
   - GOV.UK Design System (design-system.service.gov.uk): formularios, errores y accesibilidad.
   - WCAG 2.2 AA (w3.org/TR/WCAG22): contraste, foco visible y tamaño de objetivo.
2. **Reglas de la casa** (`hrp-ux-principles`, `ui-craft.md` y `layout-forms-tables.md`): solo números pares, una superficie por caja, tablas que pasan a tarjetas en celular, escala de espacios fija.
3. **Revisión automática** antes del gate: subagentes `hrp-ux-auditor` (heurísticas y WCAG) y `hrp-handoff-checker` (tokens, estados de cada componente y responsive).

## 1. Fundamentos

| Fundamento | Decisión | Estado |
|---|---|---|
| Color | Principal azul noche, secundario esmeralda, terciario ámbar solo para advertencias, rojo solo para errores, neutros teñidos | ✅ |
| Tipografía | Manrope en títulos e Inter en texto. Roles: display, título 1–3, cuerpo, cuerpo pequeño, etiqueta, nota. Los títulos bajan un paso en celular | ✅ |
| Alturas de línea | Pares y en cuadrícula de 4: 12/16, 14/20, 16/24, 18/28, 20/28, 24/32, 32/40, 40/48 | ✅ |
| Números | Tabulares en montos, horas y tablas. Pesos colombianos sin decimales (`$ 960.000`) | ✅ |
| Espaciado | Base de 4 px, solo pares. Nombres por relación: etiqueta → control 8, ayuda 8, entre campos 24, entre secciones 24, márgenes de página 16 / 24 / 32 | ✅ |
| Grilla y columnas | Celular de 4 columnas (margen 16, medianil 16); tablet de 8 (margen 24, medianil 24); escritorio de 12 (margen 32, medianil 24), ancho máximo 1280 | ✅ |
| Puntos de quiebre | Celular < 768, tablet 768–1279, escritorio ≥ 1280. Se revisa en 390, 768, 1024, 1280 y 1920 | ✅ |
| Radios | 4 / 8 / 12 y redondo completo. Radio interno = radio externo − padding | ✅ |
| Bordes | 2 px (regla de pares) | ✅ |
| Elevación | Una sola sombra de 2 capas, teñida, solo para lo que flota (hoja, diálogo, aviso flotante, barra fija) | ✅ |
| Capas (z-index) | base, barra fija, superposición, diálogo, aviso flotante | ✅ |
| Movimiento | Rápido 120 ms (botones y controles), medio 200 ms (menús y avisos), lento 300 ms (hojas y diálogos). Curvas estándar, de entrada y de salida. Con "reducir movimiento" no hay desplazamientos, solo cambios de opacidad de 120 ms. Énfasis de 400 ms solo para momentos clave. Detalle en `motion/motion-spec.md`; piezas en `Movimiento.tsx` (`Chulo`, `CifraQueCambia`, `useSalida`) y `Vibrar.tsx` | ✅ |
| Iconografía | Phosphor, peso *regular*; *fill* solo para el estado activo o el resultado de portería. Tamaños 16 / 20 / 24 / 32 / 40. Siempre con texto o con nombre accesible | ✅ |
| Áreas táctiles | Mínimo 44 × 44 px aunque el control se vea más pequeño (Apple 44 pt, WCAG 2.5.5); 8 px entre objetivos | ✅ |
| Foco | Anillo de 2 px en color principal, separado 2 px, visible solo con teclado (`:focus-visible`). Sobre superficies oscuras o de color (`data-surface="dark"`) el anillo es blanco (`--color-focus-inverse`), para pasar 3:1 | ✅ |
| Hover | Solo en dispositivos con puntero (en táctil no queda pegado) | ✅ |

## 2. Controles y sus estados

Cada control tiene: normal, hover (solo puntero), foco, presionado, deshabilitado y, si aplica, cargando, error y solo lectura.

| Componente | Variantes y tamaños | Responsive | Estado |
|---|---|---|---|
| Botón | Principal, secundario, discreto, peligro relleno (confirma una acción destructiva, pesa más que Cancelar), peligro con borde (abre la confirmación), inverso (sobre fondos de color) e inverso discreto (acción secundaria sobre fondos de color, texto blanco subrayado). `ButtonLink` usa las mismas variantes cuando la acción navega a otra pantalla. Pequeño 36 (área táctil de 44 × 44, también solo ícono), mediano 44, grande 56 (portería). Con ícono, solo ícono (con nombre accesible) y cargando | `block`: a todo el ancho en celular, ancho natural desde tablet; `full`: a todo el ancho siempre | ✅ |
| Campo de texto | Etiqueta arriba, `*` si es obligatorio, ayuda y error debajo con ícono. Estados: normal, hover, foco, error, deshabilitado y solo lectura. Tamaño grande de 56 con texto de 18 para buscar en portería (`fieldSize="lg"`) | A todo el ancho de su columna | ✅ |
| Área de texto | Igual que el campo de texto, con contador opcional (`maxLength`), anunciado a lectores de pantalla | ✅ | ✅ |
| Selector | Nativo (en celular abre el selector del sistema). El solo lectura nunca se aplica por `:read-only`, que todo `<select>` cumple | ✅ | ✅ |
| Selector con buscador (`Combobox`) | Para más de 10 opciones (unidades, residentes). Se escribe para filtrar; flechas, Enter y Esc (patrón ARIA combobox). La lista se abre debajo, con el elegido marcado | A todo el ancho de su columna | ✅ |
| Selector segmentado (`Segmented`) | Filtros cortos, solo etiqueta y sin contadores. Una sola parada de tab y flechas para cambiar. Seleccionado con relleno, no seleccionado con borde | En celular ocupa el ancho y cada opción toma el ancho de su texto | ✅ |
| Carga de archivo (`FileField`) | Zona punteada de 2 px; en celular abre cámara o galería. Muestra el nombre del archivo y se puede quitar. Error con ícono debajo | ✅ | ✅ |
| Casilla y opción única | Fila de 44 de alto, 8 entre opciones, ayuda alineada con el texto | ✅ | ✅ |
| Interruptor | Para reglas que se activan al instante (A8). Tocar el texto también lo cambia. Si tiene efecto legal, lleva aviso debajo | ✅ | ✅ |
| Estado de pago | Lo normal como texto; "En validación" y "En mora" como etiqueta. `StatusTip` explica qué significa cada estado al pasar el mouse, enfocar o tocar; Esc lo cierra. El texto sale de un diccionario único (`statusHelp`) | ✅ | ✅ |

## 3. Estructura y contenido

| Componente | Comportamiento | Estado |
|---|---|---|
| Tabla de datos | Encabezado suave, cifras a la derecha, nada cortado; scroll horizontal con primera columna fija en tablet. **En celular pasa a tarjetas de fila**: identificador y estado arriba, máximo 4 datos abajo | ✅ |
| Vacío dentro de la tabla | El encabezado se queda y el mensaje vacío va dentro de la caja | ✅ |
| Cargando | Esqueleto con la forma del contenido, en color divisor para que se vea, sin animación con "reducir movimiento" | ✅ |
| Barra de acciones | En celular, fija abajo, a todo el ancho, respetando el área segura y reservando su espacio; en tablet y escritorio, alineada a la derecha al final del formulario, con la principal primera a la izquierda del grupo. La acción principal se pasa primero: arriba en celular, a la derecha desde tablet, y primera en el orden de foco | ✅ |
| Diálogo | Centrado en tablet y escritorio (máximo 480); **hoja inferior en celular**. Foco atrapado y con foco inicial en el primer campo (Cerrar va al final), Esc cierra y el foco vuelve a su origen (Radix). Acción principal primero, como en la barra de acciones | ✅ |
| Aviso en línea | Información, advertencia y error, con ícono y texto (nunca solo color) | ✅ |
| Aviso flotante con Deshacer | 8 s (10 s en portería), se pausa mientras el puntero, el foco o el dedo están encima; región de anuncio siempre montada. En celular aparece arriba para no tapar la barra de acciones; desde tablet, abajo a la derecha | ✅ |
| Indicador de pasos (`Steps`) | Número o chulo y nombre. En celular solo se lee el nombre del paso actual. Usado en generar y enviar cuotas | ✅ |
| Resultado de portería | Tres resultados: Autorizado (verde), Autorizado a pie (ámbar, sin cupo de parqueadero) y No autorizado (rojo). Color, ícono y palabra, nota de qué hacer y acción inversa de 56 (`Button variant="inverse" size="lg" full`); `fullscreen` ocupa la pantalla en celular | ✅ |

## 4. Crece con los wireframes (no bloquea)

Pestañas, filtros en el encabezado de columna, menú de acciones por fila, selector de rango de fechas, navegación (barra lateral, menú inferior), migas de pan, componente firma de Rexi: el resultado de portería (`GuardResult`), con color a pantalla completa, ícono que entra con `result-in` y vibración (ui-craft §10).

Ya salieron con los wireframes (2026-12-11): selector con buscador, selector segmentado, carga de archivo, explicación del estado e indicador de pasos.

## 5. Pendiente de validar

- Navegación de portería en tablet fija de pared vs. celular del vigilante: *Dato pendiente* (F9).
- Modo oscuro: fuera del MVP 1 (decisión del 2026-12-11).

## Revisión del sistema (2026-12-11)

Se pasó por la auditoría de UX (`ux-review.md`) y la revisión de entrega (`handoff-readiness.md`). Quedaron corregidos los 5 bloqueantes y los 4 hallazgos de severidad 3: selector siempre en solo lectura, foco invisible en fondos oscuros, área táctil del botón pequeño solo ícono, botón destructivo sin relleno, resultado de portería con solo dos estados y nombres de tokens sin equivalencia en código (ahora `tokens.json` tiene primitivos, alias y `codeSyntax.web` en cada token). También se corrigieron varios de severidad 2: orden de foco de las acciones, foco inicial del diálogo, aviso flotante en celular, esqueleto casi invisible, contador del área de texto, campo grande para portería y valores impares. Los de severidad 1 y 2 restantes quedan en los informes y se resuelven con los wireframes.

## Wireframes en código (2026-12-11)

F2, F5 y F4 en el prototipo, con el índice en `/`. Cada pantalla tiene arriba una barra punteada del prototipo para ver sus estados (cargando, vacío, error y los casos del flujo); esa barra no es parte del producto.

- **F2:** `/administradora/cuotas/generar`, `/administradora/cuotas/comprobantes`, `/administradora/cuotas/estado-de-cuenta` y `/residente/mi-cuenta`.
- **F5:** `/porteria` y `/porteria/adentro`.
- **F4:** `/residente/visitantes`, `/residente/visitantes/nuevo` y `/residente/visitantes/[id]`.

Pendientes de los informes que quedaron resueltos al construirlos:
- Explicación de los estados de pago (hallazgo 21 de `ux-review.md`) con `StatusTip`.
- Selector con buscador (`Combobox`) y selector segmentado accesible (hallazgo 18).
- Validación dentro del diálogo: el diálogo no se cierra, muestra el error bajo el campo y lleva el foco ahí (hallazgo 8). Los formularios usan `noValidate` para que el error sea el del sistema y no el del navegador.
- Aviso «en validación» en ámbar, igual que su estado (hallazgo 17).
- La tabla de datos ya no desborda la página en tablet: la caja con desplazamiento lateral contiene los elementos posicionados.

Supuestos del prototipo: «Mis visitantes» muestra todas las visitas de ejemplo como si fueran de una sola unidad; el QR es una cuadrícula de muestra, no un QR real; el enlace para compartir usa un dominio de ejemplo.

### Ajustes de la auditoría sin decisión de diseño (2026-12-11)

- `FieldNote`: ayuda o error bajo un campo o un grupo de opciones. El error siempre lleva ícono. Lo usan `Field`, `Combobox`, `FileField` y los grupos de opciones (medio de pago, días de la visita).
- `Combobox`: al salir del campo elige la opción si lo escrito coincide con una sola; si no coincide, conserva el texto y muestra «Elige una opción de la lista». «Sin resultados» queda fuera de la lista y se anuncia en una región viva.
- `FileField`: entrega el archivo (`File`), no solo el nombre, y el campo nativo sigue montado con su `name` para enviarse con el formulario. Al quitar el archivo, el foco vuelve a la zona de carga.
- Registrar visitante: el día no puede ser anterior a hoy ni la hora de llegada anterior a la actual. En la visita frecuente se aceptan franjas que cruzan la medianoche (19:00 a 07:00); la hora de fin solo tiene que ser distinta de la de inicio.
- Tokens nuevos en `globals.css`: anchos máximos `max-w-content` (1280), `max-w-index` (960), `max-w-porteria` (720), `max-w-residente` y `max-w-reading` (640). También `tracking-code` (4 px, solo para códigos que se dictan). Se apagaron los valores por defecto de Tailwind para anchos y espaciado de letras. El ancho de página no se llama `page` porque choca con el margen `px-page`.
- Los íconos de confirmación dentro del contenido van en peso normal; el relleno queda para el estado activo y el resultado de portería.

### Decisiones aprobadas con la puerta de los wireframes (2026-12-11)

- **Pie fijo en los diálogos:** `Dialog` desplaza el contenido y deja `footer` fijo abajo, con una línea divisoria de 2 px. En los diálogos con formulario, el botón de enviar del pie usa `type="submit"` y `form` con el id del formulario. Ya lo usan ajustar cuota, revisar comprobante, registrar pago, anular pago, subir comprobante y extender visita.
- **Extender una visita vencida (F4 P9):** en el QR de una visita de una vez vencida, «Extender visita» permite elegir una hora nueva: más 1, 2, 4 u 8 horas, con un tope de 24 horas desde la entrada, o desde el inicio si aún no ha entrado. Se sigue usando el mismo QR. Si ya cumplió las 24 horas, la única opción es «Registrar de nuevo».
- **Recibo por pago:** cada pago aplicado tiene «Recibo» en su fila, con número, unidad, propietario, fecha, medio, referencia, cuota a la que se aplicó y monto. Desde ahí se descarga en PDF o se reenvía al residente.
- **Mes ya generado:** solo se generan las cuotas de las unidades que faltan, por ejemplo una unidad creada a mitad de mes, y el botón dice cuántas: «Generar 1 cuota». Si no falta ninguna, el principal es «Elegir otro mes» y la otra opción es «Ver estado de cuenta». En el prototipo se ve con el escenario «Unidad nueva en diciembre». *Supuesto:* la unidad nueva paga la cuota completa del mes; el prorrateo queda por definir.

## Wireframes de F1 (2026-12-11)

- **Pantallas:** `/administradora/conjuntos` (Mis conjuntos), `/administradora/conjuntos/nuevo` (Crear conjunto), `/administradora/estructura` (torres y unidades), `/administradora/estructura/importar` (importación en cuatro pasos) y `/administradora/estructura/unidad` (agregar o editar una unidad).
- **Componente nuevo `Pagination`:** va debajo de las tablas que crecen, fuera de su caja. Dice qué filas se ven («1 a 20 de 40») y tiene dos botones de 44 px. Si todo cabe en una página, no se muestra. `pagina()` corta las filas de la página.
- **`formatPct`:** muestra los coeficientes con hasta 4 decimales («2,8125 %»).
- **Importación:**
  - Nada se importa hasta confirmar.
  - La vista previa separa las unidades nuevas, las que se actualizan y las filas con error, y muestra cómo se interpretó cada coeficiente («Leído de 0,028125»).
  - Si hay errores, el botón principal es «Importar N válidas».
  - Si la suma de coeficientes queda fuera de 99,99 a 100,01 %, se puede importar, pero se avisa que no se podrán generar cuotas.
  - Las unidades que no vienen en el archivo no se borran.
  - Una vista previa sin confirmar se puede retomar.
- **Unidad manual:** al editar, la torre y el número no se pueden cambiar porque son la llave para volver a importar. Se avisa si la unidad ya existe y si hay más parqueaderos escritos que asignados.
- **Presupuesto anual:** se pide al crear el conjunto y se corrige en «Datos del conjunto» (`/administradora/conjuntos/datos`), con un enlace desde Estructura. La plantilla lo trae en la hoja «Conjunto». Cuando F2 bloquea la generación de cuotas, ahora lleva a la estructura y a la importación, no al índice.
- **Coeficiente en la unidad manual:** se escribe en porcentaje. Un número menor que 1 sin «%» es ambiguo (0,5 puede ser 0,5 % o 50 %), así que se pide escribir el «%». Debajo del campo se muestra cómo se guardará. El parqueadero y el depósito tienen su propio coeficiente opcional.
- **`FileField` con `cta`:** el texto de la zona de carga dice qué archivo se espera, por ejemplo «Elegir archivo de Excel o CSV». Si el archivo no se puede leer, el error va en el mismo campo y el archivo sigue visible.
- **Excepción documentada:** los dos botones de la paginación son iguales (con borde) porque son un par simétrico de navegación, no acciones con distinta prioridad.
- **Supuestos del prototipo:**
  - Los otros dos conjuntos de Mis conjuntos son inventados.
  - Los archivos de la importación salen de las 40 unidades de ejemplo.
  - «Revisar las reglas» e «Invitar residentes» llevan al índice hasta que existan A8 y F6.

## Wireframes de F6 (2026-12-11)

- **Pantallas de la administradora:**
  - `/administradora/residentes`: directorio con búsqueda por nombre, unidad o documento, filtro por estado de la cuenta y paginación.
  - `/administradora/residentes/nuevo`: nuevo propietario con una o varias unidades.
  - `/administradora/residentes/ficha`: ficha del residente con los estados de la cuenta.
  - `/administradora/residentes/cambiar-propietario`: cambio de propietario cuando se vende la unidad.
- **Pantallas del residente:**
  - `/residente/activar`: activar la cuenta. Sin sesión, con la superficie «acceso», que no tiene navegación.
  - `/residente/ingresar`: ingresar y recuperar la contraseña.
  - `/residente/inicio`: inicio con primeros pasos.
  - `/residente/hogar`: núcleo familiar y arrendatario.
  - `/residente/hogar/arrendatario`: invitar arrendatario.
- **Estados de la cuenta:** activo, invitado, enlace vencido, sin cuenta y retirado. La ficha dice el hecho con su fecha («Invitación enviada el 1 dic. El enlace venció el 8 dic sin activarse»).
- **Acciones de la ficha:**
  - El primario depende del estado: reenviar, enviar un enlace nuevo o invitar por correo.
  - Corregir el correo reenvía la invitación, y el enlace anterior deja de servir.
  - Revocar a un arrendatario usa `danger-outline` y abre una confirmación `danger` que dice lo que se cierra.
- **Cambio de propietario:** se revisa en una confirmación `danger` que nombra:
  - la unidad y la fecha de la venta;
  - lo que se cierra del vendedor y de su arrendatario;
  - las unidades que el vendedor conserva;
  - que el saldo y el historial quedan en la unidad;
  - a quién se le envía la invitación.
- **Activar cuenta:**
  - Muestra los datos para confirmar, la autorización de datos personales (con «Para qué usamos tus datos») y la contraseña.
  - Sin autorización no se crea la cuenta, y se explica que portería lo atiende igual por su documento.
  - Si el enlace venció, se pide uno nuevo desde la misma pantalla.
- **Inicio:**
  - Los primeros pasos dependen de quién es. Quien vive ahí registra su vehículo y su núcleo familiar; el propietario que arrienda invita a su arrendatario.
  - La lista desaparece cuando todo está listo.
- **Mi hogar:**
  - El núcleo familiar va sin cuenta y se quita con «Deshacer».
  - El arrendatario tiene fecha de fin. Desde 7 días antes se avisa con «Extender contrato»; después del fin hay 3 días de gracia y luego se cierra su acceso.
  - El propietario que no vive ahí no ve el núcleo familiar.
- **Selector de unidad:** el propietario con varias unidades tiene una sola cuenta y elige la unidad arriba, en Inicio y en Mi hogar.
- **Supuestos del prototipo:**
  - Las fechas de las invitaciones, el residente sin cuenta, el arrendatario retirado, el núcleo familiar y la segunda unidad son inventados.
  - «Registra tu vehículo» lleva al índice hasta que exista F3 (lote 3).
  - El texto de «Para qué usamos tus datos» debe validarlo el abogado.
- **Ajustes de la auditoría de F6:**
  - Un correo que ya existe en el conjunto no se rechaza: la unidad se agrega a esa misma cuenta (propietario con varias unidades, comprador que ya vive en el conjunto, arrendatario que ya tiene cuenta).
  - La autorización de datos dice quién los ve (la administración y portería), el responsable, los derechos y la política. *Dato pendiente:* el canal de contacto del responsable.
  - Al agregar a alguien del núcleo familiar se confirma que dio su autorización o que es su representante legal.
  - El aviso de fin de contrato es el mismo texto en Inicio y en Mi hogar: «termina» o «terminó», según la fecha.
  - Los avisos de éxito no llevan datos personales en la URL. En producción, el aviso se pasa con el estado de navegación o con un id.
  - Token nuevo: `--container-filter` (240 px), el ancho del selector de unidad.
- **Pendiente de F6, para una ronda siguiente:**
  - Estados del enlace: validando, reemplazado, ya usado y de un residente retirado.
  - La pantalla «Crear contraseña nueva» del enlace de recuperación, y el mensaje para quien tiene el acceso cerrado.
  - En Mi hogar, mostrar si el arrendatario ya activó su cuenta y poder reenviarle la invitación.
  - Con varias unidades, preguntar en cuál vive.
  - Un `ButtonGroup` para no repetir a mano el marcado de los grupos de botones.

## Wireframes de F3 (2026-12-11)

- **Pantallas del residente:**
  - `/residente/vehiculos`: Mis vehículos, con los estados por aprobar, aprobado, rechazado (con el motivo) y dado de baja. Acciones: Editar, Corregir, Retirar (si está por aprobar) y Dar de baja.
  - `/residente/vehiculos/nuevo`: registrar, corregir un rechazado o editar uno aprobado (`?id=`).
- **Pantallas de la administradora:**
  - `/administradora/vehiculos`: selector «Mostrar» (Por aprobar, Con alertas, Aprobados, Rechazados y Dados de baja), filtro por torre y aprobación en lote.
  - `/administradora/vehiculos/detalle`: la foto de la tarjeta junto a la placa registrada, las alertas y las acciones aprobar, rechazar con motivo y dar de baja.
- **Mientras está por aprobar:** el residente entra igual y portería avisa a la administradora (regla A1 de F5: nunca se niega la entrada a un residente). Las pantallas lo dicen así: «Mientras la administración lo revisa, en portería te identifican por tu nombre y unidad.»
- **Placa:**
  - Se valida según el tipo: carro ABC123, moto ABC12D.
  - Los espacios y guiones se quitan y las letras pasan a mayúscula, así que «abc-123» vale.
  - Se avisa si la placa ya está registrada en la misma unidad.
- **Aprobación en lote:**
  - Cada vehículo sin alertas tiene su casilla, y hay una para elegir los de la página visible sin alertas: nunca se aprueba algo que no está en pantalla.
  - Con algo elegido aparece la barra de acciones con «Aprobar N vehículos» (fija abajo en celular).
  - Los que tienen alertas no tienen casilla: se revisan uno por uno.
  - Aprobar y rechazar ofrecen Deshacer, igual que los comprobantes de F2.
- **Alertas:** informan y no bloquean («Las alertas informan; tú decides si apruebas»). Cuando la placa ya está registrada en otra unidad, se enlaza al vehículo de esa unidad.
- **Rechazo:** los motivos son fijos («La foto de la tarjeta de propiedad no se lee», «La placa no coincide con la tarjeta», «La tarjeta es de otro vehículo») o «Otro» con texto. El residente ve el motivo y lo corrige desde «Corregir». Si el motivo es la foto o la tarjeta, la corrección exige una foto nueva.
- **Editar un aprobado:** si cambia la placa o la tarjeta, vuelve a revisión y la placa anterior sigue autorizada mientras tanto (ux-review de la etapa 2, #12).
- **Tarjeta de propiedad:** solo la ve la administradora, y la pantalla lo dice. Portería nunca la ve. Se muestra solo mientras el vehículo está por aprobar o aprobado; al dar de baja se borra.
- **Aviso de éxito:** el vehículo enviado viaja en el estado de la sesión, no en la URL.
- **Falla al subir la foto:** se conserva lo escrito y se pide elegir la foto otra vez.
- **Supuestos del prototipo:** son inventados:
  - la fecha de registro;
  - los tres registros nuevos por aprobar, que sirven para el lote;
  - la foto de la tarjeta, que se muestra como un marcador.
- **Pendiente:**
  - El filtro por fecha: la lista se ordena por fecha de registro, de la más antigua a la más reciente, pero no se filtra.
  - El aviso de vehículos pendientes en A1 Inicio, que no está construido.
  - Cargar los vehículos en la importación inicial (propuesta de F3).
  - Quién de la unidad puede dar de baja el vehículo de otro (propietario y arrendatario).
  - En F6, al retirar al arrendatario, decir que sus vehículos se dan de baja.
  - En portería (B1), un vehículo dado de baja o rechazado sale como «No se encontró» y debería decir «No autorizado: dado de baja».
  - Actualizar el texto de F3 «No autorizado: pendiente de aprobación» a la regla A1.

## Wireframes de F9 y B4 (2026-12-11)

- **Pantallas de la administradora:**
  - `/administradora/reglas` (A8): reglas agrupadas por categoría (Accesos, Mora, Reservas, Vehículos y Avisos). Los interruptores usan `Switch` y los parámetros, `Select`.
  - `/administradora/reglas/historial`: quién cambió cada regla y cuándo, en tabla paginada, sin edición.
  - `/administradora/porteria` (A3): vigilantes y turnos, con restablecer PIN, dar de baja y el aviso de un registro que quedó para revisar al sincronizar.
  - `/administradora/porteria/nuevo`: nuevo vigilante; al guardar muestra el usuario y el PIN temporal en pantalla, nunca en la URL.
- **Pantallas de portería:**
  - `/porteria/ingreso` (B0): usuario y PIN, primer ingreso con cambio de PIN y resumen al recibir el turno.
  - `/porteria/bitacora` (B4): registros del turno de solo lectura, con la marca «Sin conexión» en los que se sincronizaron después, y «Cerrar turno» con el resumen.
  - `/porteria` (B1): estados «Sin conexión» y «Volvió la conexión».
- **Activar una regla:**
  - Las que afectan a unidades en mora abren un diálogo con la vista previa: cuántas unidades, cuáles y desde cuándo aplica (hoy + días de aviso).
  - Las de riesgo alto añaden la advertencia legal y la casilla obligatoria «El reglamento del conjunto prevé esta regla».
  - «Mostrar nota de mora en portería» pide además la casilla «Los residentes autorizaron que portería vea esta nota» (Ley 1581).
  - Cambiar «Cuotas vencidas para bloquear» con reglas de mora activas abre la misma vista previa: de cuántas a cuántas unidades pasa y cuáles se suman.
  - Los demás parámetros cambian al instante, con Deshacer.
  - Desactivar es inmediato, levanta los bloqueos y queda en el historial. Para reactivar se repite el mismo flujo.
  - Los avisos son flotantes, para que se vean aunque la regla cambiada esté al final de la página.
- **Encabezado de portería:** nombra al vigilante de turno; todo lo que registra queda a su nombre.
- **PIN:**
  - 6 números. No vale el temporal ni uno con números iguales o seguidos.
  - A los 5 intentos fallidos se bloquea ese usuario por 16 minutos (los intentos los cuenta el servidor). Los demás vigilantes entran igual. En A3 el vigilante aparece «Bloqueado por intentos» y se le puede restablecer el PIN.
  - El error no dice si falló el usuario o el PIN. Borra el PIN y deja el foco en él.
  - El navegador no guarda ni autocompleta (`autoComplete="off"`): el equipo de la caseta es compartido. El usuario lleno de antemano es solo del prototipo.
- **Nuevo vigilante:** casilla obligatoria de autorización de sus datos, con la finalidad (control de portería).
- **Dar de baja o restablecer el PIN de quien está de turno:** la confirmación avisa que su turno se cierra.
- **Turno sin cerrar:** al ingresar otro vigilante se cierra solo con la marca «cerrado por cambio de usuario», y se le avisa al que entra.
- **Sin conexión:**
  - Se busca en la lista descargada (residentes, vehículos aprobados y QR del día). No se revisa el cupo.
  - Cada resultado dice «Sin conexión: se registra en este equipo».
  - Un vehículo por aprobar no está en la lista: se verifica al residente por su documento (regla A1).
- **Portería, vehículo dado de baja o rechazado:** sale «No autorizado» con el motivo, «Llamar a la unidad» y «Dice ser residente», que lleva a verificar el documento (regla A1). Era un pendiente de F3.
- **Urgencias:** con un bloqueo de visitantes por mora, el resultado ofrece «Es una urgencia». Pide el motivo (salud, policía, bomberos u otra), queda en la bitácora y se le avisa a la administración.
- **Cierre de turno sin conexión:** el resumen avisa que lo registrado queda en el equipo y se sincroniza al volver internet.
- **Supuestos del prototipo:** son inventados:
  - los vigilantes, las empresas, los turnos, la bitácora y el historial;
  - el PIN temporal y su largo de 6 dígitos;
  - la hora de la lista descargada (9:40);
  - las encomiendas por entregar del ingreso y del cierre: desde F7 salen de la lista de encomiendas de portería (`encomiendasPorEntregar()`);
  - en el prototipo cualquier PIN de 6 dígitos menos 000000 entra.
- **Pendiente:**
  - Confirmar con ingeniería el método de ingreso seguro en un equipo compartido, y el tamaño, el cifrado y la frecuencia de la lista sin conexión.
  - Propuesta de F9: que un supervisor de la empresa de seguridad restablezca el PIN de noche.
  - El plazo de respuesta de PQRS sale con F8. Las reglas por zona común ya están en A6 (F7).
  - Un usuario por conjunto cuando la empresa cuida varios: el encabezado ya nombra el conjunto.
  - El encabezado de portería toma el vigilante y la hora de apertura de la sesión; en el prototipo están fijos. Llevar «Cerrar turno» también al encabezado cuando se diseñe la navegación final.
  - Ver el registro en conflicto desde A3 cuando exista la bitácora de la administradora (A7).
  - Agregar a F9 el caso borde «cerrar el turno sin conexión».
  - screens.md llama «Notificaciones» a la categoría que F9 llama «Avisos»: unificar.

## Wireframes de F7 (2026-12-11)

Encomiendas en portería (B3), aviso con el código de retiro en Inicio (C1), reservas del residente (C5) y reservas y zonas comunes de la administradora (A6).

- **Encomiendas, portería:**
  - Tres vistas: Por entregar, agrupadas por unidad (la más antigua manda en el orden), Sin unidad y Entregadas hoy. Las tres van paginadas.
  - Búsqueda por unidad encima de «Por entregar». Con una sola coincidencia, Enter abre la entrega.
  - Entregar pide el código de retiro y el nombre de quien recibe. Sin código, se elige al residente y se valida su documento.
  - Registrar llegada: unidad o «No se sabe la unidad» con el nombre del destinatario. Foto y remitente opcionales.
  - Desde 1 día la espera se muestra en días. «Recordatorio enviado» sale solo si el sistema lo registró.
  - La mora no afecta las encomiendas.
- **Código de retiro (C1):** uno por unidad, sirve para todas sus pendientes. El panel solo aparece si hay encomiendas por recoger.
- **Reservar (C5):**
  - Zona, día (14 días) y bloque. Las reglas de la zona se ven antes de elegir.
  - Si el día no cumple una regla (antelación o máximo mensual), el aviso explica cuál y ofrece el siguiente bloque que sí cumple.
  - Si otra unidad toma el bloque al mismo tiempo, gana la primera y se ofrece «Usar ese» con el bloque libre más cercano.
  - Zonas con aprobación: el bloque queda apartado y la reserva se cancela sola si nadie responde 24 horas antes.
  - Bloqueo por mora: aviso de advertencia, como el de visitantes, con «Ver mi cuenta». Las reservas ya confirmadas se mantienen.
- **Mis reservas (C5):** Próximas y Pasadas y canceladas, con el motivo de cada rechazo o cancelación. «Cancelar» solo dentro del plazo de la zona; después, el motivo dice por qué ya no se puede.
- **Reservas y zonas (A6):**
  - Por aprobar, con «Responde antes del» (la fecha en que se cancela sola). Rechazar pide el motivo.
  - Próximas por zona, paginadas.
  - Zonas comunes: editar, agregar y «Bloquear fechas». Si hay reservas en esas fechas, el botón pasa a «Bloquear y cancelar N reservas» (danger). Las fechas bloqueadas se listan y se pueden quitar con Deshacer.
  - Editar zona: horario por día de la semana, duración del bloque, capacidad, antelación, plazo para cancelar, máximo por unidad al mes y si requiere aprobación.
- **Componente nuevo:** `ChoiceTile`, opción única en casilla (día, bloque). Es un radio nativo, así que se mueve con flechas. Elegida lleva borde y fondo tenue, sin relleno: el primario es el botón de enviar.
- **Avisos con Deshacer:** dicen «Le avisaremos». El aviso al residente sale cuando se cierra el Deshacer.
- **Supuestos del prototipo:** son inventados:
  - las zonas, sus reglas y horarios;
  - las reservas, las encomiendas, los remitentes y los códigos de retiro de 4 dígitos;
  - los valores de partida de una zona nueva.
- **Pendiente:**
  - ~~«Rechazar» confirma con `primary` aquí y en vehículos~~ Resuelto: confirma con `danger` en vehículos, reservas y comprobantes.
  - Cancelar una reserva puntual desde A6 con motivo (R10 de F7). Hoy solo se cancela al bloquear fechas.
  - «Próximas» de A6 es tabla; F7 nombra un calendario. Decidir en mockups.
  - Mostrar el código de retiro solo al tocarlo, para que no quede a la vista en Inicio: validar con la decisión 1 de F7.
  - La bandeja de A1 con las reservas por aprobar no existe todavía en el prototipo.

## Wireframes de F8 (2026-12-11)

Comunicados (A6, C1 y C5), PQRS (A6 y C5) e informe de asamblea (A7).

- **Comunicados, administradora:**
  - Publicados, programados y retirados, paginados. Los publicados muestran cuántos lo leyeron.
  - Nuevo y editar: título, texto, adjunto opcional, «Importante» con fecha y audiencia (todo el conjunto, torres o unidades; propietarios, arrendatarios o ambos). Debajo de la audiencia se ve cuántos lo reciben y cuántos no tienen cuenta activa.
  - Si nadie lo va a recibir, no deja publicar y lo dice.
  - Publicar ahora o programar. No acepta una hora pasada, y «Fijo hasta» no puede ser antes de la publicación.
  - Detalle: lecturas, lista de no alcanzados con teléfono para avisarles por otro medio, «Editar» y «Retirar» (o «Cancelar programación»), que piden confirmación. Nada se borra: lo retirado queda en «Retirados».
- **Comunicados, residente:** lista con los importantes primero y los no leídos en negrita. Detalle sin comentarios, con «Crear PQRS». Un enlace viejo a un comunicado retirado dice que ya no está disponible.
- **Inicio:** el comunicado importante queda fijo arriba hasta su fecha, en azul tenue. El ámbar queda solo para advertencias.
- **PQRS, residente:** crear (tipo, categoría, texto y foto opcional), Mis PQRS (lo respondido primero) y detalle con historial. Al ser respondida, el residente confirma o reabre con un comentario. Se reabre una sola vez; después ofrece crear una nueva enlazada. Cerrar tiene Deshacer.
- **PQRS, administradora:** bandeja de la más antigua a la más reciente, filtros por estado y por plazo, y aviso de vencidas. Detalle con historial, «Responder» o «Dejar en trámite» con nota opcional, y quién respondió.
- **Plazos:** 15 días hábiles, sin fines de semana ni festivos de Colombia, en hora de Bogotá. Etiqueta ámbar desde el día 10 y roja al vencer.
- **Informe de asamblea:** año o rango de meses. Secciones de recaudo, cartera y mora al corte, PQRS (radicadas, promedio de respuesta, sin respuesta y vencidas, por categoría), zonas comunes y accesos. Cada sección tiene una nota opcional y dice «Sin datos» cuando no hay, sin ceros engañosos. Solo cifras agregadas. Descarga en PDF.
- **Componente nuevo:** `Tag` en `Status.tsx`, con la misma regla de color de los estados de pago (rojo vencido, ámbar pide acción, el resto texto).
- **Corrección del sistema:** los anchos `max-w-reading`, `max-w-filter` y los de cada superficie, y `tracking-code`, estaban en `:root` y Tailwind no los generaba. Pasaron a `@theme`. Desde ahora la superficie del residente mide 640 px en escritorio y los filtros 240 px, como dicen los tokens.
- **Supuestos del prototipo:** son inventados:
  - los comunicados, las lecturas, las PQRS, sus números y respuestas;
  - los nombres de las administradoras;
  - el promedio mensual de accesos.
  - Los festivos se escribieron a mano; en el producto salen de un calendario en el servidor.
- **Pendiente:**
  - Confirmar con el abogado el plazo legal de la PQRS y si la asamblea puede ver la cartera por unidad.
  - Historial de versiones de un comunicado editado: hoy solo queda la marca «Editado».
  - Desarrollo: el detalle de una PQRS se consulta limitado a la unidad, con id opaco y 404 neutro.

## Cierre de wireframes (2026-12-11)

Decisiones de Einer Rolón:

- **Plazo al reabrir una PQRS:** corre un plazo nuevo de 15 días hábiles.
- **Rechazar:** siempre es una acción roja. El botón que abre va con borde rojo (`danger-outline`) y el que confirma con relleno rojo (`danger`). Aplica en vehículos, reservas y comprobantes.
- **Código de retiro:** en Inicio del residente se oculta (••••) y se ve al tocar «Ver código».
- **Reservas de la administradora:** se consultan en un **calendario mensual**. Cada día muestra cuántas reservas tiene. Al tocarlo se ve la lista del día, y cada reserva futura se puede **cancelar** con motivo obligatorio, confirmación roja y Deshacer.
- **Componente nuevo:** `Calendario` (`components/ui/Calendario.tsx`). Cada día es un radio, con navegación por mes y el número de registros en el nombre accesible.
- **Mockups:** en alta fidelidad directamente en código, sobre los mismos tokens, estados y responsive del prototipo, sin pasar por Figma.

## Dirección visual: propuestas A y B (2026-12-11)

Las dos usan los mismos tokens, componentes y estados. Cambia el layout y cómo se tratan las superficies. Están en `/direccion/a/…` y `/direccion/b/…`, y las capturas en `direccion-visual/propuesta/`.

- **Layout común:**
  - **Administradora:** barra lateral fija en escritorio con la navegación agrupada (Finanzas, Comunidad, Acceso, Conjunto). Barra superior con el selector de conjunto, la búsqueda global, las notificaciones y la cuenta. En celular y tablet, la barra lateral se abre desde un menú.
  - **Residente:** app de celular con un menú inferior de cinco destinos (Inicio, Mi cuenta, Visitantes, Reservas, Más). El Inicio muestra primero la cuota, luego los accesos rápidos, el comunicado fijado, las encomiendas y la próxima reserva.
  - **Portería:** destinos grandes arriba, búsqueda protagonista y una lectura rápida del turno (visitantes adentro, cupos y encomiendas).
- **A, clara y sobria:** barra lateral blanca, tarjetas con borde y lienzo claro.
- **B, con marca (elegida):** barra lateral azul noche, con el ítem activo en relleno azul tenue (sin raya de color al lado), tarjetas con relleno sobre un lienzo gris tenue, el indicador principal en azul noche y la barra de portería oscura.
- **Panel de inicio de la administradora (pantalla nueva, aprobada para la propuesta):**
  - Indicadores del mes: recaudo, cartera en mora, comprobantes por validar y PQRS sin respuesta.
  - Recaudo por mes.
  - Por atender.
  - Hoy en portería.
  - Próximas reservas.
- **Elegida: B** (2026-12-11). Auditoría de oficio en `ui-craft-audit.md`. Sigue llevar B a todas las pantallas.

## Dirección B en todas las pantallas (2026-12-11)

El marco común (`_wireframes/Shell.tsx`) ahora es el de la dirección B, así que las 65 pantallas la heredan sin tocarlas una por una.

- **Administradora:**
  - Barra lateral azul noche agrupada en Finanzas, Comunidad, Acceso y Conjunto. El ítem activo es el destino más largo que coincide con la ruta; así las subpantallas (detalle, nuevo, editar) marcan su sección.
  - Barra superior con el conjunto, la búsqueda, las notificaciones y la cuenta.
  - Inicio nuevo en `/administradora`, con el panel.
- **Residente:**
  - Barra superior con la marca y el conjunto. Menú inferior con Inicio, Mi cuenta, Visitantes, Reservas y Más.
  - **Más** (`/residente/mas`) agrupa Mi hogar, Mis vehículos, Comunicados y PQRS, y queda marcado en esas pantallas.
  - Inicio con la cuota en la tarjeta azul noche y accesos rápidos (solo para quien vive en la unidad).
- **Portería:** barra oscura con los destinos grandes y el vigilante de turno, y lectura del turno debajo de la búsqueda.
- **Antes de iniciar sesión:** solo la marca y el conjunto.
- **«← Volver»:** se conserva dentro del contenido en toda pantalla interna.
- **Superficies:** lienzo `surface-subtle`. Paneles, tablas y tarjetas en blanco con relleno y sin borde (`Panel`, `DataTable` y las cajas sueltas de cuotas, mi cuenta, mi hogar y QR).
- **Sin cambio:** los controles, formularios, estados y textos aprobados en los wireframes.
- **Pendiente:**
  - Pasada de mejoras de interfaz por pantalla.
  - Auditoría de oficio de todas las pantallas (`ui-craft-audit.md`, paso 3).
  - Logo de Rexi (*Dato pendiente*).

## Reglas que dejó la auditoría de oficio (2026-12-11)

- **Acción de fila:**
  - La que navega («Ver», «Leer», «Editar») va en `ghost`.
  - El borde queda para la que cambia algo («Aprobar», «Entregar»).
  - Las destructivas van en `ghost` en la fila, y el rojo queda solo en el diálogo de confirmación.
- **Hover:** `surface-hover`, un paso más oscuro que el lienzo.
- **Segmentado elegido:** tinte con borde azul noche, para no competir con el botón principal.
- **Filtros:** hasta 4 opciones, segmentado; más de 4, selector. Una sola fila, a la izquierda.
- **Formularios:**
  - Campos en `max-w-reading`, y los cortos (fecha, número, hora, dinero) en `max-w-filter`.
  - Los montos van en `MoneyField`, con «$» y puntos de miles.
- **Resúmenes y detalles:** siempre en `Panel` blanco. Las cifras tabulares solo en montos, horas y conteos (`Datum numeric`).
- **Residente:** la barra de acciones se apoya sobre el menú inferior.
- **Portería:** las listas usan el ancho completo.
- **Textos:** la ayuda que es fragmento va sin punto y la que es oración, con punto. Los avisos flotantes siempre con punto.

## Fichas de componentes (2026-12-12)

Orden aprobado en `ds-orden.md`. El código vive en `prototype/src/components/ui`, en una sola carpeta. El nivel va en el nombre de la ficha y en el catálogo `/componentes`, que sigue este mismo orden.

**Estados:** cada control tiene normal, hover (solo con puntero), presionado, foco (anillo de 2 px) y deshabilitado (50 % de opacidad). Aquí solo se anotan los estados de más.

### Átomos

| Pieza | Para qué | Variantes y tamaños | Estados de más | Reglas |
|---|---|---|---|---|
| `Átomos/Button` | Ejecutar una acción | `primary`, `secondary`, `ghost`, `danger`, `danger-outline`, `inverse`, `inverse-quiet`. Tamaños sm 36 (área de 44), md 44 y lg 56. Puede ir solo con ícono | Cargando: el giro aparece a los 300 ms | Un primario por estado. En filas: lo que navega va `ghost`, lo que cambia algo va con borde y lo destructivo va `ghost`. El rojo relleno solo va en el diálogo de confirmación |
| `Átomos/ButtonLink` | Navegar con aspecto de botón | Las mismas que `Button` | — | Es un enlace real: no ejecuta acciones |
| `Átomos/Checkbox`, `Átomos/Radio` | Elegir varias o una opción | Con ayuda o sin ella | Error | Etiqueta a la derecha. El área táctil es toda la fila |
| `Átomos/Switch` | Reglas que se aplican al instante | — | — | La perilla se desliza en 120 ms. Si la regla tiene riesgo, se confirma |
| `Átomos/Status` | Estado de pago | Pagado y pendiente como texto, en mora en rojo, en validación en ámbar | — | Color solo para lo que pide acción. Tipografía `type-caption` |
| `Átomos/Tag` | Otros estados (plazos, respuestas) | `error`, `aviso` y sin tono | — | Las mismas que `Status` |
| `Átomos/Tooltip` | Explicación corta | Alineado al inicio o al final | Abierto | Se abre con hover, foco o toque, y lo cierran Esc o tocar fuera. Ancho 256. Lo usan `StatusTip` y el ícono «Importante» de comunicados |
| `Átomos/Chulo` | Confirmar que algo quedó hecho | 24 y 40 | — | Se dibuja en 300 ms. Con «reducir movimiento» aparece completo |
| `Átomos/Skeleton` | Carga | Con la forma del contenido | — | Color del divisor y brillo de 1,6 s |

### Moléculas

| Pieza | Para qué | Variantes | Estados de más | Reglas |
|---|---|---|---|---|
| `Moléculas/Field`, `Select`, `TextArea`, `MoneyField` | Capturar datos | md 44 y lg 56 (portería) | Error, solo lectura | Etiqueta arriba, * si es obligatorio y ayuda o error debajo. Borde de 2 px en `border-control` |
| `Moléculas/FileField` | Subir foto o PDF | Texto según el tipo de archivo | Con archivo, subiendo, error | La zona de carga va punteada. Al elegir el archivo, la zona cambia por su nombre con la acción Quitar |
| `Moléculas/Combobox` | Listas de más de 10 opciones | Con pista por opción | Sin resultados, error | Se busca escribiendo. Sombra sin borde |
| `Moléculas/ChoiceTile` | Elegir un día o un bloque | — | Elegida | Es un radio nativo. Elegida lleva borde y fondo tenue, sin relleno |
| `Moléculas/Segmented` | Filtros y vistas | — | Elegido | Sin contadores. En celular se desplaza de lado |
| `Moléculas/Banner` | Aviso en línea | `info`, `warning`, `error` | Con acción | Lleva ícono y texto. En celular la acción va debajo |
| `Moléculas/StatusTip` | Estado de pago con explicación | Administradora o residente | Abierto | Toma los textos de `statusHelp` |
| `Moléculas/EmptyState` | Lista vacía | Con acción o sin ella | — | Va dentro de su tabla o caja |
| `Moléculas/Steps` | Tareas de varios pasos | — | Paso actual, hecho | En celular solo muestra el nombre del paso actual |
| `Moléculas/Progreso` | Trabajos largos | — | — | Muestra «n de total» y una barra que avanza en 200 ms |
| `Moléculas/CifraQueCambia` | Saldo que cambia | — | — | La cifra nueva entra en 200 ms |
| `Moléculas/Datum` | Pareja de etiqueta y valor | `strong`, `numeric` | — | Etiqueta `type-caption` en gris terciario |
| `Moléculas/Pagination` | Tablas que crecen | — | Primera o última página | Va fuera de la tabla |
| `Moléculas/ButtonGroup` | Acciones hermanas | `align` inicio o fin, `stretch` | — | Apiladas en celular y en fila desde tablet. La principal va primera en el código. Reemplaza las clases sueltas de 26 grupos |

### Organismos

| Pieza | Para qué | Variantes | Estados de más | Reglas |
|---|---|---|---|---|
| `Organismos/DataTable` | Listas | Con acciones por fila | Cargando, vacía, fila saliendo | En celular pasa a tarjetas. La tabla nunca va dentro de otra caja |
| `Organismos/Dialog` | Confirmar o completar algo | Con pie de acciones | Error al ejecutar | Centrado a 480 (`max-w-dialog`) y como hoja inferior en celular. Atrapa el foco y Esc lo cierra |
| `Organismos/UndoToast` | Deshacer | — | Pausado | Dura 8 s. En celular va arriba |
| `Organismos/ActionBar` | Acciones de un formulario | Con nota | — | En celular va fija abajo, sobre el menú inferior |
| `Organismos/Calendario` | Reservas | — | Día elegido, sin cupo | — |
| `Organismos/GuardResult` | Resultado de portería | Autorizado, a pie, no autorizado | Pantalla completa | Lleva color, ícono y palabra, y vibra en celular |
| `Organismos/SinConexion`, `TiempoAgotado`, `ResultadoIncierto`, `ErrorAccion`, `NoExiste` | Estados del sistema | — | — | Mismos textos en todas las pantallas (`edge-cases.md` E1–E9) |

### Plantillas

| Pieza | Para qué | Reglas |
|---|---|---|
| `Plantillas/Shell` | Marco de administradora, residente y portería | Barra superior con buscador. El residente tiene menú inferior en celular. Los anchos salen de `max-w-content`, `porteria` y `residente` |
| `Plantillas/PageTitle`, `Panel` | Título de pantalla y caja de sección | Toda pantalla interna lleva «Volver». `Panel` va relleno y sin borde |
| `Plantillas/MenuMovil` | Menú lateral en celular | Atrapa el foco y Esc lo cierra |

**Solo para el prototipo:** `StateBar`, el selector de rol del residente y `Vibrar`, que es lógica dentro de `GuardResult`.

## Tokens completos (2026-12-12, paso 7)

- **Una sola fuente:** `tokens/tokens.json` (W3C DTCG) y `globals.css` dicen lo mismo, y `npm run tokens:check` falla si se separan. Hoy cubre 86 variables.
- **Grupos:**
  - Color (primitivos y semánticos)
  - Tipografía (familias, tamaños, pesos, alturas de línea, roles y espaciado de letras)
  - Espacio (base de 4 px)
  - Radios
  - Elevación
  - Bordes de 2 px
  - Tamaños de control e íconos
  - Grilla y anchos máximos
  - Movimiento (duraciones, curvas y animaciones)
  - Capas
  - Opacidad
  - Foco
- **Agregados:**
  - `surface-hover` (primitivo `ink.150`)
  - `duration-emphasis` de 400 ms
  - Animaciones continuas
  - 8 anchos máximos (`max-w-*`)
  - `tracking-code`
  - Base del espaciado
  - `--z-base` en CSS
- **`codeSyntax.web`:** ahora es siempre una variable CSS, una clase o una utilidad real, sin notas entre paréntesis. El margen y el medianil de tablet y escritorio apuntan a la misma variable, que cambia por media query.
- **Contraste sobre `surface-hover`:**
  - Texto: 14,3:1
  - Secundario: 7,8:1
  - Terciario: 4,8:1
  - Principal: 13:1
  - Rojo: 5,4:1
  - Borde de control: 3,1:1
  - Todo cumple AA.
- **Modo oscuro:** fuera del MVP 1, como se decidió el 2026-12-11. Los tokens semánticos ya separan rol y valor, así que el modo oscuro se agrega como un segundo modo sin tocar las pantallas.
- **Figma:** no hay variables en Figma por ahora (decisión 2 A de `ds-orden.md`). Si se arma la librería, se importa este `tokens.json`.


## Cambios de la revisión de preparación (2026-12-12)

Salen de los lotes A y C de `handoff-readiness.md` › Corrida 2026-12-12.

| Pieza | Cambio |
|---|---|
| Fundamentos › Tipografía | Títulos `display` y `title-1` en 600: quedan tres pesos de uso (400, 500 y 600); el 700 solo en la marca provisional. Roles nuevos: `type-body-lg` (18/28, campo grande), `type-button-lg` (16/24 en 600, botón de 56) y `type-status` (12/16 en 500, etiqueta de estado) |
| Button | Presionado: además del tinte se hunde un 2 % (`active:scale-98`). Cargando usa `aria-disabled` (no pierde el foco) y anuncia `loadingLabel` («Cargando» por defecto) en una región de estado |
| Field | Con error, la ayuda sigue debajo. `onClear`: botón para borrar lo escrito (búsqueda de portería) |
| ChoiceGroup (nuevo, Moléculas) | `fieldset` + `legend` con `*`, ayuda y error del grupo. Casilla obligatoria con `*` |
| Dialog | Sin descripción, no repite el título. Sin agarradera: la hoja no se arrastra. Pie con la principal primera: arriba en celular, a la izquierda desde tablet |
| ActionBar | Mismo orden que el pie del diálogo. `pendientes`: la nota pasa a «N campos por corregir» y lleva al primero |
| Banner | `live` para avisos que aparecen por algo que pasó; los errores lo traen encendido y los avisos fijos (advertencia legal) no se anuncian al cargar |
| DataTable | Anuncia la carga (`aria-busy` y región de estado). Orden por encabezado (`sortValue`, `onSort`, `ordenar()` antes de paginar). `rowHref`: la fila lleva al detalle con el puntero o el dedo, y «Ver» se queda para el teclado. Borde en la columna fija al desplazar |
| GuardResult | El texto del resultado se anuncia con `role="alert"` al aparecer |
| UndoToast | Se reanuda al soltar el dedo. `duracion`: 10 s en portería |

**Regla de fila actualizada:** cuando la fila tiene un detalle, toda la fila lleva a él (con hover) y conserva el «Ver» en `ghost`. Aplica en comunicados, residentes, PQRS, conjuntos, vehículos y zonas.

## Datos de la demo conectados (2026-12-12, etapa 4)

El prototipo tiene un «backend falso» en el navegador (`src/lib/demo/store.ts`), para presentarlo como producto y para que ingeniería vea qué guarda cada acción.

- **Cómo funciona:** las tres superficies leen y escriben en el mismo almacén, guardado en `localStorage` y sincronizado entre pestañas. No hay servidor: cada navegador tiene su copia.
- **Semilla:** los mismos datos de ejemplo de `@/data` y de los `datos.ts` de cada módulo. Los ayudantes (`resumenCuenta`, `visitasAdentro`, `cuposOcupados`, `vehiculosDeUnidad`…) reciben la lista del almacén como parámetro opcional.
- **Residente de la demo:** Camila Herazo Díaz, unidad A-103. Diciembre queda por pagar (*Supuesto*, para mostrar el reporte de pago); «Al día» pasa a A-204 en los escenarios.
- **Recorridos conectados:**
  1. **Vehículo:** el residente registra → la administradora aprueba o rechaza → portería encuentra la placa (antes de aprobar entra con el aviso «Vehículo sin aprobar»).
  2. **Visita:** el residente crea el QR → portería lee el código, registra entrada y salida → «En el conjunto» y la bitácora lo muestran.
  3. **Pago:** el residente sube el comprobante → la administradora lo valida o lo rechaza → el saldo cambia en Mi cuenta, el inicio y el estado de cuenta.
  4. **Encomienda:** portería registra la llegada → el residente la ve con su código de retiro → portería la entrega y desaparece del inicio.
- **El panel de la administradora** saca sus cifras del almacén: comprobantes, vehículos por aprobar, visitas adentro, encomiendas y recaudo.
- **«Reiniciar demo»** está en la página de inicio del prototipo y pide confirmación.
- **Los escenarios de la barra de estados mandan:** vacío, error, cargando y los demás siguen con sus datos fijos; el almacén solo cambia el estado normal.
- **Para ingeniería:** cada acción que escribe en el almacén es un endpoint del backend real.
- **Pendiente:** PQRS, reservas y comunicados siguen con datos fijos. Las entradas de residentes solo quedan como evento de bitácora. Editar un vehículo aprobado lo devuelve a «Por aprobar» (el aviso dice que la placa de hoy sigue autorizada: hace falta guardar dos registros).

## Modo presentación (2026-12-12, etapa 4)

Para mostrar el prototipo a inversionistas y administradoras sin que se vea como wireframe.

- **El inicio es un selector de perfil:** Administradora (Carolina Ruiz), Residente (Camila Herazo, A-103) y Portería (Jorge Díaz). Debajo están «Reiniciar demo» y el interruptor «Modo presentación».
- **El modo viene encendido.** Oculta todo lo que lleva `data-wireframe`: las barras punteadas de estados y la lista de todas las pantallas. Se apaga en el inicio para revisar estados, y se recuerda en el navegador (`rexi-presentacion`). Un script en `app/layout.tsx` lo aplica antes de pintar, así las barras no parpadean.
- **El logo de Rexi lleva al selector de perfil** en las tres superficies (`Rexi: cambiar de perfil`). En el producto real llevará al inicio de cada perfil (*Dato pendiente*).
- Para mostrar un estado puntual con el modo encendido, se puede abrir su dirección (por ejemplo `?estado=vacio`): la barra no se ve, pero el estado sí.

## Correcciones tras el handoff (2026-12-12)
- **`Plantillas/MenuMovil`:** ahora es Radix Dialog. Atrapa el foco, cierra con Esc o tocando afuera, devuelve el foco a «Abrir menú» y se cierra al elegir un enlace.
- **Roles de texto en `tokens.json`:** `display` y `title-1` van en Manrope 600, como el código. Se agregan `body-lg` (18/28), `button-lg` (16/24 en 600) y `status` (12/16 en 500). `npm run tokens:check` compara también los roles de texto con los `@utility type-*`.
- **Parqueaderos:** una sola fuente, la unidad en `@/data`. B-502 no tiene parqueadero (*Supuesto*).
- **Foco en superficies oscuras:** todo contenedor con fondo `bg-primary` o `bg-primary-strong` lleva `data-surface="dark"`, para que el anillo de foco pase a blanco. Hoy: barra lateral, barra de portería y las tarjetas de cuota y saldo del residente. El buscador de la cabecera muestra borde y anillo en la etiqueta (`has-focus-visible:`).

## Ajustes tras revisar el prototipo completo (2026-12-12, en curso)
- **Un dato, un ícono:** `components/ui/iconos.ts` asigna un ícono a cada dato (fecha, unidad, personas, valor, vehículo…). `DataTable` lo pone solo: título con ícono en recuadro de 40 px con tinte y cada dato con ícono de 16 px en celular, e ícono de 20 px en el título de la fila en tablet y escritorio. Una columna puede pasar `icon`, `iconFor(row)` (zona, carro o moto) o `icon: false`.
- **El valor resalta:** la columna `emphasis` pone el dato en semibold y color de texto, sin agrandarlo. Se usa en valores a pagar o pagados.
- **Pendientes:** ver `ajustes-sistema-pendientes.md`. Entre ellos, la regla de estados cambia: todo estado lleva ícono y color (verde, ámbar o rojo).

