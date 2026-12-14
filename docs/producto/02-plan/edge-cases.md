# Casos borde y estados que faltan — Conjunto360 · MVP 1

> **Inventario del 2026-12-11** (paso 4 de la etapa 3). Tres agentes compararon el código de las 65 pantallas con:
> - Las tablas de casos borde de F1 a F9.
> - `journey-sim.md` (§3 y §4).
> - Los estados base del proceso: vacío, error, sin conexión, tiempo agotado, permisos y cargando.
>
> Solo se listan estados con fuente. Lo que no la tiene va como *Supuesto*.
> - ⚠️ = falta dibujarlo.
> - 🔒 = depende de una decisión de la líder de diseño.
>
> Lo que ya existe está en la barra de estados de cada pantalla.

> **Aprobado el 2026-12-12.** E7 y E10 quedan fuera del MVP (✖): una sola administradora con acceso total y sin acciones «en nombre de».

## Patrones compartidos (se resuelven una vez)

| # | Patrón | Dónde falta | Cómo se ve |
|---|---|---|---|
| E1 ⚠️ | **Error al ejecutar una acción** (validar, aprobar, rechazar, registrar, anular, generar, enviar, revocar, reenviar, restablecer PIN, bloquear, retirar, cancelar, extender, reabrir). Hoy solo se cubre el error al **cargar**. | Casi todos los diálogos y barras de acción | Banner de error dentro del diálogo o sobre la barra de acciones. El diálogo no se cierra, los datos se conservan y hay «Reintentar». |
| E2 ⚠️ | **Tiempo agotado.** No existe en ninguna pantalla. | Lecturas: todas. Acciones que no se deben repetir: invitar, cambiar propietario, aprobar en lote, crear vigilante, publicar, generar y enviar cuotas, confirmar importación. | **Lectura:** «Tardó más de lo normal», con «Reintentar». **Acción:** «No sabemos si se guardó. Revisa [lista] antes de reintentar», sin reintento directo. |
| E3 ⚠️ | **Trabajo largo:** importar, enviar recibos, PDF del informe. | Importar, Generar cuotas, Informe de asamblea | Progreso «Leyendo fila 1.200 de 3.000» o «Enviando 40 de 120». Después de unos 10 s, «Sigue generándose…» con «Cancelar». |
| E4 ⚠️ | **Sin conexión en el residente.** Hoy es el mismo estado que «Error». | Inicio, Visitantes, Vehículos, Mi hogar, Reservas, Comunicados, PQRS, Ingresar | Franja «Sin conexión. Datos de las 9:40» con la lista guardada. Las acciones que escriben quedan deshabilitadas. |
| E5 ⚠️ | **Sin conexión en portería**, fuera de Buscar. En Adentro, «error» oculta la lista, y eso contradice F9 («portería sigue»). | Adentro, Encomiendas, Nueva encomienda, Bitácora, Ingreso | Lista descargada con «Actualizada a las 9:40». Salidas y entregas en cola, con su ícono. «3 registros esperan conexión». |
| E6 ⚠️ | **Permisos del residente por rol** (tabla de F6): propietario que no vive y arrendatario. Solo Inicio los respeta. | Visitantes, Vehículos, Reservas, PQRS nueva, Invitar arrendatario, Paz y salvo, Más | Más oculta lo que el rol no usa. Si se entra por la URL: vacío explicativo («Solo quien vive en la unidad registra visitantes»), sin el botón de crear. |
| E7 ✖ | **Permisos de la administradora (Ver o Editar por módulo).** No está definido en ningún documento del proyecto: `screens.md` A8 solo dice «Usuarios y roles». | Las 29 pantallas de la administradora | Si se aprueba: `SinPermiso` compartido (módulo sin acceso: fuera del menú, y por URL, «No tienes acceso» con «← Volver»), y una prop `soloLectura` que quita acciones y formularios. |
| E8 ⚠️ | **Recurso que no existe** (enlace viejo o id inválido). | QR de visita, Unidad, Comunicado | «Esta visita ya no existe» (o el recurso que sea) con «Volver», en vez del 404 genérico. |
| E9 ⚠️ | **Mora con comprobante en validación** (H04). Mi cuenta ya lo resuelve, pero las pantallas bloqueadas no. | Visitante nuevo, Reserva nueva | Banner informativo «Tu comprobante está en validación. Mientras tanto puedes registrar», sin bloqueo. |
| E10 ✖ | **«En nombre de» la unidad** (M02). La administradora registra vehículo, reserva o PQRS por un residente. | Ficha, Vehículos, Reservas, PQRS | Acción secundaria en cada módulo, con unidad y canal. |

## Administradora

