# E06 Activar al residente e invitar a su arrendatario

> Sale de `02-plan/flows/F6-activar-residente.md` (aprobado el 2026-12-11, corregido con las decisiones del CEO tras la simulación: H06, H07 y hallazgo 11). Superficies A (A3) y C (C0, C1, C6).
> Prueba que atiende: **S1**, el residente entra solo y sin ayuda. Resuelve **P2**: la base de residentes vive en el sistema y no en la memoria del portero.
> Criterios de aceptación: `E06-activar-residente.feature`. Reglas transversales: `E00-transversal.md`.
> Datos de ejemplo: `prototype/src/data/residentes.ts` (40 propietarios y 10 arrendatarios inventados, correos en `example.com`) y `prototype/src/app/administradora/residentes/datos.ts` (estados de la cuenta *Supuesto*).

**Reglas de fondo** (*Fuente:* F6, `brief.md`):
- La administradora controla la base de residentes. El propietario registra a sus arrendatarios.
- Nadie escribe contraseñas por el residente: entra con una invitación por correo, con un enlace que dura 7 días.
- La autorización de datos personales (Ley 1581) se acepta al activar la cuenta. Sin ella no hay cuenta, y portería lo atiende por su documento.
- Invitados y personal de servicio no tienen cuenta.

**Almacén de la demo:** los residentes no están en `lib/demo/store.ts`; salen de datos fijos. Los endpoints son *Supuesto* y se infieren del tipo `Residente` de `data/tipos.ts` (`unidadId`, `rol`, `nombre`, `documento`, `correo`, `telefono`, `estadoCuenta`, `viveEnLaUnidad`, `finContrato`).

---

## CU-1.06.01 Directorio de residentes
**Como** administradora **quiero** buscar residentes y filtrar por el estado de su cuenta **para** hacer seguimiento a quienes no han activado.

- **Pantalla:** A3 Directorio.
- **Referencia de diseño:** prototipo `/administradora/residentes`; componente `03-design-build/prototype/src/app/administradora/residentes/Directorio.tsx`; estados en `04-test-launch/handoff/states-edge-cases.md` › «Residentes».
- **Reglas:** búsqueda por nombre, unidad o documento; filtro «Todas», «Sin activar» (invitado o enlace vencido), «Sin cuenta» y «Retirados»; orden por nombre o unidad; 20 por página; toda la fila lleva a la ficha. *Fuente:* F6 › Pantallas (A3 Directorio).
- **Dependencias:** CU-1.06.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/residentes?q=&cuenta=&orden=&pagina=`.

## CU-1.06.02 Registrar a un propietario e invitarlo
**Como** administradora **quiero** registrar al propietario con sus unidades y enviarle la invitación **para** que active su cuenta sin que yo le cree la contraseña.

- **Pantalla:** A3 Nuevo propietario.
- **Referencia de diseño:** prototipo `/administradora/residentes/nuevo`; componente `administradora/residentes/nuevo/NuevoPropietario.tsx`; estados en `states-edge-cases.md` › «Nuevo propietario». Captura `03-design-build/direccion-visual/estados/06-residente-nuevo-incierto.png`.
- **Reglas:**
  - Obligatorios: nombre completo, documento con el tipo, celular, correo (o «No tiene correo») y al menos una unidad.
  - Sin correo queda «Sin cuenta» y portería lo encuentra por su documento. *Fuente:* F6 › Casos borde. *Supuesto* de F6 por confirmar con ingeniería: invitación por SMS o WhatsApp (fuera del MVP 1, ver E00).
  - Correo que ya existe: no se rechaza; las unidades se agregan a esa cuenta. *Fuente:* `design-system.md` › Ajustes de la auditoría de F6.
  - Varias unidades, una sola cuenta. Una unidad que ya tiene propietario lo deja como copropietario; si la vendió, se usa «Cambiar propietario». *Fuente:* F6 › Casos borde (copropietarios).
  - «Vive en la unidad»: si no vive, solo ve cuotas y arrendatarios y no aparece en portería como residente.
  - El enlace vence en 7 días. Invitar es una acción que no se repite a ciegas (E00, CU-1.00.08).
- **Dependencias:** CU-1.01.04 (unidades).
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /conjuntos/{id}/residentes` con `{ nombre, documento, celular, correo | null, unidades[], viveEnLaUnidad }` (idempotente) → envía la invitación.

