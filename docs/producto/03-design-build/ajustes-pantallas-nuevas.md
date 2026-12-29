# Ajustes pendientes de las pantallas nuevas (PR #46 a #86)

Pedido del CEO, 2026-12-29: hay errores de diseño y de jerarquía en la ubicación de algunos campos. Revisión de las 19 pantallas nuevas sobre `main` (`0bced05`), a 1280 y 390 px, con los datos de ejemplo. Casi todas las listas estaban vacías: falta repetir la revisión con datos, y revisar los diálogos y formularios por dentro.

**Lo que está bien:** colores, tipografía y componentes del sistema; ninguna pantalla se sale de su ancho.

## Decidido por el CEO
- PQRS, Mantenimiento y Novedades **siguen separadas**, aunque se parezcan: son cosas distintas según el perfil que las ve (2026-12-29).

## Por corregir
Prioridad: **1** confunde o puede causar un error; **2** rompe la jerarquía o un patrón aprobado; **3** detalle.

| # | P | Dónde | Qué pasa | Ajuste |
|---|---|---|---|---|
| 1 | 1 | Administradora › Mantenimiento | «Estado» y «Zona» quedan a distinta altura: la ayuda «Elige una zona para ver su historial.» empuja el campo. «Nueva solicitud» va en la misma fila que los filtros | Filtros en `BarraLista` + `Filtrar`, alineados arriba; la ayuda, fuera de la fila; la acción principal, en el encabezado |
| 2 | 1 | Multas, Gastos, Mantenimiento, Encuestas, Extraordinarias, Documentos, Novedades | Decidir o guardar no ofrece «Deshacer» ni un aviso de que quedó hecho | `Toast` al guardar y `UndoToast` en las decisiones, como en comprobantes y vehículos |
| 3 | 2 | Administradora › Gastos y Multas | Filtros apilados, uno por fila y a todo el ancho: empujan la tabla hacia abajo | `BarraLista` + `Filtrar` en una línea (patrón del 2026-12-14) |
| 4 | 2 | Administradora › Gastos, Extraordinarias, Documentos, Encuestas, Mantenimiento | La acción principal cambia de lugar en cada pantalla: bajo el aviso, bajo los filtros o entre ellos | Siempre en el encabezado, con `aside` de `PageTitle` |
| 5 | 2 | Administradora › Gastos | «Total de gastos registrados» y «Agregar categoría» compiten con la lista | Total como cifra del resumen; «Agregar categoría», dentro de Presupuesto |
| 6 | 2 | Administradora › Multas | «Por aprobar: 1» es un texto suelto entre los filtros y la tabla | Aviso o filtro rápido que lleve a las que esperan decisión |
| 7 | 2 | Menú de la administradora | «Comunidad» tiene 9 entradas y el menú ya no cabe en 900 px de alto | Reagrupar; propuesta por hacer |
| 8 | 2 | Portería en celular | 6 destinos: a 390 px solo se ven 3 y el tercero sale cortado | Dejar los de uso continuo y llevar el resto a «Más»; propuesta por hacer |
| 9 | 2 | Residente › Más | 10 opciones seguidas, sin grupos | Agrupar, por ejemplo: Mi hogar, Pedir o reportar, Conjunto |
| 10 | 2 | Notificaciones | «Bandeja» y «Qué te avisamos en la app» son más débiles que el texto de sus tarjetas. La administradora ve avisos de residente («Entregan tu encomienda») | Título de sección (`type-title-3`); cada perfil, solo sus avisos |
| 11 | 3 | Menú | «Cuotas» y «Cuotas extraordinarias» usan el mismo ícono | Un ícono para cada una |
| 12 | 3 | Notificaciones | En el menú queda marcado «Inicio» | No marcar ninguna entrada |
| 13 | 3 | Residente › Multas y Mantenimiento; Portería › Multas | El título de la página se repite en el panel de abajo («Proponer multa») | Dejar uno solo |

## Hecho
- Menú de perfil bajo el avatar (datos, contraseña, idioma y cerrar sesión), 2026-12-29. Antes no había forma de cerrar sesión desde la app.
