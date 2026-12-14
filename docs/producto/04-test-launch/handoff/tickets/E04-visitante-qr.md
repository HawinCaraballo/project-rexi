# E04 Visitante con QR

> Sale de `02-plan/flows/F4-visitante-qr.md` (aprobado el 2026-12-11). Superficies C (C4) y B (B2; el resultado de B1 va en E05).
> Prueba que atiende: **S1** (el residente registra solo). Resuelve **P4** (parqueaderos de visitantes acaparados).
> Criterios de aceptación: `E04-visitante-qr.feature`. Reglas transversales: `E00-transversal.md`.
> Datos de ejemplo: `prototype/src/data/visitas.ts` y `prototype/src/data/conjunto.ts` (cupo de 6 parqueaderos de visitantes, visita de máximo 24 horas, documento no obligatorio). Ahora del prototipo: viernes 11 dic 2026, 10:00.

**Lo logra cuando:** el residente registra a su visita, le comparte un QR y portería la deja entrar sin llamar. Nadie se queda más de 24 horas seguidas y el cupo se libera al salir.

**Almacén de la demo:** `lib/demo/store.ts` › `visitas` (`Visita`: `id`, `conjuntoId`, `unidadId`, `residenteId`, `tipo`, `nombreVisitante`, `documentoVisitante`, `placa`, `codigoQR`, `codigoCorto`, `inicio`, `fin`, `franja`, `cancelada`, `entrada`, `salida`). Entradas y salidas también escriben en `eventos` (bitácora).

**Visitas de ejemplo:** K7P2Q9 Rosa Elena Galván (A-101, FGH321, vigente 09:00 a 18:00) | M3T8W1 Hernán Darío Pupo (A-302, adentro desde 08:25) | Z4R6N2 Marta Cecilia Lambraño (B-203, vencida ayer, no entró) | H2D5V7 Wilmer José Agámez (B-401, TPL908, vencida y adentro desde el 10 dic 09:12) | Q8S1L4 Edilsa María Causil (A-204, frecuente lun a vie, 07:00 a 17:00, adentro) | C6F9B3 Arnulfo Peña Ricardo (B-304, frecuente solo sábados) | W1Y7K5 Liliana Patricia Hoyos (A-403, frecuente con fin el 30 nov) | P5G3X8 Gustavo Adolfo Sena (B-101, cancelada) | N9J2T6 Yesenia Patricia Ortega (A-303, DRM556, empieza a las 15:00) | R2V4M8 Álvaro Enrique Tous (otro conjunto).

---

## CU-1.04.01 Registrar un visitante puntual
**Como** residente que vive en la unidad **quiero** registrar a quien me visita una vez **para** que entre con un QR sin que portería me llame.

- **Superficie y pantalla:** C4 Registrar visitante («Una vez»).
- **Referencia de diseño:**
  - Prototipo: `/residente/visitantes/nuevo` (escenarios «Formulario», «Conjunto pide documento», «Cupos para otro día», «Sin cupos», «Error al guardar»).
  - Componente: `03-design-build/prototype/src/app/residente/visitantes/nuevo/NuevoVisitante.tsx`.
  - Estados: `04-test-launch/handoff/states-edge-cases.md` › «Registrar visitante».
- **Reglas de negocio:**
  - Nombre obligatorio. Documento solo si el conjunto encendió «Pedir documento al visitante» (A8). Sin foto. *Fuente:* F4 › Datos personales, Decisión 5.
  - Día y hora de llegada desde ahora; duración de 1, 2, 4, 8, 12 o 24 horas, nunca más de la «Duración máxima de una visita» del conjunto (24 h por defecto). *Fuente:* F4, `brief.md` › Reglas de negocio.
  - Con vehículo, la placa es obligatoria y se muestran los cupos libres **ahora**. El cupo no se reserva: se ocupa al entrar y se libera al salir. Para otro día se confirma al llegar. *Fuente:* F4 › Reglas del cupo, `STATUS.md` › F4 aprobado.
  - El cupo de visitantes no tiene cobro. *Fuente:* `STATUS.md` › 2026-12-10.
