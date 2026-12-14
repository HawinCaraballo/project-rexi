# E05 Búsqueda en portería

> Sale de `02-plan/flows/F5-busqueda-porteria.md` (aprobado el 2026-12-11, corregido tras la simulación H01 a H03 y la revisión UX). Superficie B: B1 Buscar y B4 Bitácora.
> Prueba que atiende: **S3**, el vigilante busca rápido aun con fila de carros. Resuelve **P3**: la portería ya no autoriza a ojo y todo queda en la bitácora.
> Criterios de aceptación: `E05-busqueda-porteria.feature`. Reglas transversales: `E00-transversal.md` (bitácora que no se edita, deshacer, estados compartidos).
> Datos de ejemplo: vehículos de E03, visitas de E04, residentes de `prototype/src/data/residentes.ts` (documentos CC 9900000001 en adelante, teléfonos +57 300 000 0001 en adelante) y bitácora de `prototype/src/app/porteria/bitacora/datos.ts`. Ahora: viernes 11 dic 2026, 10:00.

**Lo logra cuando:** con un solo campo el vigilante sabe en un segundo si autoriza, registra la entrada o la salida, y cada búsqueda y acción queda en la bitácora a su nombre.

**Almacén de la demo:** `lib/demo/store.ts` lee `vehiculos` y `visitas` y escribe `eventos` (`Evento`: `id`, `hora`, `tipo` entrada, salida, negada, residente, correccion o urgencia, `quien`, `unidad`, `nota`, `sinConexion`) y `visitas` (`entrada`, `salida`, registro rápido).

**Nota de la interfaz:** en el resultado la unidad lleva un guion que no parte la línea (U+2011), por ejemplo «Unidad A‑101». Los criterios lo escriben con guion normal.

---

## CU-1.05.01 Buscar con un solo campo
**Como** vigilante **quiero** escribir o escanear en un solo campo la placa, el código del QR, el documento o la unidad **para** no elegir qué estoy buscando.

- **Superficie y pantalla:** B1 Buscar (inicio de portería).
- **Referencia de diseño:**
  - Prototipo: `/porteria` (escenarios «Normal», «Buscando», «Sin cupo de visitantes», «Reglas de mora encendidas», «Buscar por unidad», «Placa de visita de la misma unidad», «Corregir un registro», «Tiempo agotado»).
  - Componente: `03-design-build/prototype/src/app/porteria/Buscar.tsx` y `components/ui/GuardResult.tsx`.
  - Estados: `04-test-launch/handoff/states-edge-cases.md` › «B1 | Buscar».
- **Reglas de negocio:**
  - El sistema reconoce el tipo: código corto o valor del QR, unidad (A-101 o A101), placa y documento completo (6 dígitos o más). Quita espacios, puntos y guiones. *Fuente:* F5 › Principios.
  - Resultado en una franja grande «Autorizado», «Autorizado a pie» o «No autorizado», con el motivo en pocas palabras y un solo botón principal. *Fuente:* F5 › Principios.
  - Cada búsqueda y acción queda en la bitácora con el vigilante, la hora y el resultado (E00, CU-1.00.05). Un usuario por vigilante (E09).
  - Portería **nunca** ve montos ni la tarjeta de propiedad. *Fuente:* F5, F3.
  - El resumen del turno debajo («Visitantes adentro», «Cupos de visitantes», «Encomiendas por entregar») sale de los mismos datos.
