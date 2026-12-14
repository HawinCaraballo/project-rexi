# E07 Encomiendas y reservas de zonas comunes

> Sale de `02-plan/flows/F7-encomienda-y-reserva.md` (aprobado el 2026-12-11: código de retiro de 4 dígitos, la mora no afecta las encomiendas, las pendientes apartan el bloque y se cancelan solas, bloqueo por mora solo a reservas nuevas, sin cobro de zonas). Superficies B (B3), C (C1, C5) y A (A6).
> Resuelve **P5**: lo que hoy pasa por WhatsApp queda en un solo canal y deja rastro.
> Criterios de aceptación: `E07-encomiendas-y-reservas.feature`. Reglas transversales: `E00-transversal.md`.
> Datos de ejemplo: `prototype/src/app/porteria/encomiendas/datos.ts` y `prototype/src/app/residente/reservas/datos.ts`. Ahora: viernes 11 dic 2026, 10:00.

**Lo logra cuando:** cada encomienda queda registrada y se entrega a la persona correcta con el código de retiro, y cada reserva respeta las reglas de la zona sin cobro ni WhatsApp.

**Almacén de la demo:** `lib/demo/store.ts` › `encomiendas` (`Encomienda`: `id`, `unidadId` o `null`, `tipo`, `destinatario`, `remitente`, `llego`, `entregada { a, hora, como }`, `recordatorio`). Las reservas y las zonas no están en el almacén: usan datos fijos y `sessionStorage` (`residente/reservas/datos.ts`, `administradora/zonas`). Sus endpoints son *Supuesto*.

**Datos de ejemplo:**
- Encomiendas: A-103 con un paquete de Tienda Ejemplo (hoy 08:20) y un sobre de Banco Ficticio (10 dic) | B-101 con un paquete de Mensajería Ejemplo | A-404 con un documento de Notaría de Ejemplo del 7 dic, ya con recordatorio | una sin unidad para «Laura M.» | B-302 entregada hoy a Sofía Castro con código. Códigos de retiro: A-103 4821, B-101 7360, A-404 1597, B-302 2684.
- Zonas: Salón social (10:00 a 22:00, bloques de 4 h, 60 personas, 3 días de antelación, cancelar hasta 48 h antes, máximo 1 al mes, con aprobación, cierra los lunes, bloqueado el 16 dic por «Pintura del salón») | Zona BBQ (12:00 a 21:00, bloques de 3 h, 20 personas, 1 día de antelación, cancelar hasta 24 h antes, máximo 2 al mes, al instante) | Cancha múltiple (6:00 a 21:00, bloques de 1 h, 12 personas, el mismo día, cancelar hasta 2 h antes, máximo 8 al mes, al instante).
- Reservas de A-103: Zona BBQ dom 13 de dic 15:00 confirmada | Salón social dom 20 de dic 18:00 pendiente («Cumpleaños»). Pendientes de otras unidades: B-301 (salón, 27 dic) y B-401 (salón, sáb 12 de dic 14:00, se cancela sola hoy a las 14:00).

---

## CU-1.07.01 Registrar la llegada de una encomienda
**Como** vigilante **quiero** registrar en segundos lo que llega **para** que el residente se entere y no se pierda nada.

- **Superficie y pantalla:** B3 Registrar llegada.
- **Referencia de diseño:**
  - Prototipo: `/porteria/encomiendas/nueva`.
  - Componente: `03-design-build/prototype/src/app/porteria/encomiendas/nueva/NuevaEncomienda.tsx`.
  - Estados: `04-test-launch/handoff/states-edge-cases.md` › «Registrar llegada».