## CU-1.06.03 Seguir la cuenta de un residente desde su ficha
**Como** administradora **quiero** ver en qué va la cuenta de un residente y reenviar o corregir su invitación **para** que nadie quede sin activar por un correo mal escrito.

- **Pantalla:** A3 Ficha del residente.
- **Referencia de diseño:** prototipo `/administradora/residentes/ficha?id=res-p-A-404` (y los demás escenarios de su barra); componente `administradora/residentes/ficha/Ficha.tsx`; estados en `states-edge-cases.md` › «Ficha del residente».
- **Reglas:** *Fuente:* F6 › Pantallas y Casos borde; `design-system.md` › Wireframes de F6.
  - Estados: activo, invitado, enlace vencido, sin cuenta y retirado. La ficha dice el hecho con su fecha.
  - El principal depende del estado: «Reenviar invitación», «Enviar enlace nuevo» o «Invitar por correo».
  - Corregir el correo reenvía la invitación y el enlace anterior deja de servir. Un correo de otro residente del conjunto se rechaza.
  - La ficha muestra la unidad, quién más vive ahí, vehículos, núcleo familiar, visitantes y el saldo de la unidad.
- **Dependencias:** CU-1.06.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /residentes/{id}`; `POST /residentes/{id}/invitacion` (reenviar o enlace nuevo); `PATCH /residentes/{id}` con `{ correo }`.

## CU-1.06.04 Activar la cuenta (residente)
**Como** propietario invitado **quiero** confirmar mis datos, autorizar el uso de mis datos y crear mi contraseña **para** entrar a la app sin ayuda.

- **Pantalla:** C0 Activar cuenta.
- **Referencia de diseño:** prototipo `/residente/activar` (escenarios «Vigente», «Vencido», «Ya usado», «Correo con cuenta», «No autoriza», «Error al activar»); componente `app/residente/activar/Activar.tsx`; estados en `states-edge-cases.md` › «C0 | Activar mi cuenta».
- **Reglas:**
  - Confirma nombre, unidad con su rol y correo. «Mis datos están mal» avisa a la administración y deja seguir.
  - La autorización (Ley 1581) es obligatoria y dice para qué se usan los datos, quién los ve, el responsable y los derechos. *Dato pendiente:* canal de contacto del responsable; el texto lo valida el abogado.
  - Contraseña de al menos 8 caracteres.
  - Enlace vencido (7 días): se pide uno nuevo desde la misma pantalla y se avisa a la administradora.
  - Enlace ya usado: lleva a ingresar. *Supuesto* del prototipo.
  - Correo con cuenta: pide la contraseña y agrega la unidad a esa cuenta (M01).
  - «No autorizo»: no se crea la cuenta; portería lo atiende por documento; el enlace sirve hasta que venza.
- **Dependencias:** CU-1.06.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /invitaciones/{token}`; `POST /invitaciones/{token}/activar` con `{ autorizaDatos: true, clave }`; `POST /invitaciones/{token}/reportar-datos`; `POST /invitaciones/{token}/renovar`; `POST /invitaciones/{token}/agregar-unidad`.

## CU-1.06.05 Ingresar y recuperar la contraseña
**Como** residente **quiero** ingresar con mi correo y recuperar la contraseña si la olvido **para** no depender de la administración.

- **Pantalla:** C0 Iniciar sesión y Recuperar contraseña.
- **Referencia de diseño:** prototipo `/residente/ingresar` (escenarios «Ingresar», «No coinciden», «Recuperar contraseña», «Crear contraseña nueva», «Enlace de recuperación vencido»); componente `app/residente/ingresar/Ingresar.tsx`; estados en `states-edge-cases.md` › «Ingresar».
- **Reglas:**
  - El error de ingreso no dice cuál de los dos falló.
  - Recuperar no revela si el correo existe.
  - El enlace de recuperación dura 1 hora (*Supuesto*, `edge-cases.md` › Resultado).
  - Sin conexión no se puede ingresar.