- **Dependencias:** E03, E04, E09 (ingreso del vigilante).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /porteria/buscar?q=` → `{ tipo: "vehiculo" | "residente" | "visita" | "unidad" | "varios" | "nada", resultado, motivo, sugerencias }`. La decisión (autorizado o no y el motivo) la toma el backend.

## CU-1.05.02 Resultado de un vehículo residente
**Como** vigilante **quiero** saber si la placa es de un residente, de qué unidad y en qué parqueadero **para** dejarlo pasar sin dudar.

- **Superficie y pantalla:** B1 resultado.
- **Referencia de diseño:** prototipo `/porteria` | componente `Buscar.tsx` (`evaluar`).
- **Reglas de negocio:**
  - Aprobado: autorizado con unidad y parqueadero asignado, o «Sin parqueadero asignado». *Fuente:* F3, F5.
  - Por aprobar: **entra como residente** y se avisa a la administradora. Al residente nunca se le niega la entrada. *Fuente:* F5 › Qué cambió, `STATUS.md` › F5 aprobado. Reemplaza el «No autorizado: pendiente de aprobación» del F3 original.
  - Dado de baja o rechazado: no autorizado, con «Llamar a la unidad» y «Dice ser residente». *Fuente:* F3 › Casos borde, F5 › Flujo.
  - Portería y la administradora leen los parqueaderos de la misma fuente (la unidad). La unidad sin parqueadero sale «Sin parqueadero asignado».
- **Dependencias:** CU-1.05.01, E03.
- **Repos:** `@web` `@backend`.

## CU-1.05.03 Residente por documento y «Dice ser residente»
**Como** vigilante **quiero** verificar por documento a quien dice ser residente **para** no negarle la entrada a su vivienda.

- **Superficie y pantalla:** B1 resultado y «Verificar residente».
- **Referencia de diseño:** prototipo `/porteria` | componente `Buscar.tsx` (`Verificar`).
- **Reglas de negocio:**
  - El documento de un residente o de su núcleo familiar da «Autorizado» como residente. *Fuente:* F5 › Qué cambió.
  - «Dice ser residente»: se elige la unidad y se compara el documento con los de la unidad. Si no está, pasa a llamar a la unidad. *Fuente:* F5 › Flujo.
- **Dependencias:** E06 (residentes y núcleo familiar).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /porteria/verificar-residente` `{ unidadId, documento }`.

## CU-1.05.04 Resultado de una visita con QR
**Como** vigilante **quiero** escanear el QR o escribir su código y ver si está vigente **para** dejar entrar a la visita sin llamar.

- **Superficie y pantalla:** B1 resultado.
- **Referencia de diseño:** prototipo `/porteria` (escenarios «Sin cupo de visitantes» y «Placa de visita de la misma unidad») | componente `Buscar.tsx`.
- **Reglas de negocio:**
  - Vigente: autorizado con la unidad, la placa y la hora de fin. *Fuente:* F4, F5.
  - Vencido, aún no vigente, fuera de horario o cancelado: no autorizado con el motivo, y opción de llamar a la unidad. QR de otro conjunto: no autorizado, sin llamada. *Fuente:* F4 › Flujo, F5 › Casos borde. El estado lo decide CU-1.04.08.
  - Ya adentro: el resultado ofrece la salida, aunque la visita haya vencido. *Fuente:* F4 › Casos borde.
  - Sin cupo y con vehículo: «Autorizado a pie» y aviso al residente. Sin cupo **no** es «No autorizado». *Fuente:* F5 › Qué cambió.
  - Si la placa de la visita es de un vehículo aprobado de la misma unidad, no ocupa un cupo de visitantes. *Fuente:* F4 › Reglas del cupo (T2, Ley 675). El texto del prototipo dice que usa el parqueadero de la unidad (*Supuesto* del código).
  - Al registrar la entrada de una visita se avisa al residente que llegó. *Fuente:* F4 › Flujo.
- **Dependencias:** E04.
- **Repos:** `@web` `@backend`.

## CU-1.05.05 Registrar entrada o salida
**Como** vigilante **quiero** que el botón ofrezca la entrada o la salida según el caso **para** registrar con un toque y seguir con la fila.

