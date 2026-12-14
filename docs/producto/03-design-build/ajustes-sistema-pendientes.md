# Ajustes al sistema de diseño · traspaso

Documento para quien siga este trabajo, sea agente o persona. Tiene todo el contexto para continuar sin preguntar de nuevo.

- **Pedido y aprobación:** el CEO (Einer Rolón) aprobó los 10 puntos el 2026-12-12, revisando el prototipo completo.
- **Objetivo:** que la interfaz guíe al usuario por jerarquía. Íconos que bajan la carga de lectura, estados que resaltan, el valor importante primero y filtros que no compitan entre sí.
- **Rama del primer lote:** `design/conjunto-360-ajustes-sistema` (puntos 1 y 2).

## Cómo trabajar (reglas del proyecto)
- **Antes de empezar:** lee `STATUS.md`, luego este archivo, `design-system.md` y `CLAUDE.md`. Todo en español.
- **Git:**
  - una rama nueva desde `main` por lote, por ejemplo `design/conjunto-360-ajustes-sistema-2`;
  - commits pequeños en español;
  - un PR por lote;
  - **no se fusiona sin el OK del CEO** para ese PR.
- **Dónde va cada cambio:** en los componentes compartidos (`src/components/ui/`), para que llegue solo a todas las pantallas. Se evita editar pantalla por pantalla cuando el componente puede resolverlo.
- **Al terminar cada punto:**
  - capturas de antes y después en celular (375 px) y escritorio (1280 px);
  - `npx tsc --noEmit`, `npm run lint`, `npm run tokens:check` y `npx next build` dentro de `03-design-build/prototype/`.
- **Reglas de la casa que siguen vigentes:**
  - solo números pares en tamaños, espacios y radios;
  - íconos Phosphor, peso *regular* (*fill* solo para lo activo);
  - todo ícono va con texto o con nombre accesible;
  - una caja lleva un solo tratamiento: relleno, borde o sombra;
  - un solo botón principal por pantalla;
  - sin contadores en pestañas o filtros;
  - separadores con «|», nunca «·»;
  - mayúscula después de «:» o «|»;
  - contraste WCAG AA medido, no supuesto.
- **Datos:** solo inventados. Lo que no tiene fuente se marca *Supuesto*.

## Hecho (lote 1)

### Punto 1 · Íconos en tarjetas y tablas ✅
- **`src/components/ui/iconos.ts` (nuevo):**
  - `iconoDeDato(encabezado)` es el diccionario «un dato, un ícono». Por ejemplo: Fecha, Cuándo y Vigencia van con `CalendarBlank`; Unidad con `Buildings`; Personas con `UsersThree`; Valor, Monto y Pendiente con `Money`; Vehículo y Placa con `Car`; Residente y Nombre con `User`; Qué sigue con `Info`; Motivo con `Note`.
  - `iconoDeZona(zonaId)`: salón con `Confetti`, BBQ con `Fire` y cancha con `SoccerBall`. Una zona nueva cae en `CalendarBlank`.
  - `iconoDeVehiculo(tipo)`: carro o moto.
- **`DataTable`:**
  - columnas nuevas: `icon` (ícono fijo o `false`) e `iconFor(row)` (ícono que cambia por fila); si no se pasa ninguno, el ícono sale del encabezado;
  - en celular, el título lleva su ícono en un recuadro de 40 px con `bg-primary-tint`, y cada dato lleva un ícono de 16 px junto a su etiqueta, con los datos a todo el ancho;
  - en tablet y escritorio, el título de cada fila lleva un ícono de 20 px.
- **Íconos por fila aplicados en:** Mis reservas, Reservas y Zonas de la administradora (por zona); Mis vehículos y Vehículos de la administradora (carro o moto).
- **Corrección que ya existía:** el estado largo de la tarjeta (por ejemplo «La unidad no tiene parqueadero asignado») se montaba sobre el título. Ahora ocupa máximo la mitad y baja de línea.

### Punto 2 · El valor resalta ✅
- **`DataTable`:** columna nueva `emphasis` que pone el dato en semibold y color de texto, del mismo tamaño.
- **Aplicado en:** Mi cuenta (Valor y Pendiente), Comprobantes (Monto) y Estado de cuenta de la administradora (Valor y Monto).
- **Mi cuenta:** cuando la cuota está pagada, «Pendiente» no se muestra, para no repetir «$ 0».

