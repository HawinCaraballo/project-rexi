# E03 Vehículos: registro y aprobación

> Sale de `02-plan/flows/F3-vehiculo-aprobacion.md` (aprobado el 2026-12-11), con la corrección de F5 (el vehículo por aprobar entra como residente). Superficies C (C3), A (A4 y el contador de A1) y B (resultado en B1, en E05).
> Pruebas que atiende: **S1** (el residente registra solo) y **S2** (aprobar a mano es sostenible). Resuelve **P2**.
> Criterios de aceptación: `E03-vehiculos.feature`. Reglas transversales: `E00-transversal.md` (botones, foco, fechas, deshacer, estados compartidos, roles).
> Datos de ejemplo: `prototype/src/data/vehiculos.ts` y `prototype/src/app/administradora/vehiculos/datos.ts`. Ahora del prototipo: viernes 11 dic 2026, 10:00.

**Lo logra cuando:** el residente registra su vehículo, la administradora lo aprueba uno por uno o en lote, y portería lo encuentra por la placa (E05).

**Almacén de la demo:** `lib/demo/store.ts` › `vehiculos` (`VehiculoAdmin`: `id`, `unidadId`, `residenteId`, `tipo`, `placa`, `marca`, `color`, `estado`, `alertas`, `motivoRechazo`, `registrado`, `titular`, `origen`, `corregido`, `baja`). Cada cambio de estado del almacén es un endpoint.

**Placas de ejemplo:** A-101 BKP100 (aprobado), A-103 DSH174 (aprobado, residente de la demo), A-203 JHS322 (aprobado) y RTX482 (por aprobar, más vehículos que parqueaderos), A-201 JHK123 (aprobado), B-201 JHK128, B-301 LPK236 (por aprobar), B-402 JHK123 (por aprobar, placa en otra unidad), B-203 PQR715, A-401 TUV28G y A-304 NBV562 (por aprobar sin alertas), B-104 WXY904 (tarjeta a otro nombre), B-502 GHJ318 (sin parqueadero), A-102 AB123CD (otro formato), B-404 VRW495 (rechazado), A-502 XYN729 (dado de baja), A-504 QWE48K (baja por fin de contrato).

---

## CU-1.03.01 Registrar un vehículo
**Como** residente que vive en la unidad **quiero** registrar mi carro o mi moto con la foto de la tarjeta de propiedad **para** que portería lo reconozca al llegar.

- **Superficie y pantalla:** C3 Registrar vehículo.
- **Referencia de diseño:**
  - Prototipo: `/residente/vehiculos/nuevo`.
  - Componente: `03-design-build/prototype/src/app/residente/vehiculos/nuevo/RegistrarVehiculo.tsx`.
  - Estados: `04-test-launch/handoff/states-edge-cases.md` › «Registrar vehículo».
- **Reglas de negocio:**
  - Tipo carro o moto, placa, marca, color y foto de la tarjeta son obligatorios. *Fuente:* F3 › Flujo.
  - Formato: carro ABC123, moto ABC12D. La placa se guarda en mayúsculas, sin espacios ni guiones. *Fuente:* F3, `datos.ts` (`placaValida`, `limpiarPlaca`).
  - «Mi placa tiene otro formato» acepta placas diplomáticas, antiguas o extranjeras; el vehículo llega con la alerta de otro formato. *Fuente:* `edge-cases.md` (M17, aprobado el 2026-12-12).
  - No se repite una placa activa (por aprobar o aprobada) en la misma unidad.
  - Propietarios y arrendatarios que viven en la unidad registran; se permiten varios vehículos por residente. *Fuente:* F3, `brief.md` › Reglas de negocio. El propietario que no vive no registra (E06, CU-1.06.12).
  - Queda «Por aprobar» y se avisa a la administradora. Mientras tanto, en portería entra como residente. *Fuente:* F3, F5 (corregido), `STATUS.md` › 2026-12-11 (lote 3).
  - La mora **no** afecta a los vehículos. *Fuente:* F3 › Decisión 4.
  - Si se cae la conexión al subir la foto, se conserva lo escrito. *Fuente:* F3 › Casos borde.
