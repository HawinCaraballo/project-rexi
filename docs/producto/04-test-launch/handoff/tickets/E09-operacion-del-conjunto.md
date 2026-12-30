# E09 Operación del conjunto: reglas, vigilantes y portería sin conexión

> Sale de `02-plan/flows/F9-operacion-del-conjunto.md` (aprobado el 2026-12-11; F9a reglas, F9b vigilantes y turnos, F9c portería sin conexión). Superficies A (A8) y B (B0, B1, B4).
> Pruebas que atiende: **S2** (portería registra en segundos, también sin internet) y **S6** (la administradora controla las reglas sin riesgo legal). Resuelve **P5** y **P7**.
> Criterios de aceptación: `E09-operacion-del-conjunto.feature`. Reglas transversales: `E00-transversal.md`.
> Datos de ejemplo: `prototype/src/app/administradora/reglas/datos.ts` (reglas e historial inventado), `administradora/porteria/datos.ts` (5 vigilantes y 5 turnos inventados, PIN temporal de ejemplo) y `data/escenarios.ts` (A-303, B-102 y B-404 con 2 cuotas vencidas; A-502 y B-201 con 1).

**Reglas de fondo** (*Fuente:* F9, `brief.md`, `STATUS.md` › Registro de decisiones):
- Las reglas con riesgo legal vienen **apagadas**. Activarlas pide confirmar que el reglamento las prevé, y la de datos personales pide además la autorización de los residentes.
- Al residente **nunca** se le niega la entrada. Las urgencias (salud, policía, bomberos) entran siempre.
- Cada vigilante tiene su usuario y su PIN. Todo lo que registra queda a su nombre. La bitácora no se edita ni se borra.

**Almacén de la demo:** las reglas y los vigilantes viven en el estado de cada pantalla, no en `lib/demo/store.ts`; los registros de portería sí (`eventos`). Los endpoints son *Supuesto*.

---

## CU-1.09.01 Ver las reglas del conjunto
**Como** administradora **quiero** ver todas las reglas por categoría, con su riesgo y a quién afectan hoy **para** decidir sin sorpresas.

- **Pantalla:** A8 Reglas del conjunto.
- **Referencia de diseño:** prototipo `/administradora/reglas`; componente `03-design-build/prototype/src/app/administradora/reglas/Reglas.tsx` (catálogo en `reglas/datos.ts`); estados en `04-test-launch/handoff/states-edge-cases.md` › «Reglas del conjunto».
- **Reglas:** categorías Accesos, Mora, Reservas, Vehículos y Avisos. Las de riesgo alto dicen «Con riesgo legal. Viene apagada.». Las de mora dicen a cuántas unidades afectan hoy. Los nombres de las reglas de mora son únicos en todo el producto. *Fuente:* F9a, `correcciones-plan.md` › B4.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/reglas` → reglas con `activa`, `riesgo`, `valor` y `afectadasHoy[]`.

## CU-1.09.02 Activar o desactivar una regla sin riesgo
**Como** administradora **quiero** prender o apagar una regla simple con un toque y poder deshacer **para** ajustar la operación sin trámites.

- **Pantalla:** A8 Reglas del conjunto.
- **Referencia de diseño:** `Reglas.tsx` › `cambiar`.
- **Reglas:** cambio inmediato, aviso con «Deshacer» y registro en el historial. *Fuente:* F9a.
- **Dependencias:** CU-1.09.01.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `PATCH /conjuntos/{id}/reglas/{reglaId}` con `{ activa }` → crea la entrada del historial.

## CU-1.09.03 Activar una regla de mora o con riesgo legal
**Como** administradora **quiero** ver la advertencia, a quién afecta y desde cuándo antes de activar una regla de mora **para** no aplicar algo ilegal ni sorprender a los residentes.

- **Pantalla:** A8 Reglas del conjunto, diálogo de confirmación.
- **Referencia de diseño:** `Reglas.tsx` (diálogo «¿Activar «…»?»).
- **Reglas:** *Fuente:* F9a, `edge-cases.md` › `/reglas`, `STATUS.md` › 2026-12-11 (F9 aprobado).
  - Advertencia legal en palabras simples.
  - Vista previa: unidades afectadas hoy y fecha desde la que aplica (hoy + días de aviso).
  - Riesgo alto: confirmar «El reglamento del conjunto prevé esta regla». La nota de mora en portería pide además la autorización de los residentes (Ley 1581).
  - Las visitas que ya están adentro siguen; las reservas ya hechas se mantienen.
  - La nota de mora en portería nunca muestra el monto.
  - El cambio queda en el historial con el nombre, la hora y la confirmación.
- **Dependencias:** CU-1.09.01, E02 (cuotas vencidas).
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `PATCH /conjuntos/{id}/reglas/{reglaId}` con `{ activa: true, confirmaReglamento, confirmaAutorizacion }`; el servidor rechaza la activación sin las confirmaciones.

## CU-1.09.04 Cambiar un parámetro
**Como** administradora **quiero** cambiar cupos, duraciones y umbrales **para** adaptar las reglas al reglamento del conjunto.

- **Pantalla:** A8 Reglas del conjunto.
- **Referencia de diseño:** `Reglas.tsx` (selects de parámetros y diálogo «¿Aplicar desde …?»).
- **Reglas:** *Fuente:* F9a.
  - Parámetros: cupos de parqueadero para visitantes (0 a 12), duración máxima de una visita (4, 8, 12 o 24 horas), cuotas vencidas para bloquear (1, 2, 3, 4 o 6) y aviso antes de un bloqueo (3, 5, 8 o 10 días).
  - Cambiar «Cuotas vencidas para bloquear» con reglas de mora activas pide confirmar con la vista previa: de cuántas a cuántas unidades, a cuáles se suma y que a las que salen se les levantan los bloqueos de inmediato.
  - Si un cambio falla, la regla sigue como estaba.
- **Dependencias:** CU-1.09.01.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `PATCH /conjuntos/{id}/reglas/{reglaId}` con `{ valor }`; `GET /conjuntos/{id}/reglas/vista-previa?cuotas=1`.

## CU-1.09.05 Historial de reglas
**Como** administradora o revisor fiscal **quiero** ver quién cambió cada regla y cuándo **para** rendir cuentas ante la asamblea.

- **Pantalla:** A8 Historial de reglas.
- **Referencia de diseño:** prototipo `/administradora/reglas/historial`; componente `administradora/reglas/historial/Historial.tsx` (datos en `reglas/datos.ts`).
- **Reglas:** solo lectura; no se edita ni se borra (E00, CU-1.00.05).
- **Dependencias:** CU-1.09.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/reglas/historial?pagina=`.