## Lote 3: puntos 3 a 10 (rama `design/conjunto-360-ajustes-3-10`, 2026-12-12)

Hecho en componentes compartidos. Revisiones al cerrar (95 rutas, incluidas las 22 visitas nuevas): `check:layout`, `check:texto`, `check:a11y`, `check:focus` y `check:contraste` en 0. También pasan `tsc`, `lint`, `tokens:check` y `next build`.

- **Punto 3 ✅:** el estado lleva chip en la columna de estado de las tablas y tarjetas (`mobile: "status"` o clave `estado`), en el dato «Estado» de las fichas (`Datum`) y en `Tag`, aunque el texto llegue en partes. Se sumaron raíces nuevas a `Estado` («en trámite», «aún no vigente», «invitad», «radicad», «desactivad», «enlace vencido»). Un texto sin tono queda marcado con `data-estado-sin-tono`. Las fechas y los cambios salieron de la columna de estado.
- **Punto 4 ✅:** `Panel` pone el ícono de su sección (`iconoDeSeccion`), «Unidad A-103» en Inicio lleva `Buildings` y los accesos rápidos van en un recuadro con tinte.
- **Punto 5 ✅:** `ChoiceTile` con `icon` y `help`, usado en Carro o Moto, tipo de PQRS, zona al reservar y medio de pago.
- **Punto 6 ✅:**
  - `Tabs`: Mis reservas, Reservas, Portería, Comunicados y Encomiendas;
  - `Filtrar`: Mis visitantes, PQRS, Residentes y Vehículos;
  - `Segmented` se queda en Estructura e Importar.
- **Punto 7 ✅:**
  - `DataTable layout="cards"` en todas las pantallas del residente;
  - los textos largos bajan de línea;
  - acciones fijas a la derecha cuando la tabla no cabe.
- **Punto 8 ✅:**
  - `DataTable pageSize={20}` en MiCuenta, MisVisitantes, Comprobantes, EstadoDeCuenta, Reservas, Adentro y Conjuntos;
  - historial inventado de 22 visitas de noviembre y estado «Muchos» en Comprobantes para verla. Las copias viejas de la demo se descartan solas, porque la clave pasó a `rexi-demo-v2`.
- **Punto 9 ✅:**
  - ícono por acción con `accionDe` (lo toman solos `Button` y `ButtonLink` en sm);
  - variante `danger-ghost` para lo que borra o cancela;
  - `RowMenu` («⋯») listo y en `/componentes`. Hoy ninguna fila tiene tres acciones o más.
- **Punto 10 ✅:** `design-system.md` sin marcas «Por aplicar», demos en `/componentes`, fichas de `specs.md` (Button, Status y Tag, ChoiceTile, Segmented, Tabs, Filtrar, DataTable y RowMenu) y textos en `states-edge-cases.md`.

## Pendiente (puntos 3 a 10, en este orden) · *hecho en el lote 3, se deja como registro*

### Punto 3 · Estados con ícono y color (cambia una regla de Rexi, ya aprobado)
- **Regla vieja** (`components/ui/Status.tsx` y `design-system.md`): «un estado normal va como texto; solo llevan color las excepciones».
- **Regla nueva:** todo estado lleva ícono, palabra y color según su significado:
  - **verde, lo resuelto:** pagada, confirmada, vigente, aprobado, adentro. Tokens `secondary`, `secondary-tint` y `on-secondary-tint`. Hoy el verde casi no se usa, y este es su papel nuevo.
  - **ámbar, lo que espera algo:** pendiente de aprobación, aún no vigente, en validación, por pagar. Tokens `tertiary-*`.
  - **rojo, lo vencido o en mora:** vencida, en mora, rechazado. Tokens `danger-*`.
  - **neutro, lo terminado sin importancia:** cancelada, dado de baja.
- **Cómo hacerlo:** crear un primitivo único, por ejemplo `EstadoChip({ tono, icono, children })`, y que `Status`, `Tag` y las columnas `mobile: "status"` lo usen.
  - Íconos sugeridos: `CheckCircle` (verde), `HourglassMedium` (ámbar), `WarningCircle` (rojo), `MinusCircle` (neutro).
  - Mide el contraste de cada tono, del texto sobre su tinte, antes de entregar.