- **Dependencias:** E06 (cuenta activa del residente). La foto se guarda con T-1.03.01.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /unidades/{unidadId}/vehiculos` (multipart: `tipo`, `placa`, `marca`, `color`, `otroFormato`, `tarjeta`) → vehículo con `estado: "por_aprobar"` y `alertas` calculadas (CU-1.03.10).

## CU-1.03.02 Ver mis vehículos
**Como** residente **quiero** ver mis vehículos con su estado y qué sigue **para** saber si portería ya los reconoce.

- **Superficie y pantalla:** C3 Mis vehículos.
- **Referencia de diseño:** prototipo `/residente/vehiculos` (escenarios A-103, A-104, A-203, B-404, A-502) | componente `app/residente/vehiculos/MisVehiculos.tsx` | estados: `states-edge-cases.md` › «Mis vehículos».
- **Reglas de negocio:**
  - Estados: por aprobar, aprobado, rechazado (con el motivo tal cual) y dado de baja. *Fuente:* F3 › Pantallas y estados.
  - Sin conexión, la lista guardada se ve y las acciones que escriben se deshabilitan (E00, CU-1.00.08).
  - Lo más reciente va arriba.
- **Dependencias:** CU-1.03.01.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /unidades/{unidadId}/vehiculos`.

## CU-1.03.03 Corregir un vehículo rechazado
**Como** residente **quiero** corregir un vehículo rechazado viendo el motivo **para** volver a enviarlo sin registrarlo de cero.

- **Superficie y pantalla:** C3 Corregir vehículo (mismo formulario).
- **Referencia de diseño:** prototipo `/residente/vehiculos/nuevo?id=<id>` | componente `RegistrarVehiculo.tsx` | estados: `states-edge-cases.md` › «Registrar vehículo».
- **Reglas de negocio:**
  - Si el motivo fue «La foto de la tarjeta de propiedad no se lee» o «La tarjeta es de otro vehículo», la foto nueva es obligatoria. Con otro motivo se puede dejar la anterior. *Fuente:* `datos.ts` (`pidenFotoNueva`).
  - Al enviar vuelve a «Por aprobar» y la administradora ve «Reenviado tras corregir» con el rechazo anterior. *Fuente:* F3 › Flujo, `edge-cases.md` › `/vehiculos/detalle`.
- **Dependencias:** CU-1.03.07.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `PUT /vehiculos/{id}` (multipart) → `estado: "por_aprobar"`, `corregido: { fecha, motivo }`.

## CU-1.03.04 Editar un vehículo aprobado
**Como** residente **quiero** editar mi vehículo **para** mantener sus datos al día.

- **Superficie y pantalla:** C3 Editar vehículo.
- **Referencia de diseño:** prototipo `/residente/vehiculos/nuevo?id=<id>` | componente `RegistrarVehiculo.tsx`.
- **Reglas de negocio:**
  - Cambiar la placa o la tarjeta vuelve a «Por aprobar». Cambiar solo marca, color o tipo lo deja aprobado. *Fuente:* F3 › Otros eventos y Decisión 3.
  - El aviso del formulario promete que «la placa de hoy sigue autorizada» mientras se revisa. El backend guarda la placa aprobada hasta que se apruebe la nueva. *Fuente:* texto del prototipo. En la demo el registro se reemplaza: ingeniería implementa la versión del texto.
- **Dependencias:** CU-1.03.01, CU-1.03.07.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `PUT /vehiculos/{id}`.

## CU-1.03.05 Retirar la solicitud o dar de baja (residente)
**Como** residente **quiero** retirar un registro pendiente o dar de baja un vehículo que ya no uso **para** que portería no lo autorice.