- **Dependencias:** E06 (cuenta activa), E09 (reglas del conjunto: documento, cupos, duración).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /unidades/{unidadId}/visitas` `{ tipo: "puntual", nombreVisitante, documentoVisitante?, placa?, inicio, duracionHoras }` → visita con `codigoCorto` y `codigoQR`. `GET /conjunto/cupos-visitantes` → `{ total, ocupados }`.

## CU-1.04.02 Registrar un visitante frecuente
**Como** residente **quiero** registrar una sola vez a quien viene seguido (niñera, personal de servicio) **para** no repetir el registro cada día.

- **Superficie y pantalla:** C4 Registrar visitante («Frecuente»).
- **Referencia de diseño:** prototipo `/residente/visitantes/nuevo` | componente `NuevoVisitante.tsx`.
- **Reglas de negocio:**
  - Días de la semana y franja horaria, con fecha de fin opcional. Cada día es una visita de máximo 24 horas. *Fuente:* F4 › Tipos de visitante.
  - Si «Hasta» es antes de «Desde», la franja termina al otro día.
  - Pasada la fecha de fin, el QR deja de servir y sale como vencido.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /unidades/{unidadId}/visitas` `{ tipo: "frecuente", nombreVisitante, placa?, franja: { dias, desde, hasta, fechaFin? } }`.

## CU-1.04.03 Bloqueo de visitantes por mora
**Como** administradora **quiero** que, si el conjunto lo decide, la unidad en mora no registre visitantes nuevos **para** aplicar el reglamento con debido proceso.

- **Superficie y pantalla:** C4 Registrar visitante (bloqueado y comprobante en validación).
- **Referencia de diseño:** prototipo `/residente/visitantes/nuevo` (escenarios «Bloqueado por mora» y «Mora con comprobante en validación») | componente `NuevoVisitante.tsx`.
- **Reglas de negocio:**
  - Solo con la regla «Bloquear visitantes por mora» encendida (apagada por defecto) y desde las cuotas vencidas que fije el conjunto (2 por defecto). *Fuente:* F4, `brief.md` › Mora, `STATUS.md` › 2026-12-11 (correcciones).
  - Con un comprobante en validación el bloqueo se suspende. *Fuente:* `edge-cases.md` E9 (H04).
  - Al residente se le explica el motivo y cómo ponerse al día, con enlace a Mi cuenta. *Fuente:* `screens.md` › Decisión 5.
  - El backend también rechaza la creación, no solo la pantalla.
- **Dependencias:** E02 (estado de cuenta y bloqueos), E09 (regla).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /unidades/{unidadId}/bloqueos` → `{ visitantes: bool, suspendidoPorComprobante: bool }`. `POST /visitas` responde 403 con el motivo si aplica.

## CU-1.04.04 Ver y compartir el QR
**Como** residente **quiero** compartir el QR por WhatsApp o copiar el enlace **para** que mi visita lo muestre en portería.

- **Superficie y pantalla:** C4 QR del visitante.
- **Referencia de diseño:** prototipo `/residente/visitantes/[id]` (escenarios «Con datos», «Cargando», «Error», «No existe») | componentes `app/residente/visitantes/[id]/QrVisita.tsx` y `DetalleVisita.tsx` | estados: `states-edge-cases.md` › «QR de la visita».
- **Reglas de negocio:**
  - Un QR por visitante, con un código corto de 6 caracteres debajo para dictarlo o escribirlo si la caseta no tiene cámara. Sin O, 0, I ni 1, y único. *Fuente:* F4 › Decisión 4, F5 › Casos borde, `visitas.ts` (`codigoCortoNuevo`).
  - El enlace público es `https://<dominio>/v/<código>`. Dominio: *Dato pendiente*.
  - Un enlace viejo muestra «Esta visita ya no existe», no un 404. *Fuente:* `edge-cases.md` E8.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /visitas/{id}`, `GET /v/{codigoCorto}` (pase público de la visita, sin datos del residente).

## CU-1.04.05 Cancelar una visita
**Como** residente **quiero** cancelar una visita **para** que su QR deje de servir al instante.

- **Superficie y pantalla:** C4 QR del visitante, diálogo.
- **Referencia de diseño:** prototipo `/residente/visitantes/[id]` (escenario «Error al cancelar o extender») | componente `QrVisita.tsx`.
- **Reglas de negocio:** el QR deja de servir al instante; portería ve «El residente canceló la visita». *Fuente:* F4 › Casos borde.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /visitas/{id}/cancelar`.

## CU-1.04.06 Extender una visita vencida
**Como** residente **quiero** extender una visita que se alargó **para** que mi visita no quede como vencida.