- **Pantallas con estados en texto plano:**
  - del residente: MisVisitantes (Vigente o Aún no vigente), MisReservas, MiCuenta (Pagada, Por pagar o Vencida), MisVehiculos y MisPqrs;
  - de la administradora: Reservas, Vehiculos, Bandeja de PQRS y Comprobantes;
  - de portería: Adentro y Encomiendas.
- Actualizar la regla en `design-system.md`.

### Punto 4 · Íconos en encabezados de sección
- **Formularios e internas:** cada sección (los `h2` de los paneles) lleva su ícono al lado del título, igual que el menú de la administradora. Por ejemplo, en Registrar vehículo la sección «Vehículo» va con `Car`; en Registrar visitante, «Visitante» con `User` y «Cuándo viene» con `CalendarBlank`.
- **Cómo hacerlo:** un componente compartido, por ejemplo `SeccionTitulo({ icono, children })`, o una prop `icon` en el panel o tarjeta de formulario si ya existe uno.
- **Inicio del residente** (`app/residente/inicio/Inicio.tsx`): «Unidad A-103» lleva el ícono `Buildings`.
- **Íconos «en el aire»:** los accesos rápidos de Inicio (Invitar visitante, Reportar pago, etc.) tienen el ícono suelto arriba a la izquierda. Pasarlo a un recuadro con tinte, igual que el título de las tarjetas del punto 1.

### Punto 5 · Opciones con ícono
- **Elecciones de tipo:** Carro o Moto en `residente/vehiculos/nuevo`, tipo de PQRS, zona al reservar y medio de pago pasan a `ChoiceTile` con ícono, en vez de radios simples.
- **Cómo hacerlo:** agregar a `components/ui/ChoiceTile.tsx` una prop `icon` (ícono de 24 px arriba de la etiqueta) y reutilizar `iconoDeZona` e `iconoDeVehiculo`.

### Punto 6 · Pestañas y botón «Filtrar»
- **Dos o tres vistas:** un componente nuevo de pestañas, `Tabs`, con subrayado de 2 px en la activa, sin bordes que compitan y sin contadores.
  - Patrón ARIA `tablist`, con flechas y Home/End.
  - Dónde: MisReservas (Próximas, y Pasadas y canceladas), Reservas de la administradora (Por aprobar y Calendario) y las vistas de dos o tres opciones que hoy usan `Segmented`.
- **Cuatro o más opciones:** un botón «Filtrar» con el ícono `FunnelSimple`, que abre un menú (Radix `Popover` o `DropdownMenu`, ya está Radix en el proyecto). Al lado del botón se ve el filtro activo, que se puede quitar.
  - Dónde: MisVisitantes (Próximos, Adentro, Frecuentes, Vencidos…), Bandeja de PQRS de la administradora y Vehículos de la administradora.
- `Segmented` queda solo para cambios de modo cortos. Revisar cada uso: Comunicados, Directorio, Estructura, Importar, Porteria y Encomiendas.

### Punto 7 · Tablas que se cortan en tablet y escritorio
- **El problema:** el barrido del 2026-12-12 midió controles que salen de su caja, con la columna de acciones escondida a la derecha.
  - Mis reservas: 829 px a 768 y 845 px a 1280.
  - Mi cuenta: 40 px y 56 px.
  - Mis vehículos: 108 px y 124 px.
  - Zonas de la administradora: 299 px y 59 px.
  - Reservas de la administradora: 375 px a 768.
  - Comprobantes de `direccion/`: 489 px y 249 px.
  - PQRS de la administradora: el filtro «Todas» a 375 (se resuelve con el punto 6).
- **Decisión aprobada:**
  - en las pantallas del residente, que son angostas, usar las tarjetas del punto 1 también en tablet y escritorio, por ejemplo con una prop `layout="cards"` en `DataTable`;
  - en la administradora, ajustar columnas: textos largos como «Qué sigue» o «Motivo» con `whitespace-normal` y ancho máximo, y menos columnas visibles.
- **Cómo verificarlo:** el barrido de controles fuera de su caja (sección Verificación) tiene que dar 0.

### Punto 8 · Paginación en las listas que crecen
- **Cómo es hoy:** `components/ui/Pagination.tsx` ya existe, junto con `pagina()`. Solo aparece si hay más de una página, por eso no se ve con los datos de la demo.
- **Dónde falta:**
  - MiCuenta (cuotas) y MisVisitantes, del residente;
  - Comprobantes, EstadoDeCuenta y Reservas, de la administradora;
  - Adentro, de portería;
  - Conjuntos.