- **Superficie y pantalla:** C3 Mis vehículos, diálogo de confirmación.
- **Referencia de diseño:** prototipo `/residente/vehiculos?unidad=A-103` | componente `MisVehiculos.tsx`.
- **Reglas de negocio:**
  - Por aprobar: «Retirar» borra la solicitud. Aprobado: «Dar de baja» lo deja en el historial como dado de baja. *Fuente:* comentario de `MisVehiculos.tsx`.
  - Dado de baja deja de salir autorizado en portería en ese momento. *Fuente:* F3 › Otros eventos.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `DELETE /vehiculos/{id}` (solo por aprobar) y `POST /vehiculos/{id}/baja`.

## CU-1.03.06 Lista de vehículos de la administradora
**Como** administradora **quiero** ver los vehículos por estado, torre y fecha, con sus alertas **para** aprobar rápido sin perder los casos raros.

- **Superficie y pantallas:** A4 Vehículos; A1 Inicio (contador «Vehículos por aprobar»).
- **Referencia de diseño:** prototipo `/administradora/vehiculos` y `/administradora` | componentes `app/administradora/vehiculos/Vehiculos.tsx` y `app/direccion/[v]/administradora/Panel.tsx` | estados: `states-edge-cases.md` › «Vehículos».
- **Reglas de negocio:**
  - Vistas en «Mostrar»: Por aprobar, Con alertas, Aprobados, Rechazados y Dados de baja. Filtros por torre y «Registrado desde». *Fuente:* F3 › Aprobación en lote.
  - Orden por fecha de registro, la más antigua arriba. Paginado de 20.
  - Columna «Registrado por»: Residente o Importación. La carga de vehículos en la importación es de E01.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /vehiculos?estado=&conAlertas=&torre=&desde=&pagina=`.

## CU-1.03.07 Revisar, aprobar o rechazar un vehículo
**Como** administradora **quiero** comparar la placa con la foto de la tarjeta y ver las alertas **para** decidir si lo apruebo.

- **Superficie y pantalla:** A4 Detalle del vehículo.
- **Referencia de diseño:** prototipo `/administradora/vehiculos/detalle?id=<id>` (11 escenarios) | componente `app/administradora/vehiculos/detalle/Detalle.tsx` | estados: `states-edge-cases.md` › «Vehículo».
- **Reglas de negocio:**
  - Solo la administradora aprueba, a mano. *Fuente:* `STATUS.md` › 2026-12-10.
  - Las alertas informan y no bloquean. *Fuente:* F3 › Decisión 2.
  - Rechazar pide motivo: tres motivos fijos u «Otro» con texto de hasta 160 caracteres. El residente lo ve tal cual. *Fuente:* `datos.ts` (`motivosRechazo`).
  - Aprobar y rechazar avisan al residente (app y correo, E00 CU-1.00.07) y tienen «Deshacer» (E00 CU-1.00.06).
  - La tarjeta solo la ve la administradora; portería nunca. *Fuente:* F3 › Datos personales.
- **Dependencias:** CU-1.03.06, CU-1.03.10.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /vehiculos/{id}`, `GET /vehiculos/{id}/tarjeta` (solo administradora), `POST /vehiculos/{id}/aprobar`, `POST /vehiculos/{id}/rechazar` `{ motivo }`.

## CU-1.03.08 Aprobar en lote
**Como** administradora **quiero** aprobar varios vehículos sin alertas de una vez **para** no aprobar cientos a mano.

- **Superficie y pantalla:** A4 Vehículos, vista «Por aprobar».
- **Referencia de diseño:** prototipo `/administradora/vehiculos` (escenarios «Error al ejecutar» y tiempo agotado del lote) | componente `Vehiculos.tsx`.
- **Reglas de negocio:**
  - Solo los vehículos sin alertas tienen casilla. Los que tienen alertas se abren uno por uno. *Fuente:* F3 › Aprobación en lote.
  - «Elegir todos» toma solo la página que se ve.
  - Falla parcial: se dice cuántos se aprobaron y los que no siguen elegidos. Tiempo agotado: no se reintenta directo. *Fuente:* `edge-cases.md` E1, E2 y `/vehiculos`.
  - El backend valida de nuevo que ninguno tenga alertas y responde por vehículo.