- **Reglas de negocio:**
  - Unidad con autocompletar o «No se sabe la unidad» con el nombre del destinatario. Tipo paquete, sobre o documento. Empresa y foto opcionales. *Fuente:* F7a.
  - Con unidad se avisa al residente con su código de retiro. Sin unidad no se avisa a nadie: queda en «Sin unidad». *Fuente:* F7 › Casos borde.
  - La mora no afecta las encomiendas. *Fuente:* F7 › Decisión 2.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /encomiendas` `{ unidadId | null, destinatario?, tipo, remitente?, foto? }`.

## CU-1.07.02 Ver las encomiendas por entregar
**Como** vigilante **quiero** ver las encomiendas de todos los turnos agrupadas por unidad **para** entregar sin buscar en un cuaderno.

- **Superficie y pantalla:** B3 Encomiendas (vistas «Por entregar», «Sin unidad» y «Entregadas hoy»).
- **Referencia de diseño:** prototipo `/porteria/encomiendas` | componentes `porteria/encomiendas/Encomiendas.tsx` y `datos.ts` | estados: `states-edge-cases.md` › «Encomiendas».
- **Reglas de negocio:**
  - Se ven las pendientes de todos los turnos, agrupadas por unidad, y se filtran por unidad. *Fuente:* F7 › Casos borde (cambio de turno, varias por unidad).
  - Desde 1 día de espera se muestra en días («Hace 4 días») y, si ya se envió, «con recordatorio».
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /encomiendas?estado=por_entregar|sin_unidad|entregadas_hoy&unidad=`.

## CU-1.07.03 Ver el código de retiro en Inicio
**Como** residente **quiero** ver mis encomiendas en portería y el código de retiro **para** recogerlas o mandar a alguien por ellas.

- **Superficie y pantalla:** C1 Inicio (tarjeta de encomiendas).
- **Referencia de diseño:** prototipo `/residente/inicio` | componente `app/residente/inicio/Inicio.tsx` | estados: `states-edge-cases.md` › «C1 | Inicio».
- **Reglas de negocio:**
  - Un código de 4 dígitos por unidad, que sirve para todas sus encomiendas pendientes. Va oculto y se muestra con «Ver código». *Fuente:* F7 › Decisión 1, `STATUS.md` › 2026-12-11 (gate de wireframes, decisión 3).
  - El residente lo puede compartir con un tercero.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /unidades/{unidadId}/encomiendas` → `{ pendientes, codigoRetiro }`.

## CU-1.07.04 Entregar con el código de retiro
**Como** vigilante **quiero** entregar con el código de retiro **para** dárselo a la persona correcta aunque no sea el residente.

- **Superficie y pantalla:** B3 diálogo «Entregar a {unidad}».
- **Referencia de diseño:** prototipo `/porteria/encomiendas` | componente `Encomiendas.tsx` (`entregar`).
- **Reglas de negocio:**
  - Se entregan todas las pendientes de la unidad a la vez. Se guarda quién recibió, la hora y cómo. Se avisa al residente. *Fuente:* F7a.
  - Tras 3 códigos equivocados, el código de esa unidad se bloquea y solo se entrega con documento. *Supuesto* del prototipo (M12), ver `@bloqueado`.
  - La entrega tiene «Deshacer» (E00, CU-1.00.06) y queda en la bitácora.
  - El backend valida el código; la web nunca recibe el código de la unidad.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /encomiendas/entregas` `{ unidadId, ids, como: "codigo", codigo, recibe }` → 422 con intentos restantes.

## CU-1.07.05 Entregar con documento
**Como** vigilante **quiero** entregar comparando el documento de un residente de la unidad **para** resolver cuando no tienen el código o la app.