- **Dónde no hace falta, por ser listas cortas por naturaleza:** Zonas, MisVehiculos y MiHogar.
- **Para la demo:** sumar datos inventados en Comprobantes y MisVisitantes para que se vea la paginación funcionando. Esto toca `src/lib/demo/store.ts`, así que hay que usar «Reiniciar demo» para verlo.

### Punto 9 · Acciones con ícono y menú «⋯»
- **Toda acción de tabla lleva ícono y palabra**, nunca solo el ícono. Un ícono fijo por acción en todo el sistema. Conviene un mapa en `iconos.ts`, por ejemplo `iconoDeAccion`:

  | Acción | Ícono |
  |---|---|
  | Editar | `PencilSimple` |
  | Ver o Revisar | `Eye` |
  | Aprobar | `Check` |
  | Rechazar | `X` |
  | Cancelar | `XCircle` |
  | Dar de baja | `Prohibit` |
  | Bloquear fechas | `CalendarX` |
  | Quitar | `Trash` |
  | Ver QR | `QrCode` |
  | Entregar | `HandArrowUp` |
  | Marcar salida | `SignOut` |

- **Prominencia según la importancia:** la acción principal de la fila (por ejemplo «Aprobar» en reservas) va con borde (`secondary`). Las demás van discretas (`ghost`). Las que borran o cancelan van en rojo (`danger-outline` o `ghost` en rojo).
- **Con tres o más acciones en una fila:** las secundarias se agrupan en un menú «⋯» (`DotsThree`), un componente nuevo `RowMenu` con Radix `DropdownMenu`. Estaba anotado como pendiente en `design-system.md`.

### Punto 10 · Documentación, verificación y PR final
- **`design-system.md`:** la regla de estados nueva, «un dato, un ícono», `emphasis`, `Tabs`, «Filtrar», `RowMenu` y las tarjetas en pantallas angostas.
- **Página `/componentes`:** demos de las piezas nuevas.
- **Paquete de handoff:** las fichas de `04-test-launch/handoff/specs.md` que cambien (`DataTable`, `Status`, `Segmented`, `ChoiceTile`) y, si hay textos nuevos, `states-edge-cases.md`.
- **Al cerrar:** una fila en `STATUS.md`; tras la fusión que apruebe el CEO, publicar la vista previa con `npx vercel deploy`, sin `--prod`.

## Verificación (cómo se midió)
- **Servidor:** `npm run dev`, o el que esté en `.claude/launch.json`, en el puerto 3012. La portada tiene el índice de las 63 pantallas, dentro de `[data-wireframe]`.
- **Barrido de scroll horizontal:** cargar cada ruta en un `iframe` a 390, 768 y 1280 px y comparar `scrollWidth` con `clientWidth`. Debe dar 0 en las 189 vistas.
- **Barrido de controles fuera de su caja:**
  - para cada `input`, `select`, `textarea`, `label` y `button`, comparar su rectángulo con el del primer ancestro que tenga fondo o borde;
  - debe dar 0;
  - es el que encontró el punto 7.
- **Foco:** en la página principal, no en un iframe, `el.focus({ focusVisible: true })` y leer `outline-color` contra el fondo. Tiene que dar 3:1 o más.

## Estado al cerrar el lote 1
- **Hecho:** puntos 1 y 2, verificados en el navegador a 375 y 1280. `tsc` y lint limpios.
- **No verificado:** el barrido completo (de scroll horizontal y de controles fuera de su caja) no se volvió a correr tras estos dos puntos. Hay que correrlo al empezar el lote 2.

## Corrección aparte: fechas que se salían en iPhone (2026-12-12)
- El CEO encontró que los campos «Inicio» y «Fin» de *Invitar arrendatario* se salían de su caja en Safari de iPhone.
- Causa: Safari da a `input[type=date|time]` un ancho propio que ignora el 100 %.
- Arreglo global en `globals.css` (sin apariencia nativa, `min-width: 0`, texto a la izquierda): aplica a las 11 pantallas con fecha u hora.
- Verificado en el navegador a 375 px: mismo ancho que los demás campos. En un iPhone real queda por confirmar en la vista previa.