- **Dependencias:** CU-1.03.07.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /vehiculos/aprobar-lote` `{ ids, llaveIdempotencia }` → `{ aprobados: [], fallidos: [] }`.

## CU-1.03.09 Dar de baja un vehículo (administradora)
**Como** administradora **quiero** dar de baja un vehículo aprobado **para** que portería deje de autorizarlo.

- **Superficie y pantalla:** A4 Detalle del vehículo.
- **Referencia de diseño:** prototipo `/administradora/vehiculos/detalle` (escenarios «Aprobado», «Dado de baja», «Baja por fin de contrato») | componente `Detalle.tsx`.
- **Reglas de negocio:**
  - Deja de salir autorizado en portería en ese momento y se avisa al residente. *Fuente:* F3 › Otros eventos.
  - El detalle dice quién la dio de baja: la administración o el cierre del arrendatario (CU-1.03.11).
  - Qué pasa con la foto de la tarjeta al dar de baja depende de la política de retención (T-1.03.01, bloqueado).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /vehiculos/{id}/baja`.

## CU-1.03.10 Calcular las alertas del vehículo
**Tarea** `@backend`

- **Qué:** al registrar, corregir o editar, el backend calcula las alertas contra los vehículos activos (por aprobar o aprobados) del conjunto. *Fuente:* F3 › Alertas, `datos.ts` (`vehiculoDelResidente`).
  - «Placa ya registrada en otra unidad».
  - «La unidad tiene más vehículos que parqueaderos», solo con la regla «Avisar si una unidad tiene más vehículos que parqueaderos» encendida (A8, E09).
  - «La unidad no tiene parqueadero asignado».
  - «Placa con otro formato. Compárala con la tarjeta».
  - «La tarjeta está a nombre de otra persona»: *Dato pendiente*. El prototipo no lee la tarjeta; falta decidir si el titular lo escribe la administradora o sale de leer la foto.

## CU-1.03.11 Baja automática al retirarse el arrendatario
**Historia** `@backend`

**Como** propietario **quiero** que los vehículos de mi arrendatario se den de baja al cerrarse su acceso **para** que no sigan entrando.

- **Reglas:** al cerrarse el acceso del arrendatario (fin de contrato o retiro, E06) sus vehículos pasan a dado de baja con `baja.por = "fin-contrato"`. *Fuente:* F3 › Casos borde, `datos.ts` (`veh-sup-7`).
- **Dependencias:** E06 (cierre de acceso del arrendatario).

## T-1.03.01 Guardar la foto de la tarjeta de propiedad (tarea técnica)
`@backend`

- Archivo privado: imagen o PDF. Solo el rol administradora lo lee, con enlace temporal. Portería y otros residentes nunca. *Fuente:* F3 › Datos personales.
- Política de retención: **bloqueada**. F3 marca *Supuesto: definir la política de retención con el abogado*. El prototipo dice «Se borró al dar de baja el vehículo» y, para rechazados, «Se guarda hasta que el residente la corrija».
- Límite de tamaño y formatos: *Dato pendiente* de ingeniería.

---

## Fuera de estos tickets
- Cargar los vehículos en la importación inicial como «aprobados por la administración»: pertenece a E01 (F1).
- Resultado de portería por placa (autorizado, por aprobar, dado de baja): E05, CU-1.05.02.
- Encender o apagar la alerta de más vehículos que parqueaderos: panel de reglas, E09.
- Registrar un vehículo «en nombre de» la unidad desde la administración: fuera del MVP (`edge-cases.md` E10).
