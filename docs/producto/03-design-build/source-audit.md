# Inventario y auditoría del UI de Rexi

> **Para validar (🔒).** 2026-12-11. Ruta: extraer el sistema de diseño del material existente de Rexi, auditarlo y normalizarlo (decisión del CEO, 2026-12-11).
>
> **Fuentes** (copias en `inputs/`):
> - **Stitch:** 30 pantallas con su HTML en Tailwind y una captura de cada una (`2026-12-10-stitch-rexi/`).
> - **Repo Rexi:** 27 mockups HTML (`2026-12-10-repo-rexi/ux/`) y la especificación del sistema de diseño (`docs/tasks/frontend/PHASE_1_design_system.md`).
>
> **Método:** extraje la configuración de Tailwind de cada pantalla con un script, conté cada clase y cada valor suelto, medí el contraste con la fórmula WCAG y revisé a ojo las capturas 04, 15 y 17. La lista de "aspecto de IA" sale de `ui-craft.md` §9.

## 1. El hallazgo principal: hay dos lenguajes visuales, no uno

| | **Stitch** (30 pantallas) | **Repo Rexi** (27 HTML + especificación) |
|---|---|---|
| **Color de marca** | Azul noche `#0a2540` / tinta `#000f22`, con esmeralda `#006c49` de acento | Verde azulado (teal) `#0d9488` |
| **Neutros** | Paleta tipo Material 3 (47 tokens: `surface-*`, `on-*`), **mezclada con `slate-*` de Tailwind** | `slate-*` de Tailwind |
| **Tipografía** | **Manrope** (títulos) + **Inter** (texto) | **Outfit** (títulos) + **Inter** (texto) |
| **Radios** | 3 configuraciones distintas entre pantallas (`lg` 8 o 16 px; `xl` 12 o 24 px) | `rounded-xl` y `rounded-2xl` en casi todo |
| **Modo oscuro** | Clases `dark:` en 23 pantallas (383 usos), sin diseñar | No tiene |
| **Marcas que aparecen** | "Rexi", "RexiApp", "The Curator", "Residenti"; subtítulo "Residential Concierge" | "Rexi" · lema "Tu conjunto, simplificado." |
| **Idioma y datos** | 21 de 30 en inglés, montos en USD | Español e inglés |

**Por dentro de cada fuente, el color sí es coherente:** las 30 pantallas de Stitch comparten los mismos 47 colores, sin un solo conflicto. El problema es que las dos fuentes no se parecen entre sí, y Stitch además escapa de sus propios tokens con valores sueltos.

**Decisión que necesitas tomar:** qué base visual sigue la marca Rexi. Mi propuesta está en §5.

## 2. Inventario de componentes
Conteo por patrones del HTML. Aproximado: sirve para priorizar, no es un censo exacto.

| Componente | Stitch (usos, pantallas) | Repo (usos, pantallas) | ¿Lo necesitan los flujos F1–F9? |
|---|---|---|---|
| Botón | 357 · 30 | 221 · 26 | Sí: principal, secundario, terciario y peligro |
| Campo de texto | 56 · 25 | 29 · 16 | Sí |
| Selector | 19 · 14 | 16 · 10 | Sí |
| Área de texto | 5 · 5 | 4 · 4 | Sí (PQRS, comunicados) |
| Casilla | 3 · 1 | 6 · 3 | Sí (aprobación en lote, F3) |
| Interruptor | 1 · 1 | 31 · 6 | **Sí, crítico**: panel de reglas (F9) |
| Radio | 0 | 4 · 2 | Sí (tipo de visitante, F4) |
| Tabla | 7 · 7 | 6 · 6 | Sí: unidades, pagos, mora, bitácora |
| Barra lateral | 25 · 24 | 18 · 18 | Sí (administración) |
| Encabezado | 27 · 27 | 22 · 22 | Sí, con **el conjunto activo siempre visible** (hallazgo UX 8) |
| Pestañas | 38 · 16 | 0 | Sí |
| Indicadores (tarjeta con cifra) | 77 · 27 | 2 · 1 | Sí, pero menos y sin decoración |
| Etiqueta de estado | 25 · 11 | 3 · 2 | Sí: pagado, en mora, en validación, pendiente, vencido |
| Barra de progreso | 49 · 20 | 1 · 1 | Poco (recaudo por torre) |
| Avatar | 23 · 13 | 1 · 1 | Poco; **sin fotos de personas** en portería |
| Buscador | 20 · 20 | 6 · 6 | Sí; el de portería es un componente propio (F5) |
| Migas de pan | 14 · 9 | 0 | Sí (administración) |
| Paginación | 11 · 9 | 6 · 4 | Sí |
| Alerta en línea | 22 · 11 | 0 | Sí, **sin raya de color a la izquierda** |
| Ventana modal | 2 · 2 | 7 · 7 | Sí (confirmaciones con el nombre del conjunto) |
| Menú desplegable | 6 · 3 | 0 | Sí |
| Calendario | 1 · 1 | 2 · 1 | Sí (reservas, F7) |
| Gráfica | 21 · 3 | 10 · 2 | Poco (informes) |
| Carga de archivo | 3 · 3 | 1 · 1 | Sí (Excel en F1, comprobante en F2) |
| QR | 30 · 16 | 43 · 8 | Sí (F4) |
| Estado vacío | 9 · 7 | 1 · 1 | Sí, en cada lista |