## Lote 2: tarjeta de celular (2026-12-12, aprobado y fusionado por el CEO)
Feedback del CEO desde su iPhone sobre las tarjetas (tablas convertidas en tarjeta, vista residente y administradora):
- **Estados con color e ícono (adelanta el punto 3).** Nuevo `components/ui/Estado.tsx`: cuatro tonos, bien (verde, CheckCircle), espera (ámbar, Clock), problema (rojo, WarningCircle) y cerrado (neutro, MinusCircle). El tono sale del texto (`tonoDeEstado`, por raíz de palabra); un texto desconocido queda como texto. `Status` y `Tag` ya pasan por `Estado`, y `DataTable` convierte en chip todo estado que llegue como texto (tabla y tarjeta). **Pendiente del punto 3:** revisar pantalla por pantalla que ningún estado quede sin tono (añadir la raíz en `raices`), y documentarlo en /componentes y en design-system.md.
- **Íconos de los datos alineados al ícono grande.** Cada dato lleva su ícono de 20 px en una columna de 40 px, centrado bajo el ícono del título; el ícono del título pasó a 24 px.
- **Textos largos a todo el ancho.** «Qué sigue», «Nota», «Motivo», «Cambio», «Reglas», «Qué es», «Descripción», «Detalle» y «Respuesta» ocupan las dos columnas (`anchos` en DataTable, o `wide` en la columna).
- **Acciones de la fila con área visible.** Separadas por una línea, a lo ancho y con relleno tenue (`surface-subtle`, hover `surface-hover`). Solo en la tarjeta de celular.
- **Botón principal consistente.** La acción de crear de cada sección es primaria: «Agregar persona» (Mi hogar) y «Agregar zona» (Zonas) pasaron de secundario a primario. Al seguir con el punto 4, revisar el resto con la misma regla.
- Verificado a 375 px en PQRS, Comprobantes y Mis reservas. **No** se volvió a correr el barrido completo; hacerlo al empezar el siguiente lote.

## Mejoras 11 a 16 (aprobadas por el CEO el 2026-12-12, después del punto 10)

Salen de revisar el sistema completo. No son pantallas nuevas: son orden, controles automáticos y piezas que faltan. Se hacen en lotes, con un PR por lote, igual que los puntos anteriores.

### Punto 11 · `design-system.md` como referencia, no como bitácora
- **El problema:** tiene unas 570 líneas en orden de fechas («Wireframes de F1», «de F6»…). Para saber la regla vigente hay que leerlo entero, y quedan reglas viejas que contradicen las nuevas. Por ejemplo, la ficha de `Status` dice «Pagado y pendiente como texto», cuando la regla aprobada es que todo estado lleva ícono y color.
- **Qué hacer:**
  - reescribirlo como referencia de reglas vigentes, con una sección por tema: fundamentos, componentes (una ficha por componente), patrones (tablas, formularios, estados, acciones de fila, filtros) y contenido (punto 13);
  - mover la historia a `design-system-cambios.md`, con fecha, decisión y PR;
  - una regla reemplazada se borra de la referencia y queda solo en el registro de cambios.
- **Cómo verificarlo:** buscar en la referencia cada decisión del registro de `STATUS.md` desde el 2026-12-11. Ninguna regla debe contradecir otra.

**Hecho (2026-12-12):**
- La historia se movió completa a `design-system-cambios.md`, con una tabla de cambios con fecha y PR al principio. Su historial anterior en git sigue en `design-system.md` (`git log -- design-system.md`).
- `design-system.md` es ahora la referencia de reglas vigentes: fundamentos, una ficha por componente, patrones (estados, tablas, acciones de fila, filtros, formularios, acciones destructivas, superficies oscuras y gráficas), contenido y accesibilidad.
- Las reglas reemplazadas ya no están en la referencia:
  - «estado normal como texto»;
  - «hasta 4 opciones, segmentado»;
  - «destructivas en `ghost` en la fila»;
  - «segmentado elegido con relleno».
- Lo aprobado que falta aplicar se marca *Por aplicar*, con su punto: 3, 6, 7, 8 y 9.
- En `/componentes`, la descripción del bloque Estado ya dice la regla nueva.