- **Dependencias:** CU-1.06.04.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /sesiones`; `POST /recuperar-clave`; `POST /recuperar-clave/{token}` con `{ clave }`.

## CU-1.06.06 Primeros pasos en el inicio
**Como** residente recién activado **quiero** una lista corta de lo que me falta **para** dejar mi hogar listo en portería.

- **Pantalla:** C1 Inicio con primeros pasos.
- **Referencia de diseño:** prototipo `/residente/inicio?nuevo=1`; componente `app/residente/inicio/Inicio.tsx` (escenarios en `residente/hogar/hogar.ts`); estados en `states-edge-cases.md` › «C1 | Inicio».
- **Reglas:** quien vive en la unidad ve «Registra tu vehículo» y «Agrega a quienes viven contigo»; el propietario que arrienda ve «Invita a tu arrendatario». La lista dice cuántos van listos y desaparece al completarse. *Fuente:* F6 › Flujo (C5), `design-system.md` › Wireframes de F6.
- **Dependencias:** CU-1.06.04; el paso del vehículo lleva a E03.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /residentes/yo/primeros-pasos`.

## CU-1.06.07 Núcleo familiar
**Como** residente que vive en la unidad **quiero** agregar a quienes viven conmigo, sin cuenta **para** que portería los reconozca por su documento.

- **Pantalla:** C6 Mi hogar › Núcleo familiar.
- **Referencia de diseño:** prototipo `/residente/hogar`; componente `app/residente/hogar/MiHogar.tsx`; estados en `states-edge-cases.md` › «Mi hogar».
- **Reglas:** nombre y documento obligatorios; un documento no se repite en el hogar; se confirma «Me autorizó, o soy su representante legal». Quitar se puede deshacer. El propietario que no vive no ve esta sección. *Fuente:* F6 › Núcleo familiar y Decisión 4 (aprobada en `STATUS.md` › 2026-12-11), `design-system.md` › Ajustes de la auditoría de F6.
- **Dependencias:** CU-1.06.04. Portería busca por documento en E05.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /unidades/{id}/nucleo` con `{ nombre, documento, autorizacion: true }`; `DELETE /unidades/{id}/nucleo/{personaId}` (baja lógica).

## CU-1.06.08 Invitar al arrendatario
**Como** propietario que arrienda **quiero** invitar a mi arrendatario con las fechas del contrato **para** que entre con su propia cuenta desde el día de la mudanza.

- **Pantalla:** C6 Invitar arrendatario.
- **Referencia de diseño:** prototipo `/residente/hogar/arrendatario`; componente `app/residente/hogar/arrendatario/InvitarArrendatario.tsx`; estados en `states-edge-cases.md` › «Invitar arrendatario».
- **Reglas:**
  - Nombre, documento, correo, inicio y fin del contrato. El fin va después del inicio y después de hoy.
  - Acceso inmediato, sin aprobación previa; la administradora lo ve y puede revocarlo. *Fuente:* `correcciones-plan.md` › B5, `STATUS.md` › 2026-12-11.
  - Correo con cuenta en el conjunto: la unidad se agrega a esa cuenta.
  - Solo el propietario invita arrendatarios.
  - Una unidad con arrendatario vigente no invita a otro hasta retirarlo (*Supuesto* del prototipo).
- **Dependencias:** CU-1.06.04.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /unidades/{id}/arrendatarios` con `{ nombre, documento, correo, inicio, fin }`.

## CU-1.06.09 Fin del contrato de arriendo
**Como** propietario **quiero** que me avisen antes de que termine el contrato y poder extenderlo **para** que mi arrendatario no se quede sin acceso por olvido.

- **Pantallas:** C6 Mi hogar; C1 Inicio; A3 Ficha del residente.
- **Referencia de diseño:** `MiHogar.tsx` (escenarios «Propietario que arrienda» y «Contrato en días de gracia»); `Ficha.tsx` (`res-a-A-301` y `res-a-B-103`).
- **Reglas:** *Fuente:* F6 › Flujo (T6, T7, T5), `correcciones-plan.md` › B3.
  - 7 días antes del fin: aviso al propietario y al arrendatario, con «Extender contrato» para el propietario.
  - Después del fin, 3 días de gracia; luego se cierra el acceso: vehículos de baja, núcleo familiar, frecuentes y reservas futuras cancelados, aviso a la administradora.
  - La nueva fecha de fin va después de la actual.
- **Dependencias:** CU-1.06.08.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `PATCH /arrendatarios/{id}` con `{ fin }`; tarea diaria que avisa y cierra accesos.