- **Superficie y pantalla:** B1 resultado.
- **Referencia de diseño:** prototipo `/porteria` | componente `Buscar.tsx` (`alternar`, `listo`).
- **Reglas de negocio:**
  - Se deduce sola: si ya está adentro ofrece la salida. *Fuente:* F5 › Decisión 4.
  - Al registrar, el campo queda limpio y con el foco para la siguiente placa. *Fuente:* F5 › Casos borde (fila de carros).
  - Aviso con «Deshacer» por 10 s (E00, CU-1.00.06). Después solo se corrige con una anotación (CU-1.05.10).
  - La entrada de una visita con vehículo ocupa un cupo; la salida lo libera. *Fuente:* F4 › Reglas del cupo.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /porteria/entradas` `{ tipo, refId }`, `POST /porteria/salidas` `{ tipo, refId }`.

## CU-1.05.06 Sugerencias de placa y varias coincidencias
**Como** vigilante **quiero** ver placas parecidas o elegir entre varias coincidencias **para** corregir un error de digitación sin volver a empezar.

- **Superficie y pantalla:** B1 «No se encontró» y «Varias coincidencias».
- **Referencia de diseño:** prototipo `/porteria` | componente `Buscar.tsx` (`parecidas`).
- **Reglas de negocio:**
  - «¿Quisiste decir…?»: hasta 3 placas conocidas que difieren en un solo carácter. *Fuente:* F5 › Casos borde.
  - La misma placa en dos unidades (residente en una, visita en otra, o dos registros) muestra todas y el vigilante elige.
- **Repos:** `@web` `@backend`.

## CU-1.05.07 Llamar a la unidad y negar la entrada
**Como** vigilante **quiero** ver los teléfonos de la unidad y las visitas esperadas hoy **para** confirmar con el residente cuando no hay registro.

- **Superficie y pantalla:** B1 «Llamar a la unidad» y «¿A qué unidad va?».
- **Referencia de diseño:** prototipo `/porteria` (escenario «Buscar por unidad») | componente `Buscar.tsx` (`Llamar`, `ElegirUnidad`).
- **Reglas de negocio:**
  - Antes de llamar se muestran las visitas esperadas hoy en la unidad. *Fuente:* `edge-cases.md` (M03).
  - Si el residente no autoriza o no contesta, se niega y queda en la bitácora. *Fuente:* F5 › Casos borde.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /porteria/unidades/{unidadId}` → `{ residentes: [{ nombre, rol, telefono }], esperadasHoy }`, `POST /porteria/negadas`.

## CU-1.05.08 Registro rápido por llamada
**Como** vigilante **quiero** registrar en segundos al visitante que el residente autorizó por teléfono **para** reemplazar el cuaderno y dejar rastro.