## CU-1.09.06 Aplicar los bloqueos por mora
**Tarea** `@backend`

- **Qué hace:** una tarea diaria decide qué unidades tienen bloqueos por mora según las reglas activas y el umbral de cuotas vencidas, y avisa al residente los días configurados antes de aplicar. *Fuente:* F9a, F2 (bloqueos suspendidos), `brief.md`.
- **Reglas:**
  - El bloqueo aplica desde hoy + días de aviso (con 5 días, desde el 16 dic).
  - Un comprobante en validación suspende los bloqueos de su unidad; si se rechaza, vuelven (E02, CU-1.02.08).
  - Al quedar al día, los bloqueos se quitan de inmediato. Al desactivar la regla, también.
  - El residente nunca queda sin entrar; las urgencias entran siempre y portería registra el motivo.
  - Las visitas en curso siguen; el bloqueo aplica a las entradas nuevas. Las reservas ya hechas se mantienen.
- **Dependencias:** CU-1.09.03, E02.

> **Decisión del CEO con Hawin (2026-12-29):** la administración crea las cuentas de su equipo, administradores y porteros, en A8 Usuarios. El portero ingresa con **correo y contraseña o con usuario y PIN**; el administrador, solo con correo y contraseña. Donde CU-1.09.07 a .09 dicen «sin correo», manda esta nota. Hecho con `api/v1/complexes/{id}/users` (crear, `reset-password`, `reset-pin`, `deactivate`, `activate`) y `api/v1/auth/pin`, `first-pin` y `first-password`.

## CU-1.09.07 Crear un vigilante
**Como** administradora **quiero** crear un usuario por vigilante con un PIN temporal **para** saber quién registró cada entrada.