### Punto 12 · Revisiones automáticas
- **El problema:** el único control automático es `npm run tokens:check`. Los barridos de scroll horizontal, de controles fuera de su caja y de foco se hacen a mano y se quedaron sin correr después de los lotes 1 y 2.
- **Qué hacer (scripts en `prototype/scripts/`, con Playwright como dependencia de desarrollo):**
  - `npm run check:layout`: recorre todas las rutas a 390, 768 y 1280 px; falla si hay scroll horizontal de página o un control fuera de su caja (los métodos de la sección Verificación);
  - `npm run check:focus`: enfoca cada elemento interactivo y mide el anillo contra su fondo; falla por debajo de 3:1;
  - `npm run check:a11y`: axe en todas las rutas; falla con infracciones serias o críticas;
  - `npm run check`: corre los cuatro (con `tokens:check`).
- Documentar en `CLAUDE.md` › Cómo correrlo y en el paquete de handoff.

**Hecho (2026-12-12):** `scripts/check-ui.mjs` con `check:layout`, `check:focus`, `check:a11y` y `npm run check` (usa `playwright-core` con el Chrome del equipo y `axe-core`). Primera corrida en 73 rutas:
- `check:focus`: 0 problemas en 146 vistas.
- `check:a11y`: 163 infracciones serias, todas corregidas (lista de datos de las tarjetas y del resumen de portería, nombre del logo, grilla del catálogo y vista por tamaños). Queda en 0.
- `check:layout`: 83 problemas en 22 vistas, que son los del punto 7 (columnas de acciones escondidas tras el scroll) y el filtro «Todas» de PQRS del punto 6. Se cierra con esos puntos; mientras tanto `npm run check` falla en ese paso.
- También se arregló el build de `main`, que fallaba en `/componentes` desde el PR #34: `Estado.tsx` importaba los íconos de cliente en un componente de servidor. Ahora usa `@phosphor-icons/react/ssr`.

### Punto 13 · Guía de contenido
- **El problema:** no hay guía de voz ni glosario. Cada pantalla decide sola entre «unidad» o «apartamento», «comprobante» o «soporte», «en mora» o «vencido».
- **Qué hacer:** crear `03-design-build/contenido.md` con:
  - un glosario de términos fijos y los que no se usan;
  - el tono por perfil: administradora (precisa y legal sin jerga), residente (cercana y clara) y portería (corta, para leer con prisa);
  - patrones de errores (qué pasó y qué hacer), confirmaciones, estados vacíos y avisos legales (mora, Ley 1581, PQRS);
  - formatos de Colombia: dinero, fechas, horas y placas.
- Después, revisar los textos de las pantallas contra el glosario y anotar los cambios. Lo que dependa de las pruebas con usuarios queda marcado como *Supuesto*.

**Hecho (2026-12-12):** `03-design-build/contenido.md` con glosario (términos fijos y verbos de acción), tono por perfil, patrones (errores, confirmaciones, éxito, vacíos, estados y avisos legales), formatos de Colombia ligados a `lib/format.ts` y una lista para revisar textos nuevos. Las pantallas ya seguían casi todo. Se corrigieron «apartamento» en Encomiendas, «el administrador» en el catálogo y la placa de ejemplo «ABC 123» (ahora sin espacio, como en los datos). Quedan como *Supuesto* para las pruebas el trato de tú y las horas en 24 horas para el residente.

### Punto 14 · Componentes que faltan
- Los de los puntos 6 y 9 (`Tabs`, «Filtrar» con `Popover` y `RowMenu`), si no quedaron hechos ahí.
- **Aviso flotante general (`Toast`):** éxito, error e información. Hoy solo existe el de «Deshacer»; que `UndoToast` pase a ser una variante.
- **Hoja lateral (`Sheet`):** ver el detalle de una fila sin salir de la tabla de la administradora, en escritorio. En celular es hoja inferior, como el diálogo.
- Cada pieza nueva con su ficha, su demo en `/componentes` y sus estados.

**Hecho (2026-12-12):**
- `Toast.tsx`, el aviso flotante general, con tonos éxito, error e información:
  - éxito e información se van a los 8 s y se pausan con el puntero, el foco o el dedo;
  - el error se queda hasta que la persona lo cierra y se anuncia como alerta;
  - admite una acción opcional.
- `UndoToast` pasa a ser su variante con «Deshacer».
- `Sheet.tsx`, la hoja lateral: entra por la derecha en tablet y escritorio, con un máximo de 560 px (`--container-sheet`), y sale como hoja inferior en celular.
- Las dos tienen demo en `/componentes` › Superposiciones.

`Tabs`, el «Filtrar» con Popover y `RowMenu` se dejan para los puntos 6 y 9, que los necesitan en pantallas reales.