## CU-1.06.10 Retirar o revocar al arrendatario
**Como** propietario o administradora **quiero** cerrar el acceso de un arrendatario **para** que no siga entrando cuando ya no vive ahí.

- **Pantallas:** C6 Mi hogar («Retirar»); A3 Ficha del residente («Revocar acceso»).
- **Referencia de diseño:** `MiHogar.tsx` y `Ficha.tsx`.
- **Reglas:** el acceso se cierra de inmediato y se cierra todo lo suyo (vehículos, núcleo familiar, frecuentes y reservas futuras). Si retira el propietario se avisa a la administración; si revoca la administradora se avisa al propietario. *Fuente:* F6 › Flujo (línea punteada a T5), `correcciones-plan.md` › B5.
- **Dependencias:** CU-1.06.08.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /arrendatarios/{id}/retirar`.

## CU-1.06.11 Cambiar el propietario cuando se vende la unidad
**Como** administradora **quiero** registrar la venta de una unidad **para** que el vendedor pierda el acceso y el comprador reciba su invitación.

- **Pantalla:** A3 Cambiar propietario.
- **Referencia de diseño:** prototipo `/administradora/residentes/cambiar-propietario?unidad=A-303` (escenarios «Con saldo pendiente», «Con arrendatario» A-301, «Al día» A-204, «Comprador sin correo», «Tiempo agotado al confirmar»); componente `administradora/residentes/cambiar-propietario/CambiarPropietario.tsx`; estados en `states-edge-cases.md` › «Cambiar propietario».
- **Reglas:** *Fuente:* F6 › Cambio de propietario.
  - Fecha de la venta (no futura) y datos del comprador; el documento y el correo no pueden ser los del propietario actual.
  - La confirmación nombra la unidad, la fecha, lo que se cierra del vendedor y de su arrendatario, las unidades que conserva, el saldo y a quién se invita.
  - La deuda y el historial de pagos quedan en la unidad. *Supuesto:* confirmar con el abogado (Ley 675, art. 29).
  - Comprador sin correo: queda sin cuenta. Comprador con cuenta: se le agrega la unidad.
  - Acción que no se repite a ciegas.
- **Dependencias:** CU-1.06.02, E02 (saldo de la unidad).
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /unidades/{id}/cambio-propietario` con `{ fecha, comprador }` (idempotente).

## CU-1.06.12 Lo que ve cada rol del residente
**Como** residente **quiero** ver solo lo que mi rol puede hacer **para** no toparme con acciones que no me tocan.

- **Pantallas:** C1 a C6 (`Más`, Visitantes, Vehículos, Reservas, PQRS, Invitar arrendatario, Mi cuenta).
- **Referencia de diseño:** `app/residente/rol.tsx` (`SinAccesoRol`, `viveAhi`); captura `03-design-build/direccion-visual/estados/11-residente-rol-no-vive.png`; estados en `states-edge-cases.md` › E6.
- **Reglas:** *Fuente:* F6 › Qué puede hacer cada uno; `edge-cases.md` E6.
  | Acción | Propietario que vive | Propietario que no vive | Arrendatario |
  |---|---|---|---|
  | Ver la cuota y subir el comprobante | Sí | Sí | Sí |
  | Vehículos, visitantes, reservas y PQRS | Sí | No | Sí |
  | Invitar o retirar arrendatarios | Sí | Sí | No |
  | Núcleo familiar | Sí | No | Sí |
  | Paz y salvo | Sí | Sí | No |
  - Entrar por la URL a algo que el rol no usa muestra un vacío explicativo sin el botón de crear.
- **Dependencias:** CU-1.06.04.
- **Repos:** `@backend` (autorización por rol en cada endpoint) `@web`.

---

## Fuera de estos tickets
- **Corresidente** (adulto del hogar con su propia cuenta): sin pantalla ni textos en el prototipo.
- **Hoja de propietarios** en la importación (F1, propuesta sin diseñar).
- **Invitación por SMS o WhatsApp** a quien no tiene correo (F6 › *Supuesto*; los canales quedan fuera del MVP 1).
- Pendientes de F6 que el prototipo no dibuja: estados del enlace «validando», «reemplazado» y de un residente retirado; preguntar en cuál unidad vive quien tiene varias (`design-system.md` › Pendiente de F6).