- **Pantalla:** A8 Usuarios › Nuevo usuario (rol Portería).
- **Referencia de diseño:** `/administradora/usuarios/nuevo?rol=guard`; componente `administradora/usuarios/nuevo/NuevoUsuario.tsx`; estados en `states-edge-cases.md` › «Nuevo usuario».
- **Reglas:** *Fuente:* F9b.
  - Lleva correo e ingresa con él y su contraseña, o con usuario y PIN (2026-12-29). El celular no se usa para ingresar.
  - Usuario = inicial del nombre + primer apellido; si ya existe, se agrega «2».
  - Autorización de datos del vigilante obligatoria.
  - Documento repetido de un vigilante que no está dado de baja: se rechaza.
  - El PIN temporal se muestra una sola vez y se entrega en persona. *Supuesto:* PIN de 6 números (ingeniería confirma el método de ingreso seguro).
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /conjuntos/{id}/vigilantes` (idempotente) → `{ usuario, pinTemporal }`.

## CU-1.09.08 Restablecer el PIN y dar de baja
**Como** administradora **quiero** restablecer el PIN de un vigilante o darlo de baja **para** que nadie entre con un PIN olvidado o ajeno.

- **Pantalla:** A8 Portería (lista de vigilantes).
- **Referencia de diseño:** prototipo `/administradora/porteria`; componente `administradora/porteria/Porteria.tsx`; estados en `states-edge-cases.md` › «A3 | Portería».
- **Reglas:** *Fuente:* F9b.
  - Restablecer: el PIN actual deja de servir y se genera uno temporal. Si está de turno, su sesión se cierra y el turno queda cerrado por restablecer PIN. También desbloquea al bloqueado por intentos.
  - Dar de baja: no vuelve a ingresar; su historial queda en la bitácora. Si está de turno, el turno se cierra.
- **Dependencias:** CU-1.09.07.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /vigilantes/{id}/restablecer-pin`; `POST /vigilantes/{id}/baja`.

## CU-1.09.09 Ingresar a la caseta con PIN
**Como** vigilante **quiero** ingresar con mi usuario y PIN **para** recibir el turno a mi nombre.

- **Pantalla:** B0 Ingreso a portería.
- **Referencia de diseño:** prototipo `/porteria/ingreso`; componente `app/porteria/ingreso/Ingreso.tsx`; estados en `states-edge-cases.md` › «Ingreso a portería».
- **Reglas:** *Fuente:* F9b, `edge-cases.md` › `/porteria/ingreso`.
  - 5 intentos fallidos bloquean al usuario 16 minutos.
  - Primer ingreso: cambia el PIN temporal por uno propio de 6 números, distinto al temporal, sin números iguales ni seguidos.
  - El error no dice si falló el usuario o el PIN.