- **Superficie y pantalla:** B3 diálogo «Entregar a {unidad}», opción «No tiene el código».
- **Referencia de diseño:** prototipo `/porteria/encomiendas` | componente `Encomiendas.tsx`.
- **Reglas de negocio:** se elige el residente de la unidad y el documento debe coincidir con el suyo. Queda en la bitácora a nombre del vigilante. *Fuente:* F7a.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /encomiendas/entregas` `{ unidadId, ids, como: "documento", residenteId, documento }`.

## CU-1.07.06 Asignar la unidad a una encomienda sin unidad
**Como** vigilante **quiero** asignar la unidad cuando la averiguo **para** que el residente reciba el aviso con su código.

- **Superficie y pantalla:** B3 vista «Sin unidad», diálogo «Asignar unidad».
- **Referencia de diseño:** prototipo `/porteria/encomiendas` | componente `Encomiendas.tsx`.
- **Reglas de negocio:** al asignarla pasa a «Por entregar» y se avisa al residente con su código. *Fuente:* F7 › Casos borde.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `PATCH /encomiendas/{id}` `{ unidadId }`.

## CU-1.07.07 Recordatorio a los 3 días
**Historia** `@backend`

**Como** residente **quiero** un recordatorio si no he recogido una encomienda **para** no olvidarla en portería.

- **Reglas:** a los 3 días sin recoger se envía un recordatorio (app y correo) y la encomienda sigue por entregar. Se registra que se envió. *Fuente:* F7a.

## CU-1.07.08 Reservar una zona común
**Como** residente (propietario o arrendatario) **quiero** reservar el salón, la BBQ o la cancha viendo los bloques libres **para** no pedirlo por WhatsApp.

- **Superficie y pantalla:** C5 Reservar zona común.
- **Referencia de diseño:**
  - Prototipo: `/residente/reservas/nueva` (escenarios «Normal», «Cargando», «Conflicto», «Error al guardar», «Mora», «Mora con comprobante en validación»).
  - Componente: `app/residente/reservas/nueva/NuevaReserva.tsx` y `residente/reservas/datos.ts`.
  - Estados: `states-edge-cases.md` › «Reservar zona común».
- **Reglas de negocio:**
  - Calendario de los próximos días con los bloques según los horarios de la zona. Cerrado, en mantenimiento o ya pasado sale «No disponible»; reservado por otra unidad sale «Ocupado». *Fuente:* F7b.
  - Reglas: antelación mínima, máximo por unidad al mes y capacidad. Si no cumple, se explica la regla y se sugiere el bloque libre más cercano. *Fuente:* F7b.
  - Con aprobación queda pendiente y el bloque apartado; sin aprobación se confirma al instante. *Fuente:* F7 › Decisión 3.
  - Dos residentes al mismo bloque: gana el que confirma primero; al otro se le sugiere otro bloque. El backend lo garantiza. *Fuente:* F7 › Casos borde.
  - Sin cobro en el MVP 1. *Fuente:* F7 › Decisión 5.
  - La reserva queda a nombre de la unidad; el arrendatario puede reservar. *Fuente:* F7 › Casos borde.
- **Dependencias:** CU-1.07.13 (zonas configuradas).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /zonas`, `GET /zonas/{id}/disponibilidad?desde=&dias=`, `POST /reservas` `{ zonaId, dia, hora, personas, nota? }` → 409 si el bloque ya se tomó, 422 con la regla incumplida.

## CU-1.07.09 Bloqueo de reservas por mora
**Como** administradora **quiero** que, si el conjunto lo activa, la unidad en mora no haga reservas nuevas **para** aplicar el reglamento solo a zonas no esenciales.

- **Superficie y pantalla:** C5 Reservar zona común (bloqueado).
- **Referencia de diseño:** prototipo `/residente/reservas/nueva` (escenarios «Mora» y «Mora con comprobante en validación») | componente `NuevaReserva.tsx`.
- **Reglas de negocio:**
  - Solo con «Bloquear reservas por mora» encendida y desde las cuotas vencidas del conjunto (2 por defecto). *Fuente:* F7, `brief.md` (C-328/2019).
  - Solo reservas nuevas: las confirmadas se mantienen. *Fuente:* F7 › Decisión 4.
  - Con el comprobante en validación se suspende (`edge-cases.md` E9).
- **Dependencias:** E02 (bloqueos de la unidad), E09 (regla).
- **Repos:** `@web` `@backend`.

## CU-1.07.10 Ver y cancelar mis reservas
**Como** residente **quiero** ver mis reservas y cancelar dentro del plazo **para** liberar el bloque si ya no lo uso.

