# Ajustes pendientes de las pantallas nuevas (PR #46 a #86)

Pedido del CEO, 2026-12-29: hay errores de diseño y de jerarquía en la ubicación de algunos campos. Revisión de las 19 pantallas nuevas sobre `main` (`0bced05`), a 1280 y 390 px, con los datos de ejemplo. Casi todas las listas estaban vacías: falta repetir la revisión con datos, y revisar los diálogos y formularios por dentro.

**Lo que está bien:** colores, tipografía y componentes del sistema; ninguna pantalla se sale de su ancho.

## Decidido por el CEO
- PQRS, Mantenimiento y Novedades **siguen separadas**, aunque se parezcan: son cosas distintas según el perfil que las ve (2026-12-29).

## Por corregir
Los 13 puntos de la primera revisión están hechos. Falta repetirla con datos reales y dentro de los diálogos y formularios.

## Hecho
- Menú de perfil bajo el avatar (datos, contraseña, idioma y cerrar sesión), 2026-12-29. Antes no había forma de cerrar sesión desde la app.
- (1) Mantenimiento: «Zona» y «Filtrar» en una línea, la ayuda fuera de la fila y la acción principal de cada pestaña en el encabezado, 2026-12-29.
- (2) Multas, Gastos, Mantenimiento, Encuestas, Extraordinarias, Documentos y Novedades: aviso al guardar y «Deshacer» en las decisiones, 2026-12-29. No tienen «Deshacer» y piden confirmación: anular una multa, cerrar o cancelar una encuesta, cancelar una extraordinaria y retirar una tarea preventiva. Reasignar una solicitud tampoco lo tiene: se vuelve a asignar.
- (3) Gastos y Multas: filtros en una línea con `BarraLista` y «Filtrar», 2026-12-29. Salían apilados porque usaban `sm:`, que no existe en el sistema: los puntos de quiebre son `tablet:` y `desktop:`.
- (4) Gastos, Extraordinarias, Documentos y Encuestas: la acción principal, siempre en el encabezado, 2026-12-29. En Gastos cambia con la vista; el reporte no tiene.
- (5) Gastos: el total es la cifra del resumen (no sale con el filtro «Anulado», que siempre daría $ 0) y «Agregar categoría» pasa a Presupuesto, 2026-12-29.
- (6) Multas: aviso con las que esperan decisión y el botón «Ver por aprobar», 2026-12-29.
- (7, 11) Administradora: menú con cinco grupos que se pliegan, con solo el grupo en uso abierto (Finanzas, Solicitudes y multas, Comunidad, Acceso y reservas, Conjunto), aprobado por el CEO, 2026-12-29. Cuotas extraordinarias tiene su propio ícono.
- (8) Portería en celular: barra inferior con Buscar, En el conjunto, Encomiendas y «Más» (Novedades, Multas y Bitácora), aprobado por el CEO, 2026-12-29. Que esas tres se usen menos es *Supuesto*. Desde tableta se ven los seis arriba.
- (9) Residente › Más: tres grupos (Mi unidad, Pedir o reportar, El conjunto), aprobado por el CEO, 2026-12-29.
- (12) Notificaciones ya no marca «Inicio» en el menú, 2026-12-29.
- (10) Notificaciones: títulos de sección con `type-title-3` (usaban `type-title`, que no existe en el sistema). Cada perfil configura solo los avisos que le pueden llegar, y la administradora tiene sus propios textos (*Supuesto*), 2026-12-29.
- (13) Portería › Multas: el panel ya no repite «Proponer multa», 2026-12-29. En Residente no se repetía a la vista: es el nombre de la tabla para lectores de pantalla, y se queda.