- **Dependencias:** CU-1.09.07.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /porteria/sesiones` con `{ usuario, pin }`; `POST /porteria/sesiones/pin` con `{ pinNuevo }`.

## CU-1.09.10 Recibir y cerrar el turno
**Como** vigilante **quiero** ver cómo queda la portería al recibir el turno y dejar el resumen al cerrarlo **para** que el relevo no dependa de la memoria.

- **Pantallas:** B0 Ingreso (recibir el turno); B4 Bitácora del turno.
- **Referencia de diseño:** `Ingreso.tsx` (paso «recibir»); `app/porteria/bitacora/Bitacora.tsx`; estados en `states-edge-cases.md` › «Bitácora del turno».
- **Reglas:** *Fuente:* F9b.
  - Al recibir: visitantes adentro, visitas vencidas y encomiendas por entregar. Las vencidas no se sancionan.
  - Si el turno anterior seguía abierto, se cierra con la marca «cerrado por cambio de usuario».
  - La bitácora del turno no se edita ni se borra.
- **Dependencias:** CU-1.09.09.
- **Repos:** `@backend` `@web`.
- **Endpoints:** `GET api/v1/gate/shift`; `POST api/v1/gate/shifts`; `POST api/v1/gate/shifts/{id}/close`; `GET api/v1/complexes/{id}/gate-shifts`.
- **Hecho (2026-12-29), con estos *Supuestos* por confirmar:**
  - «Cambio de usuario» cierra solo el turno abierto en el mismo equipo: dos vigilantes a la vez usan cada uno el suyo (F9b).
  - «Cerrar sesión» no cierra el turno; al volver a ingresar, sigue en él.
  - Un turno olvidado se da por cerrado a las 24 horas.
  - Una falla al consultar el turno no detiene la portería.

## CU-1.09.11 Portería sin conexión
**Como** vigilante **quiero** seguir buscando y registrando cuando se cae internet **para** no detener la entrada del conjunto.

- **Pantallas:** B1 Buscar; B4 Bitácora; B0 Ingreso.
- **Referencia de diseño:** prototipo `/porteria?estado=sin-conexion` y `/porteria/bitacora`; captura `03-design-build/direccion-visual/estados/08-porteria-adentro-sin-conexion.png`; componentes `app/porteria/Buscar.tsx` y `Bitacora.tsx` (`SinConexion` de `components/ui/Estados.tsx`); estados en `states-edge-cases.md` › «B1 | Buscar».
- **Reglas:** *Fuente:* F9c, `STATUS.md` › 2026-12-11.
  - Lista descargada: residentes, vehículos aprobados y QR del día, con la hora de descarga. Sin conexión no se revisan el cupo ni los QR creados después.
  - Lo registrado queda en el equipo con la marca «Sin conexión» o «Por sincronizar» y se sincroniza al volver internet.
  - Sin conexión solo están los vehículos aprobados. Si dice ser residente, el vigilante verifica su documento; el residente nunca queda afuera.
  - Ingreso sin conexión: solo entra quien ya ingresó en ese equipo (*Supuesto*).
- **Dependencias:** CU-1.09.09; búsqueda y registro de E05.
- **Repos:** `@backend` `@web`.
- **Endpoints:** `GET /gate/offline-list`; `POST /gate/offline-events` (hasta 100, idempotente por id local).
- **Cómo quedó (2026-12-29, por aprobar con ingeniería):** pedido del CEO: «podemos registrar cosas, solo decir que una vez coja conexión todo se sube a la nube».
  - Buscar, En el conjunto, Bitácora y Más siguen sin internet: entradas y salidas de vehículos y visitas, registro por llamada, residente con documento a la vista, entrada negada y urgencia. «Deshacer» funciona mientras no ha subido.
  - Al volver internet la cola sube sola, en el orden en que pasó, y la caseta sale del modo sin conexión cuando termina. Nada se rechaza: lo que choca queda para revisión (CU-1.09.12).
  - *Supuesto:* la lista lleva placas aprobadas, visitas de las próximas 12 horas (nombre, placa, código corto y horario) y nombres de unidad. **No lleva residentes**, documentos, teléfonos ni mora: por eso el residente se verifica a la vista y no contra la lista (cambia la regla de F9c). Las visitas de unidades con visitantes bloqueados no van, para no revelar la mora en el equipo.
  - *Supuesto:* se descarga al entrar, cada 15 minutos y tras cada registro; vence a las 12 horas y se borra al cerrar la sesión. La cola no se borra hasta que sube, aunque se cierre la sesión: la sube la sesión siguiente del mismo conjunto, a nombre de quien registró.
  - Fuera de este corte: ingresar o recargar la página sin internet, encomiendas y novedades sin conexión, corregir un registro y cerrar el turno sin conexión.

## T-1.09.01 Almacenamiento local de portería
**Tarea** `@web` `@backend` `@bloqueado`

- Guardar en el equipo la lista descargada y la cola de registros pendientes, y sincronizarla en orden con ids locales para que un reintento no duplique.
- **Propuesta en el PR (2026-12-29):** `localStorage` del navegador, sin cifrar, con la lista mínima de CU-1.09.11. El vencimiento solo borra la lista cuando la app está abierta. No se fusiona hasta que ingeniería la apruebe.
- **Bloqueado:** tamaño máximo de la lista, cifrado en el equipo y frecuencia de descarga los define ingeniería (F9c › Pendiente de ingeniería).

## CU-1.09.12 Revisar los conflictos al sincronizar
**Como** administradora **quiero** ver los registros que chocaron al sincronizar **para** revisar lo que pasó mientras la caseta estaba sin internet.

- **Pantallas:** A8 Portería (aviso de conflicto); B1 Buscar (aviso al volver la conexión).
- **Referencia de diseño:** `Porteria.tsx` (aviso y «Marcar revisado»); `Buscar.tsx` (aviso «Volvió la conexión»).
- **Reglas:** el registro no se borra: queda en la bitácora marcado como revisado. *Fuente:* F9c.
- **Dependencias:** CU-1.09.11.
- **Repos:** `@backend` `@web`.
- **Endpoints:** `GET /complexes/{id}/gate-reviews`; `POST /complexes/{id}/gate-reviews/{eventId}/reviewed`.
- **Cómo quedó (2026-12-29):** un aviso por registro, con el motivo (por ejemplo, «El residente había cancelado la visita»), y «Marcar revisado». Se ven 3 a la vez.

---

## Fuera de estos tickets
- **Supervisor que restablece el PIN de noche** (propuesta de F9b sin aprobar).
- **Permisos por módulo (Ver o Editar)**: todo administrador tiene acceso total. Las cuentas de administradores sí entran desde el 2026-12-29 (A8 Usuarios).
- Horarios y cupos de cada zona común: se configuran en Zonas comunes (E07).