**Componentes que no existen en ninguna fuente y piden los flujos aprobados:**
- **Resultado de portería**: franja grande Autorizado / No autorizado, con el motivo y un botón principal (F5).
- **Aviso "Sin conexión"** fijo en la parte superior (F9c).
- **Interruptor de regla con advertencia legal** y vista previa de afectados (F9a).
- **Vista previa de importación**: filas válidas y con error (F1).
- **Estado de cuenta con "Pago en validación"** (F2).
- **Deshacer** temporal tras registrar una entrada (F5).
- **Código de retiro** de encomienda (F7).

## 3. Auditoría de tokens

| # | Hallazgo | Evidencia | Severidad | Corrección |
|---|---|---|---|---|
| T1 | **Valores sueltos fuera de los tokens** | `text-[#000f22]` y derivados (82 usos), `bg-[#dce9ff]`, `hover:bg-[#dce9ff]` (34), `bg-[#f8f9ff]`, sombras escritas a mano `shadow-[8px_24px_rgba(...)]` | 3 | Todo valor sale de un token; cero valores hexadecimales en los componentes |
| T2 | **Dos paletas de neutros a la vez** | `slate-400/500/600` (319 usos) junto a `on-surface-variant` (302) | 3 | Una sola escala de neutros, teñida de la marca |
| T3 | **Texto ilegible por tamaño** | `text-[10px]` (255 usos), `text-[8px]` (11), `text-[11px]` (12) | 3 | Mínimo 12 px; la escala en pares: 12, 14, 16, 18, 20, 24, 32, 40 |
| T4 | **Texto gris que no se lee** | `slate-400` sobre blanco **2,56:1** (92 usos); en el repo, `slate-400` sobre `slate-50` **2,45:1** | 3 | Texto secundario de al menos 4,5:1 (p. ej. `#43474d` da 8,9:1) |
| T5 | **Bordes de campos invisibles** | `outline-variant` `#c4c6ce` sobre blanco **1,71:1**; los campos necesitan 3:1 | 3 | Borde de campo ≥ 3:1; los divisores pueden ser más suaves |
| T6 | **El teal del repo no pasa como texto ni como fondo de botón con texto blanco** | `#0d9488` con blanco: **3,74:1** | 3 si se elige el teal | Si se queda el teal, hay que oscurecerlo hasta llegar a 4,5:1 |
| T7 | **Radios inconsistentes** | 3 configuraciones; `rounded-xl` (310), `rounded-2xl` (52), `rounded-3xl` (7), `rounded-full` (329) | 2 | Escala corta y concéntrica: 4, 8, 12; píldora solo en botones redondos y chips |
| T8 | **Escala de espaciado con impares** | `py-2.5`, `gap-1.5`, `p-1.5`, `px-5`, `py-5` | 1 | Escala de 4 en 4 (regla de números pares) |
| T9 | **Modo oscuro a medias** | `dark:` en 23 pantallas, sin paleta oscura definida | 2 | Fuera del MVP 1, o diseñarlo completo después; se quitan las clases `dark:` sueltas |
| T10 | **Pesos extremos** | `font-black` (105) y `font-extrabold` (93) | 1 | Tres pesos: 400, 500 y 600; 700 solo en cifras grandes |

## 4. Auditoría de aspecto genérico de IA (`ui-craft.md` §9)