| Ruta | Faltan ⚠️ | Fuente |
|---|---|---|
| `/administradora` (Panel) | **Ninguno de sus estados existe:**<ul><li>cargando</li><li>error por tarjeta</li><li>conjunto nuevo sin datos</li><li>«Nada por atender»</li><li>aviso fijo de estructura incompleta</li><li>comprobantes con N días sin validar</li><li>visitas vencidas sin salida</li><li>encomiendas sin recoger</li></ul> | base, F1 (A1), H04, M08, M13 |
| `/conjuntos/datos` | <ul><li>Aviso de presupuesto cambiado a mitad de año</li><li>Cargando los datos actuales</li></ul> | F2 |
| `/cuotas/generar` | <ul><li>E1 al generar o enviar</li><li>E3 al enviar muchos recibos</li><li>Aviso de presupuesto cambiado en la vista previa</li><li>El enlace de «Estructura incompleta» lleva a estructura aunque falte el presupuesto: debe ir a Datos del conjunto</li></ul> | base, F2, H11 |
| `/cuotas/comprobantes` | <ul><li>Tercera opción «En espera de verificar en el banco»</li><li>Antigüedad en rojo cuando pasa de N días</li><li>E1 en el diálogo</li></ul> | B09, H04 |
| `/cuotas/estado-de-cuenta` | <ul><li>Anulación que devuelve la mora: el aviso debe decir que vuelven los bloqueos y que se avisa al residente</li><li>E1 al registrar o anular</li></ul> | B10 |
| `/estructura` | <ul><li>Conjunto con cuota fija (sin suma de coeficientes)</li><li>Filas pendientes de la última importación</li><li>Presupuesto sin definir</li></ul> | F1, H11 |
| `/estructura/importar` | <ul><li>E3 con progreso</li><li>Conexión caída sin volver a elegir el archivo</li><li>E1 al confirmar</li><li>Cuota fija con coeficiente opcional</li></ul> | F1 |
| `/estructura/unidad` | <ul><li>Aviso de descuadre al guardar a mano</li><li>Coeficiente opcional con cuota fija</li><li>E8 cuando la unidad no existe</li></ul> | H10, F1 |
| `/reglas` | <ul><li>E1 al guardar</li><li>Al desactivar, el aviso dice cuántas unidades se desbloquearon</li></ul> | F9a |
| `/informes/asamblea` | E3 en el PDF | base |
| `/residentes/ficha` | <ul><li>Contrato por vencer y en días de gracia</li><li>Sin cuenta porque no aceptó la autorización de datos (hoy dice «no tiene correo»)</li><li>Secciones de vehículos, familia, visitantes y estado de cuenta</li><li>E1 al reenviar o revocar</li></ul> | F6 T6/T7/C3x, `screens.md` A3 |
| `/residentes/cambiar-propietario` | <ul><li>Cargando</li><li>Paz y salvo en el resumen</li><li>Comprador sin correo</li><li>E2 al confirmar</li></ul> | base, H06, F6 |
| `/residentes`, `/residentes/nuevo`, `/porteria/nuevo`, `/comunicados/nuevo` | <ul><li>E2 en acciones que no se deben repetir</li><li>Adjunto inválido (*Supuesto*: límites)</li><li>Cargando en edición</li></ul> | base |
| `/vehiculos` | <ul><li>Filtro por fecha</li><li>Falla parcial del lote («Se aprobaron 8 de 10»)</li><li>Columna «Registrado por» (importación)</li></ul> | F3, M16 |
| `/vehiculos/detalle` | <ul><li>Dado de baja como escenario</li><li>Sin parqueadero asignado</li><li>Reenviado tras corrección</li><li>Baja automática por salida del arrendatario</li><li>Placa con formato no estándar</li><li>E1</li></ul> | F3, M17 |
| `/porteria` | E1 al restablecer el PIN o dar de baja (nunca mostrar un PIN que no se guardó) | base |
| `/reservas` | <ul><li>Pendiente a menos de 24 h de cancelarse sola, resaltada</li><li>E1</li></ul> | F7, B04 |
| `/zonas`, `/zonas/editar`, `/comunicados/detalle` | <ul><li>E1</li><li>Cargando en edición</li></ul> | base |
| `/pqrs/detalle` | <ul><li>Cerrada (por el residente o sola a los 5 días)</li><li>Cerrada por fin de contrato</li><li>Recibida a tiempo, sin alerta</li></ul> | F8b |

## Residente