### Punto 15 · Accesibilidad que falta probar
- **Texto al 200 %:** nada se corta ni se monta, a 390 y 1280 px.
- **Alto contraste de Windows (`forced-colors: active`):** bordes, foco y estados siguen visibles; los íconos usan `currentColor`.
- **Lector de pantalla real:** VoiceOver en iPhone y NVDA en Windows, en los recorridos F2, F4 y F5. El CEO o una persona del equipo lo hace en la vista previa; el agente deja el guion de prueba en `04-test-launch/`.
- **Portería en exteriores:** contraste y áreas táctiles del resultado y del buscador con sol directo y guantes. Se anota como tarea en el plan de pruebas.

**Hecho (2026-12-12):**
- **Texto al 200 %:**
  - la tipografía pasó a `rem` (16 px = 1 rem), así que crece si la persona agranda la letra del navegador; `tokens:check` la sigue comparando en px;
  - `npm run check:texto` sube la raíz a 200 % y revisa las 73 rutas a 390 y 1280.
  - Se arreglaron el encabezado de portería, el saldo de Mi cuenta, las cifras de Estructura y del informe de asamblea, y el título del resultado de portería.
  - Quedan 73 casos, todos de los puntos 6 y 7: acciones de fila escondidas tras el desplazamiento de las tablas y filtros segmentados que no caben, entre ellos la fila de filtros de PQRS, que desborda la página a 1280.
- **Alto contraste de Windows:**
  - en `globals.css`, con `forced-colors`, los enlaces y botones con fondo propio y la página actual del menú se dibujan con un contorno del sistema;
  - los botones rellenos llevan borde transparente;
  - `npm run check:contraste` revisa que cada campo tenga borde y que cada opción diga si está elegida. Da 0 problemas.
- **Lector de pantalla real:** guion en `04-test-launch/guion-lector-pantalla.md` (VoiceOver en F2 y F4, NVDA en F2 y F5). Queda como P7 del plan de pruebas, para el CEO o el equipo.
- **Portería en exteriores:** tarea V6 y preparación P8 en el plan de pruebas.

### Punto 16 · Tokens para gráficas
- El panel de inicio de la administradora y el informe de asamblea muestran cifras. Antes de dibujar una gráfica, agregar a `tokens.json` y `globals.css`:
  - una paleta por categorías de 4 a 6 colores, derivada de los primitivos y con contraste medido entre vecinos y contra el fondo;
  - una secuencial de un solo tono;
  - los colores de ejes, grilla y etiquetas.
- Las reglas de uso van en la referencia del punto 11 (sin 3D, valores en las barras, números tabulares). `tokens:check` también debe cubrirlas.

**Hecho (2026-12-12):** `color.chart.*` en `tokens.json` (primitivos `data.*` y pasos 200, 400 y 600 de `navy`) y `--color-chart-*` en `globals.css`:
- categórica de 5 en orden fijo: azul, naranja, aguamarina, violeta y magenta;
- secuencial de 5 en azul noche;
- grilla, eje y etiqueta.

Validada con el validador de paletas sobre `surface` blanco. Con pares vecinos (barras, líneas, apiladas) pasa todo: CVD ΔE ≥ 12,4, visión normal ≥ 23,1 y contraste ≥ 3:1. Con dispersión o mapas, solo las 3 primeras pasan entre todas, así que esas formas llevan máximo 3 series. Bloque «Gráficas» en `/componentes`. Ojo: Tailwind solo publica las variables que alguna clase usa; en el código se usan clases completas (`bg-chart-1`), nunca `var(--color-chart-1)` en un `style`.

### Fuera del MVP (no hacer ahora)
- El modo oscuro: los tokens ya lo permiten como un segundo modo.
- La librería de Figma conectada al código.
- El logo de Rexi (*Dato pendiente*).

## Para el siguiente agente: por dónde seguir
1. Lee `STATUS.md` y este documento completo.
2. Crea una rama nueva desde `main` (`design/conjunto-360-…`).
3. Corre el barrido de «controles fuera de su caja» y el de scroll horizontal (métodos arriba).
4. Sigue con los puntos 3 (lo que falta), 4, 5, 6, 7, 8, 9 y 10, y después con las mejoras 11 a 16, en lotes pequeños, un PR por lote, sin fusionar sin el OK del CEO.