| Señal | Dónde | Qué se hace en su lugar |
|---|---|---|
| **Tono de lujo inmobiliario** ("The Emerald Heights", "Premium Skyline District", "Residential Concierge") | 01, 05, 10, 12, 15 | Lenguaje de administración de PH en Colombia: conjunto, torre, unidad, cuota |
| **Fotos de personas generadas** como avatares, incluidos los visitantes en portería | 04, 15, 17 | Iniciales; en portería, sin foto (F4: no se pide foto) |
| **Raya gruesa de color** a la izquierda o abajo de las tarjetas | `border-l-4` (22), `border-b-4` (9); 15, 17 | Jerarquía con tipografía y espacio |
| **Íconos dentro de cuadrados de color pastel** | 04, 15, 17 | Ícono solo, o sin ícono |
| **Píldoras en exceso** ("BUDGET VS ACTUAL", "PERFORMANCE", "RESIDENT TENANT") | 25 usos en 11 pantallas | Etiquetas de estado solo cuando hay un estado; lo demás como texto |
| **Mayúsculas con espaciado amplio por todas partes** | `uppercase` (298), `tracking-widest` (143) | Solo encabezados de tabla, y en tamaño legible |
| **Vidrio esmerilado** (`backdrop-blur`) y degradados | 23 usos en 15 pantallas; 13 degradados | Solo en el encabezado fijo, si hace falta; sin degradados |
| **Tres tarjetas iguales en fila** debajo de una cabecera oscura | 15 (dashboard) | Lo que la administradora necesita primero: pendientes por conjunto (A0) |
| **Sombras distintas en cada caja**, además de bordes y radios | 7 variantes de sombra | Una sola separación por superficie; sombra solo en lo que flota |
| **Botón flotante "+"** sin etiqueta | 15 | Acción con texto en la cabecera de la sección |
| **Gráfica vacía** con barras sin datos | 15 | Estado vacío con texto, o sin gráfica |
| **Tipografía `Material Symbols` de trazo genérico** | 57 cargas | Una familia de íconos elegida, con un solo grosor |

**Lo que sí funciona y se conserva:**
- El azul noche con el esmeralda da **confianza y sobriedad**, y sirve para un producto de dinero.
- Las tablas son limpias.
- Las cifras grandes del estado de cuenta (17) son legibles.
- La estructura de barra lateral y encabezado es clara.
- El orden de los formularios de visitante (04) es simple.

## 5. Propuesta de base para la marca Rexi
**Recomendación: base Stitch (azul noche + esmeralda), depurada.**
- Es la fuente más completa (30 pantallas), con color coherente por dentro y la más sobria, como pidió el brief.
- El teal del repo tiene problemas de contraste (T6) y solo existe en mockups de baja fidelidad.
- **Tipografía:** Manrope en títulos e Inter en texto, como en Stitch. Manrope le da carácter a las cifras y los títulos sin perder seriedad. **[Alternativa: solo Inter]**, más neutra, si prefieres.
- **Color con intención:**
  - azul noche para la marca y la acción principal;
  - esmeralda solo para estados positivos de dinero y acceso (pagado, autorizado);
  - ámbar para advertencias;
  - rojo para errores y "No autorizado".
- **Se reducen los 47 colores de Material** a unos 20 tokens con nombre semántico (`tokens/tokens.json`).
- **Íconos:** una sola familia con un solo grosor; se elige al construir los componentes.
- **Solo modo claro** en el MVP 1.

Los tokens propuestos están en `03-design-build/tokens/tokens.json`, en formato DTCG, con el origen de cada valor y lo que cambia frente a Stitch.

## 5b. Decisión del CEO (2026-12-11) · ✅
- **Base Stitch depurada:** azul noche (principal) + esmeralda (secundario).
- **Tipografía:** Manrope en títulos e Inter en texto.
- **Paleta mínima, depuración rigurosa:** principal, secundario y terciario (ámbar, solo advertencias), más el rojo como señal de error. Todo lo demás es neutro.
- **Estados:** los normales van como texto; solo las excepciones llevan etiqueta de color.
- **Tailwind solo como motor**, sin su paleta, fuentes, radios, sombras ni íconos por defecto.

`tokens.json` y `preview.html` ya reflejan esta decisión.

## 6. Stack del prototipo (para confirmar con ingeniería en 3b)
El repo de Rexi propone **React 19 + Next.js 15 + TypeScript + Tailwind v4 + shadcn/ui (Radix)**, con React Hook Form + Zod, TanStack Table y qrcode.react (`docs/architecture/frontend.md`).
- Para el prototipo propongo **el mismo stack**, para que lo que diseñemos en código lo aproveche ingeniería.
- Los tokens van como variables CSS en el `@theme` de Tailwind v4.
- Los componentes de shadcn se ajustan a nuestros tokens y no se usan tal como vienen; en particular, **los íconos de Lucide por defecto se cambian** (§9).

El CLAUDE.md dice "React + Vite". Si usamos Next.js, hay que actualizarlo. **[Supuesto: confirmar]**

## No verificado
- No miré a ojo las 57 pantallas: revisé 3 capturas y el resto por conteo de código.
- El conteo de componentes es heurístico.
- El contraste se midió en los pares principales, no en todas las combinaciones.
