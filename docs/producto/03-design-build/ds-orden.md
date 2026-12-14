# Orden del sistema de diseño — propuesta

> Etapa 3, paso 6. **Aprobado el 2026-12-12**: O1–O8, decisiones 1 A y 2 A.
>
> Este proyecto no tiene librería en Figma: el sistema vive en código. Está en `prototype/src/components/ui`, en el catálogo `/componentes` y en `design-system.md`. Ordenarlo significa tres cosas:
> - cada pieza tiene su nivel;
> - cada pieza aparece en el catálogo con todos sus estados;
> - ninguna pantalla repite una pieza ni usa valores sueltos.

## 1. Inventario por nivel

Hay 41 piezas. El número entre paréntesis es en cuántos archivos se usa.

| Nivel | Sección | Piezas |
|---|---|---|
| **Átomos** | Botones | `Button` (52), `ButtonLink` (61) |
| | Selección | `Checkbox` (14), `Radio` (12), `Switch` (2) |
| | Estado | `Status` (11), `Tag` (8), `Chulo` (3) |
| | Carga | `Skeleton` (20) |
| | Ayuda | `Tooltip` ⚠️ nuevo, sale de `StatusTip` y del ícono «Importante» de comunicados |
| **Moléculas** | Campos | `Field` (40), `Select` (18), `TextArea` (13), `MoneyField` (3), `FileField` (7), `Combobox` (7) |
| | Elección | `ChoiceTile` (2), `Segmented` (12) |
| | Mensajes | `Banner` (56), `StatusTip` (5), `EmptyState` (28) |
| | Progreso | `Steps` (3), `Progreso` (3), `CifraQueCambia` (2) |
| | Datos | `Datum` (16), `Pagination` (15) |
| **Organismos** | Tablas | `DataTable` (42) |
| | Superposiciones | `Dialog` (20), `UndoToast` (12) |
| | Barras | `ActionBar` (21) |
| | Calendario | `Calendario` (1) |
| | Portería | `GuardResult` (2) |
| | Estados de sistema | `SinConexion` (13), `TiempoAgotado` (29), `ResultadoIncierto` (8), `ErrorAccion` (16), `NoExiste` (3) |
| **Plantillas** | Marcos | `Shell` (administradora, residente y portería), `MenuMovil`, `PageTitle` (52), `Panel` (34) |
| **Solo prototipo** | No pasan a producción | `StateBar`, selector de rol del residente, `Vibrar` (es lógica: la usa `GuardResult`) |

## 2. Lo que hay que corregir

| # | Hallazgo | Corrección |
|---|---|---|
| O1 | **Faltan 14 piezas en el catálogo:** `ButtonLink`, `Calendario`, `ChoiceTile`, `Skeleton`, `Tag`, `MoneyField`, los 6 estados de sistema, `Chulo` y `CifraQueCambia`. | Agregarlas con todos sus estados. |
| O2 | **El catálogo no sigue niveles.** Hoy va como una lista suelta, de «Tipografía» a «Barra de acciones». | Reordenarlo en Fundamentos, Átomos, Moléculas, Organismos y Plantillas, con un índice. Cada pieza muestra variantes, tamaños y estados: normal, hover, presionado, foco, deshabilitado, cargando y error, según aplique. |
| O3 | **`Status` y `Tag` usan `text-xs` y `text-sm` sueltos**, fuera de la escala `type-*`. | Pasarlos a `type-caption` y `type-body-sm`. |
| O4 | **Hay dos piezas de dato:** `Dato` en Comprobantes repite `Datum`. | Usar `Datum`. |
| O5 | **Hay dos tooltips:** el ícono «Importante» de comunicados copia el de `StatusTip`. | Crear el átomo `Tooltip` y que ambos lo usen. |
| O6 | **Quedan anchos sueltos:** el diálogo usa `w-[480px]`, el vacío `max-w-[360px]` y el catálogo `max-w-[640/720/1280px]`. | Pasarlos a tokens: `max-w-dialog`, `max-w-empty` y los `max-w-reading`, `porteria` y `content` que ya existen. |
| O7 | **Hay una cabecera de sección repetida:** título, descripción y acción en Mi hogar. | Dejarla como molécula solo si se repite. Hoy está en una sola pantalla, así que se queda local y se anota en el catálogo como candidata. |
| O8 | **Faltan la ficha de cada pieza y el nivel en el nombre.** | En `design-system.md`, una ficha corta por pieza: nivel, para qué sirve, variantes, estados y reglas, con nombres como `Átomos/Button`. |

## 3. Decisiones (aprobadas: A y A)

1. **Carpetas por nivel en el código.**
   - **A (recomendada):** dejar `components/ui` plano y marcar el nivel en el catálogo y en la ficha. Así no cambian las rutas de importación de unas 100 pantallas, y quien desarrolle encuentra cada pieza por su nombre.
   - **B:** mover a `ui/atomos`, `ui/moleculas`, `ui/organismos` y `ui/plantillas`.
2. **Librería en Figma.**
   - **A (recomendada):** no hacerla ahora. El código es la fuente y el handoff sale del prototipo. La librería se arma, si hace falta, después del paso 7, con los tokens ya exportados.
   - **B:** armarla en este paso, con componentes y variantes en Figma. Toma bastante más tiempo.