| Ruta | Faltan ⚠️ | Fuente |
|---|---|---|
| `/residente/inicio` | <ul><li>Escenario **en mora** que se pueda elegir, con lo bloqueado</li><li>Aviso 5 días antes del bloqueo</li><li>E4</li></ul> | `screens.md` decisión 5, F9a |
| `/residente/mi-cuenta` | <ul><li>E1 al subir el comprobante</li><li>Arrendatario sin paz y salvo</li><li>Pago anulado que devuelve la mora</li><li>Detalle y recibo de la cuota</li></ul> | F6, B06, B10, `screens.md` C2 |
| `/residente/visitantes`, `/vehiculos`, `/pqrs/nueva`, `/reservas/nueva` | E6 (propietario que no vive) | F6 |
| `/residente/visitantes/nuevo` | <ul><li>E9</li><li>Cupos para otro día («Se confirma al llegar»)</li><li>Sin cupos («Tu visita entra a pie»)</li></ul> | H04, B07, F4 |
| `/residente/visitantes/[id]` | <ul><li>Cargando y error</li><li>E1 al cancelar o extender</li><li>E8</li></ul> | base |
| `/residente/vehiculos/nuevo` | «Mi placa tiene otro formato» (hoy queda en bucle) | M17 |
| `/residente/hogar` | Arrendatario invitado sin activar | F6, H01 |
| `/residente/hogar/arrendatario` | <ul><li>E6: un arrendatario abre la ruta</li><li>Ya hay arrendatario vigente (*Supuesto*)</li></ul> | F6 |
| `/residente/reservas/nueva` | <ul><li>E9</li><li>E1 al guardar</li><li>Cargando el calendario</li></ul> | H04 |
| `/residente/pqrs/detalle` | E1 al reabrir o confirmar | base |
| `/residente/mas` | Variante por rol (E6) | F6 |
| `/residente/activar` | <ul><li>Enlace ya usado o cuenta activa (*Supuesto*)</li><li>Correo que ya existe: se agrega la unidad</li></ul> | M01 |
| `/residente/ingresar` | <ul><li>**Crear la contraseña nueva desde el enlace de recuperación**</li><li>Enlace de recuperación vencido</li></ul> | `screens.md` C0, F6 |
| `/residente/comunicados/detalle` | E8 | base |

## Portería

| Ruta | Faltan ⚠️ | Fuente |
|---|---|---|
| `/porteria` (Buscar) | <ul><li>Corregir entrada o salida mal registrada (con motivo)</li><li>Visitas esperadas hoy al buscar por unidad</li><li>E2 del servidor, distinto de sin conexión, con «Usar lista descargada»</li><li>Placa de visita que es de la misma unidad</li></ul> | F5, M10, M03, M04 |
| `/porteria/adentro` | E5 (hoy el error oculta la lista) | F9, H08 |
| `/porteria/bitacora` | <ul><li>Filtros por hora y tipo en la columna</li><li>Tipos «Corrección» y «Urgencia»</li><li>Pendientes por sincronizar</li></ul> | F5, F9 |
| `/porteria/encomiendas` | <ul><li>E5</li><li>Código bloqueado tras N intentos (*Supuesto*)</li></ul> | F9, M12 |
| `/porteria/encomiendas/nueva` | Guardada sin conexión (en cola) | F9 |
| `/porteria/ingreso` | Ingreso sin conexión (*Supuesto de ingeniería*) | F9b/F9c |

## Notas de la barra de estados

- `visitantes/[id]` y `residente/mas` no tienen barra de estados. Se les agrega.
- `baseStates` no trae «Tiempo agotado» ni «Sin conexión». Se agregan como opciones donde aplican (E2, E4 y E5).

## Resultado (2026-12-12)

Todos los estados ⚠️ de esta lista están dibujados en el prototipo. Cada uno se elige desde la barra de estados o de escenario de su pantalla.

- **Piezas compartidas:** `components/ui/Estados.tsx`, con `SinConexion`, `TiempoAgotado`, `ResultadoIncierto`, `ErrorAccion`, `NoExiste` y `Progreso`. En la barra de estados se agregaron las opciones `sinConexion`, `tiempoAgotado` y `errorAccion`.
- **Roles del residente (F6):** `residente/rol.tsx`, con el selector «Rol» y el vacío por rol.
- **Se resolvió distinto a la lista:**
  - Los filtros de la bitácora van como dos selectores sobre la tabla, porque el encabezado de `DataTable` solo acepta texto.
  - «Esperadas hoy» usa la unidad A-101 de los datos de ejemplo.
  - El menú inferior del residente sigue mostrando Visitantes y Reservas al propietario que no vive. Si entra por ahí, ve el vacío por rol.
  - Los errores al ejecutar aparecen al tocar la acción, no al cargar la pantalla.
- ***Supuestos* nuevos** (marcados en el código):
  - 5 días para resaltar un comprobante sin validar.
  - 3 intentos del código de retiro.
  - El enlace de recuperación dura 1 hora.
  - Adjuntos PDF, JPG o PNG de hasta 10 MB.
  - El bloqueo por mora entra el 16 de diciembre.
  - El ingreso sin conexión solo funciona en un equipo donde ya se ingresó.
- **Capturas:** `03-design-build/direccion-visual/estados/`.