- **Superficie y pantalla:** C5 Mis reservas.
- **Referencia de diseño:** prototipo `/residente/reservas` | componente `app/residente/reservas/MisReservas.tsx` | estados: `states-edge-cases.md` › «Mis reservas».
- **Reglas de negocio:**
  - Vistas «Próximas» y «Pasadas y canceladas». Cada una dice qué sigue: fecha límite de aprobación, plazo de cancelación o el motivo del rechazo o la cancelación. *Fuente:* F7 › Pantallas.
  - Solo se cancela antes del plazo de la zona. Al cancelar el bloque se libera. *Fuente:* F7b.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /unidades/{unidadId}/reservas?vista=`, `POST /reservas/{id}/cancelar`.

## CU-1.07.11 Aprobar o rechazar reservas pendientes
**Como** administradora **quiero** aprobar o rechazar con motivo las reservas pendientes **para** controlar el uso del salón.

- **Superficie y pantallas:** A6 Reservas («Por aprobar»); A1 Inicio (contador «Reservas por aprobar»).
- **Referencia de diseño:** prototipo `/administradora/reservas` | componente `app/administradora/reservas/Reservas.tsx` | estados: `states-edge-cases.md` › «Reservas».
- **Reglas de negocio:**
  - Rechazar pide motivo: tres fijos u «Otro». El bloque se libera y se avisa al residente. *Fuente:* F7b.
  - Si nadie responde antes de 24 horas del inicio, se cancela sola y se avisa al residente. *Fuente:* F7 › Decisión 3.
  - Aprobar, rechazar y cancelar tienen «Deshacer» (E00).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /reservas?estado=pendiente`, `POST /reservas/{id}/aprobar`, `POST /reservas/{id}/rechazar` `{ motivo }`. Trabajo programado de cancelación automática.

## CU-1.07.12 Calendario y cancelación por la administradora
**Como** administradora **quiero** ver las reservas en un calendario mensual y cancelar una con motivo **para** atender imprevistos.

- **Superficie y pantalla:** A6 Reservas («Calendario»).
- **Referencia de diseño:** prototipo `/administradora/reservas?vista=calendario` | componente `Reservas.tsx`.
- **Reglas de negocio:**
  - Calendario mensual; cada día con reservas muestra cuántas tiene. *Fuente:* `STATUS.md` › 2026-12-11 (gate de wireframes, decisión 5).
  - Cancelar pide motivo, que ve el residente, y tiene «Deshacer». *Fuente:* `STATUS.md` › 2026-12-11 (gate de wireframes, decisión 4).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /reservas?mes=`, `POST /reservas/{id}/cancelar` `{ motivo }`.

## CU-1.07.13 Configurar las zonas comunes
**Como** administradora **quiero** definir el horario y las reglas de cada zona **para** que el calendario del residente las aplique solo.

- **Superficie y pantalla:** A6 Zonas comunes y Editar zona.
- **Referencia de diseño:** prototipo `/administradora/zonas` y `/administradora/zonas/editar` | componentes `app/administradora/zonas/Zonas.tsx` y `editar/EditarZona.tsx` | estados: `states-edge-cases.md` › «Zonas comunes» y «Editar zona».
- **Reglas de negocio:**
  - Nombre, capacidad, duración del bloque, días y horas, antelación mínima, plazo para cancelar, máximo por unidad al mes y si requiere aprobación. *Fuente:* F7 › Reglas por zona.
  - Los cambios aplican a reservas nuevas; las hechas se mantienen.
  - Sin cobro en el MVP 1.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /zonas`, `PUT /zonas/{id}`.

## CU-1.07.14 Bloquear fechas de una zona
**Como** administradora **quiero** bloquear fechas por mantenimiento o un evento **para** que nadie reserve y los afectados se enteren.

- **Superficie y pantalla:** A6 Zonas comunes, diálogo «Bloquear fechas de {zona}».
- **Referencia de diseño:** prototipo `/administradora/zonas` | componente `Zonas.tsx`.
- **Reglas de negocio:** las reservas de esas fechas se cancelan con el motivo y se avisa a cada residente. El bloqueo se puede quitar. *Fuente:* F7 › Casos borde (mantenimiento).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /zonas/{id}/bloqueos` `{ desde, hasta?, motivo }` → `{ reservasCanceladas }`, `DELETE /zonas/bloqueos/{id}`.

---

## Fuera de estos tickets
- Cobro de zonas comunes sumado a la cuota: propuesta por validar de F7, fuera del MVP 1.
- Varias administradoras con permisos por módulo: fuera del MVP (`edge-cases.md` E7).
- Recordatorio a la administradora antes de que una pendiente se cancele sola: está en F7, pero el prototipo no lo muestra; ver el escenario `@bloqueado`.
- Bitácora y cierre de turno con las encomiendas pendientes: E05 y E09.