- **Superficie y pantalla:** C4 QR del visitante, diálogo «Extender visita».
- **Referencia de diseño:** prototipo `/residente/visitantes/[id]` | componente `QrVisita.tsx` (`opcionesExtension`).
- **Reglas de negocio:**
  - Nunca más de 24 horas desde la entrada, o desde el inicio si aún no entró. Las opciones (1, 2, 4 y 8 horas desde ahora) se recortan a ese tope. *Fuente:* F4 › Casos borde, `STATUS.md` › 2026-12-11 (wireframes F2, F5 y F4).
  - Si ya cumplió el tope, solo queda registrarla de nuevo.
  - El mismo QR sigue sirviendo.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /visitas/{id}/extender` `{ fin }` → 422 si `fin` supera el tope.

## CU-1.04.07 Ver mis visitantes
**Como** residente **quiero** ver mis visitas próximas, las que están adentro, las frecuentes y las vencidas **para** saber quién llegó y qué QR sigue activo.

- **Superficie y pantalla:** C4 Mis visitantes.
- **Referencia de diseño:** prototipo `/residente/visitantes` | componentes `app/residente/visitantes/MisVisitantes.tsx` y `visitas.ts` | estados: `states-edge-cases.md` › «Mis visitantes».
- **Reglas de negocio:**
  - Filtros: Próximos, Adentro, Frecuentes y Vencidos (incluye las canceladas). Las vencidas no ofrecen «Ver QR». *Fuente:* F4 › Pantallas y estados, `visitas.ts` (`grupo`).
  - En producción la lista es solo de la unidad. En el prototipo se ven todas las del conjunto para mostrar cada estado (*Supuesto* del wireframe).
  - El propietario que no vive en la unidad no registra visitantes (E06, CU-1.06.12).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /unidades/{unidadId}/visitas?grupo=`.

## CU-1.04.08 Estado del QR
**Tarea** `@backend`

- **Qué:** una sola función que decide el estado de una visita a una hora dada, la que usan C4 y portería (E05). *Fuente:* `data/visitas.ts` (`estadoQR`).
  - Orden: otro conjunto, cancelado, aún no vigente, y luego vigente o vencido (puntual) o vigente, fuera de horario o vencido (frecuente).
  - Horas y días en la zona de Bogotá (E00, CU-1.00.04).
- **Endpoints (*Supuesto*):** interno; lo expone `GET /porteria/buscar` (E05).

## CU-1.04.09 En el conjunto ahora
**Como** vigilante **quiero** ver quién está adentro, cuánto le queda y qué visitas vencieron **para** registrar salidas y entregar el turno.

- **Superficie y pantalla:** B2 En el conjunto ahora.
- **Referencia de diseño:** prototipo `/porteria/adentro` | componente `app/porteria/adentro/Adentro.tsx` | estados: `states-edge-cases.md` › «En el conjunto ahora».
- **Reglas de negocio:**
  - Las vencidas van primero, con alerta. No hay sanción automática en el MVP 1; se avisa al residente, que puede extender. *Fuente:* F4 › Decisión 3.
  - Registrar la salida libera el cupo y queda en la bitácora; tiene «Deshacer» (E00, CU-1.00.06).
  - Las frecuentes vencen al final de su franja de hoy.
  - Sin conexión, las salidas quedan en cola: modo sin conexión de E09.
- **Dependencias:** E05 (entradas), E09 (turno y modo sin conexión).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /porteria/adentro`, `POST /visitas/{id}/salida`.

## CU-1.04.10 Aviso de visita vencida
**Historia** `@backend`

**Como** residente **quiero** saber cuando mi visita pasó su hora **para** extenderla o pedirle que salga.

- **Reglas:** al vencer una visita que sigue adentro se avisa al residente (app y correo) y queda la alerta en B2. *Fuente:* F4 › Flujo (P9).

## CU-1.04.11 Cancelar los frecuentes de quien se va
**Historia** `@backend`

**Como** propietario **quiero** que los visitantes frecuentes de mi arrendatario se cancelen cuando se va **para** que nadie siga entrando con un QR viejo.

- **Reglas:** al cerrarse el acceso del residente (mudanza, fin de contrato o retiro del arrendatario) sus visitas frecuentes y futuras quedan canceladas. *Fuente:* F4 › Casos borde.
- **Dependencias:** E06.

---

## Fuera de estos tickets
- Reservar el cupo por franja al registrar: alternativa que F4 dejó como propuesta; se aprobó ocupar el cupo al entrar.
- Sanción automática por visita vencida: no en el MVP 1 (F4).
- Foto del visitante: no se pide (F4, T1).
- Tiempo que se guardan los datos del visitante: *Supuesto* de F4, lo define el abogado con el conjunto.
- Resultado de portería al escanear el QR: E05, CU-1.05.04.
- Modo sin conexión de la caseta: E09.