- **Superficie y pantalla:** B1 «Registro rápido».
- **Referencia de diseño:** prototipo `/porteria` | componente `Buscar.tsx` (`Rapido`).
- **Reglas de negocio:**
  - Nombre obligatorio, placa opcional y duración de hasta 24 horas. Queda como visita adentro, «Autorizada por llamada». *Fuente:* F5 › Decisión 3.
  - Respeta las reglas: con bloqueo por mora no se registra; sin cupo, entra a pie. *Fuente:* F5 › Qué cambió.
  - Domiciliarios usan este registro, sin vehículo ni cupo. *Fuente:* F5 › Casos borde.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /porteria/registro-rapido` `{ unidadId, nombre, placa?, duracionHoras }`.

## CU-1.05.09 Mora en portería
**Como** administradora **quiero** que, si el conjunto lo activa, portería vea una nota discreta y bloquee visitantes de unidades en mora **para** aplicar el reglamento sin exponer datos.

- **Superficie y pantalla:** B1 resultado y «Entrada por urgencia».
- **Referencia de diseño:** prototipo `/porteria` (escenario «Reglas de mora encendidas») | componente `Buscar.tsx` (`Urgencia`).
- **Reglas de negocio:**
  - «Mostrar nota de mora en portería» (apagada por defecto): al residente o su vehículo se le muestra «Comunicarse con la administración». Nunca el monto ni la palabra «deuda». **Al residente nunca se le niega la entrada.** *Fuente:* F5 › Mora en portería, `STATUS.md` › F5 aprobado, `brief.md`.
  - «Bloquear visitantes por mora» (apagada por defecto): las visitas a esa unidad salen «No autorizado», también los QR ya emitidos y el registro por llamada. *Fuente:* F5.
  - Urgencias (salud, policía, bomberos u otra) entran siempre, con motivo, y se avisa a la administración. *Fuente:* F9 › Panel de reglas, F5.
  - Con el comprobante en validación los bloqueos se suspenden (E02, `edge-cases.md` E9).
  - En la demo un solo escenario enciende las dos reglas. En producción son interruptores distintos de A8 (E09).
- **Dependencias:** E02 (bloqueos de la unidad), E09 (reglas).
- **Repos:** `@web` `@backend`.

## CU-1.05.10 Corregir un registro
**Como** vigilante **quiero** corregir una entrada o salida mal registrada **para** que la bitácora y los cupos digan la verdad sin borrar nada.

- **Superficie y pantalla:** B1 «Corregir un registro».
- **Referencia de diseño:** prototipo `/porteria?estado=corregir` | componente `Buscar.tsx` (`Corregir`).
- **Reglas de negocio:**
  - Se elige uno de los últimos registros de entrada o salida, qué pasó («No pasó, se registró por error» o «La hora es otra») y un motivo obligatorio. *Fuente:* F5 (M10), `edge-cases.md` › `/porteria`.
  - El original no se borra: la corrección es un registro nuevo tipo «Corrección» (E00, CU-1.00.05).
  - Si la corrección cambia si alguien está adentro, el cupo se recalcula. *Fuente:* F5 › Qué cambió.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /porteria/correcciones` `{ eventoId, tipo: "anular" | "hora", hora?, motivo }`.

## CU-1.05.11 Consultar la bitácora del turno
**Como** vigilante **quiero** ver lo que pasó en mi turno y filtrarlo por hora y tipo **para** responder rápido cuando me preguntan.

- **Superficie y pantalla:** B4 Bitácora del turno.
- **Referencia de diseño:** prototipo `/porteria/bitacora` | componentes `app/porteria/bitacora/Bitacora.tsx` y `datos.ts` | estados: `states-edge-cases.md` › «Bitácora del turno».
- **Reglas de negocio:**
  - Solo lectura. Filtros «Hora» y «Qué pasó» sobre la tabla. *Fuente:* F5 › Pantallas, `edge-cases.md` › Resultado.
  - Los registros hechos sin conexión llevan la marca «Sin conexión».
  - El cierre de turno y su resumen son de E09.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /porteria/bitacora?turno=&desde=&hasta=&tipo=`.

## CU-1.05.12 La búsqueda tarda demasiado
**Como** vigilante **quiero** seguir con la lista descargada si el servidor no responde **para** no dejar la fila parada.

- **Superficie y pantalla:** B1 tiempo agotado.
- **Referencia de diseño:** prototipo `/porteria?estado=tiempo-agotado` | componente `Buscar.tsx`.
- **Reglas de negocio:** el tiempo agotado del servidor es distinto de «sin conexión». Ofrece reintentar o usar la lista descargada, que es la del modo sin conexión de E09. *Fuente:* `edge-cases.md` › `/porteria` (E2).
- **Dependencias:** E09 (lista descargada).
- **Repos:** `@web`.

---

## Fuera de estos tickets
- Modo sin conexión de la caseta, lista descargada, cola y sincronización: E09 (F9c).
- Ingreso del vigilante con usuario y PIN, cierre de turno y su resumen: E09.
- Cámaras de placas, talanqueras y biometría: módulo posterior (`brief.md`).
- Vibración del resultado: la define E09 (regla «Vibrar con el resultado en portería») y `motion-spec.md`.
