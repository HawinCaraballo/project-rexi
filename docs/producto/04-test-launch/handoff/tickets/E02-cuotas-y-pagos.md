# E02 Cuotas del mes y pagos

> Sale de `02-plan/flows/F2-cuotas-y-pagos.md` (aprobado el 2026-12-11, con las correcciones A7 y A8). Superficies A (A1, A5) y C (C2).
> Pruebas que atiende: **S9** (cuotas que cuadran con la contabilidad) y **S10** (el residente consulta y reporta su pago). Resuelve **P1**.
> Criterios de aceptación: `E02-cuotas-y-pagos.feature`. Reglas transversales: `E00-transversal.md`.
> Datos de ejemplo: `prototype/src/data/cuotas.ts`, `pagos.ts` y `escenarios.ts`. Cuota de diciembre de 2026: $ 810.000 en las unidades de 72 m² y $ 630.000 en las de 56 m² (incluye la extraordinaria «Impermeabilización de cubiertas»). Residente de la demo: Camila Herazo Díaz, A-103.

**Regla de fondo:** en el MVP 1 la plataforma **no mueve dinero**. El pago se hace por fuera; la administradora lo registra o valida el comprobante del residente. La pasarela llega después. *Fuente:* F2 › Decisión 1, `brief.md`.

**Almacén de la demo:** `lib/demo/store.ts` guarda `pagos` (tipo `Pago` de `data/tipos.ts`: `unidadId`, `cuotaIds`, `monto`, `fecha`, `medio`, `referencia`, `origen`, `estado`, `reportadoPor`, `motivo`). Subir, validar, rechazar, registrar y anular escriben ahí. Las cuotas (`Cuota`) salen de datos fijos.

---

## CU-1.02.01 Bloquear la generación si la estructura no está lista
**Como** administradora **quiero** que el sistema me diga qué falta antes de generar cuotas **para** no cobrar mal.

- **Pantalla:** A5 Generar cuotas.
- **Referencia de diseño:** prototipo `/administradora/cuotas/generar?estado=bloqueado`; componente `03-design-build/prototype/src/app/administradora/cuotas/generar/GenerarCuotas.tsx`; estados en `04-test-launch/handoff/states-edge-cases.md` › «Generar cuotas».
- **Reglas:** se bloquea si los coeficientes no suman entre 99,99 % y 100,01 % o si falta el presupuesto anual (cuota por coeficiente). Cada motivo lleva a donde se corrige: coeficientes a Estructura, presupuesto a Datos del conjunto. *Fuente:* F2a (B1), H09, H10, `edge-cases.md` › `/cuotas/generar`.
- **Dependencias:** CU-1.01.04, CU-1.01.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/cuotas/requisitos` → `{ listo, motivos[] }`.

## CU-1.02.02 Elegir el periodo y ver la vista previa
**Como** administradora **quiero** ver cuánto paga cada unidad antes de generar **para** revisar que cuadre con la contabilidad.

- **Pantalla:** A5 Generar cuotas, pasos «Periodo» y «Vista previa».
- **Referencia de diseño:** igual que CU-1.02.01 (`/administradora/cuotas/generar`).
- **Reglas:** *Fuente:* F2 › Reglas del cálculo, Rexi PRD §4.3.
  - Cuota por coeficiente: (coeficiente de la unidad + del parqueadero + del depósito) × presupuesto anual ÷ 12. Cuota fija: el mismo valor para todas.
  - Columnas: Base, Parqueadero, Depósito, Extraordinaria, Interés de mora, Saldo a favor (resta) y Total.
  - Resumen: total del conjunto, unidades, con interés de mora y ajustadas a mano.
  - Si el mes ya tiene cuotas, solo se generan las unidades que faltan; nunca se duplica. Si no falta ninguna, el principal es «Elegir otro mes». *Fuente:* F2 › Casos borde, `STATUS.md` › 2026-12-11 (wireframes F2).
  - El saldo a favor ya se descuenta en la vista previa.
  - Presupuesto cambiado a mitad de año: la vista previa usa el valor nuevo y las cuotas ya generadas no cambian.
- **Dependencias:** CU-1.02.01, CU-1.02.12 (interés).
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/cuotas/vista-previa?periodo=2027-01&limite=2027-01-15`.

## CU-1.02.03 Ajustar a mano la cuota de una unidad
**Como** administradora **quiero** ajustar el total de una unidad con un motivo **para** corregir un caso puntual sin tocar la fórmula.

- **Pantalla:** A5 Generar cuotas, diálogo «Ajustar».
- **Referencia de diseño:** `GenerarCuotas.tsx` › `AjusteDialog`.
- **Reglas:** el ajuste y su motivo quedan en el historial; la fila muestra «Ajustada». *Fuente:* F2a (F1).
- **Dependencias:** CU-1.02.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `PUT /cuotas/borrador/{periodo}/ajustes/{unidadId}` con `{ total, motivo }`.

## CU-1.02.04 Generar las cuotas como borrador
**Como** administradora **quiero** generar primero un borrador **para** poder anularlo o regenerarlo antes de que lo vean los residentes.

- **Pantalla:** A5 Generar cuotas, paso «Generar».
- **Referencia de diseño:** `GenerarCuotas.tsx`. Escenarios: «unidad-nueva», «error-accion», «sin-respuesta-generar».
- **Reglas:** *Fuente:* F2 › Correcciones (generar y enviar son dos pasos), `correcciones-plan.md` A7.
  - El borrador no lo ven los residentes.
  - Desde el borrador: «Enviar recibos», «Revisar y regenerar» o «Anular borrador». Anular no borra: queda en el historial.
  - Unidad nueva a mitad de mes: se puede crear su cuota desde la vista previa del mes ya generado. *Supuesto:* paga la cuota completa; el prorrateo está por definir.
  - Generar es una acción que no se repite a ciegas (E00, CU-1.00.08).
- **Dependencias:** CU-1.02.02.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /conjuntos/{id}/cuotas/generar` (idempotente) → cuotas en estado `borrador`; `POST /cuotas/borrador/{periodo}/anular`.

## CU-1.02.05 Enviar los recibos
**Como** administradora **quiero** enviar los recibos en un paso aparte, con una confirmación que nombre el conjunto **para** no mandarlos por error.

- **Pantalla:** A5 Generar cuotas, paso «Enviar recibos».
- **Referencia de diseño:** `GenerarCuotas.tsx`. Escenarios: «enviando», «sin-respuesta-enviar», «error-accion». Captura `03-design-build/direccion-visual/estados/03-generar-enviando.png`.
- **Reglas:**
  - La confirmación nombra el conjunto, el mes, el número de recibos y el total. *Fuente:* F2 › Correcciones (hallazgo 7 de `ux-review.md`).
  - Cada unidad recibe su recibo en PDF y un aviso por app y correo. Después del envío, una cuota solo se corrige con una nota de ajuste.
  - Avance «Recibos enviados» con «n de total»; a los 10 s, aviso de que sigue y «Cancelar envío». Cancelar detiene lo que falta; lo enviado no se devuelve (*Supuesto*).
- **Dependencias:** CU-1.02.04.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /cuotas/{periodo}/enviar` (idempotente, trabajo en cola) y `GET /cuotas/{periodo}/envio` con el avance.

## CU-1.02.06 Consultar mi cuenta (residente)
**Como** residente **quiero** ver mi saldo, mis cuotas y su estado **para** saber si estoy al día y qué tengo bloqueado.

- **Pantalla:** C2 Mi cuenta.
- **Referencia de diseño:** prototipo `/residente/mi-cuenta?unidad=A-103`; componente `app/residente/mi-cuenta/MiCuenta.tsx`; estados en `states-edge-cases.md` › «Mi cuenta». Escenarios por unidad: A-204 al día, A-103 pendiente, A-303 en mora, B-102 en validación, A-402 rechazado, A-401 saldo a favor.
- **Reglas:**
  - Estados de la cuenta: pagado, pendiente, en validación y en mora, con la explicación de `statusHelpResidente` (`components/ui/StatusTip.tsx`).
  - El residente sin mora no ve nada de mora. Al que está en mora se le dice qué tiene bloqueado y que su acceso y el de su familia no cambian. *Fuente:* `screens.md` › Decisión 5, `brief.md` (al residente nunca se le niega la entrada).
  - Cada cuota tiene su detalle y su recibo.
  - El arrendatario ve y paga la cuota, pero el paz y salvo es del propietario. *Fuente:* F6 › Decisión 5, `STATUS.md` › 2026-12-11 (F6 aprobado).
- **Dependencias:** CU-1.02.05.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /unidades/{id}/cuenta` → `ResumenCuenta` + `saldoPorCuota[]` + pagos.

## CU-1.02.07 Subir el comprobante de pago (residente)
**Como** residente **quiero** subir la foto o el PDF de mi consignación **para** que la administración registre mi pago sin que yo vaya a la oficina.

- **Pantalla:** C2 Mi cuenta, diálogo «Subir comprobante».
- **Referencia de diseño:** `MiCuenta.tsx` › `SubirComprobante`.
- **Reglas:** *Fuente:* F2b, F2 › Decisión 2 y Correcciones (H04).
  - Archivo (foto o PDF), monto, fecha y cuota que paga son obligatorios; «Varias cuotas» reparte de la más antigua a la más reciente.
  - El comprobante queda «en validación» y aparece en los pendientes de la administradora. No cambia el saldo hasta que se valide.
  - Mientras está en validación, los bloqueos por mora de la unidad se suspenden.
  - Lo puede subir el arrendatario; el pago queda a nombre de quien lo reportó.
  - Adjuntos PDF, JPG o PNG de hasta 10 MB (*Supuesto*, `edge-cases.md` › Resultado).
- **Dependencias:** CU-1.02.06.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /unidades/{id}/comprobantes` (multipart) → `Pago` con `origen: comprobante_residente`, `estado: en_validacion`.

## CU-1.02.08 Validar o rechazar un comprobante
**Como** administradora **quiero** comparar cada comprobante con lo recibido en la cuenta y validarlo o rechazarlo **para** que el saldo de la unidad sea real.

- **Pantallas:** A5 Comprobantes por validar; A1 Inicio (pendientes).
- **Referencia de diseño:** prototipo `/administradora/cuotas/comprobantes`; componente `app/administradora/cuotas/comprobantes/Comprobantes.tsx` (antigüedad en `comprobantes/datos.ts`); estados en `states-edge-cases.md` › «Comprobantes por validar».
- **Reglas:**
  - «Validar pago» aplica el pago y envía el recibo. «Rechazar» pide un motivo que ve el residente; los bloqueos por mora vuelven y se le avisa. *Fuente:* F2b (V1, V2), H04.
  - «En espera de verificar en el banco»: el comprobante sigue en validación con la etiqueta «En espera de banco» y los bloqueos siguen suspendidos. *Fuente:* `edge-cases.md` › `/cuotas/comprobantes` (B09).
  - Misma referencia que un pago aplicado: aviso antes de aprobar. *Fuente:* F2 › Casos borde.
  - Un comprobante con más de 5 días sin validar se resalta en rojo (*Supuesto* N = 5).
  - Validar, rechazar y dejar en espera se pueden deshacer (8 s).
- **Dependencias:** CU-1.02.07.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /conjuntos/{id}/comprobantes?estado=en_validacion`; `POST /pagos/{id}/validar`; `POST /pagos/{id}/rechazar` con `{ motivo }`; `POST /pagos/{id}/en-espera`.

## CU-1.02.09 Registrar un pago recibido directamente
**Como** administradora **quiero** registrar un pago por consignación, transferencia o efectivo **para** que la unidad quede al día aunque el residente no use la app.

- **Pantalla:** A5 Estado de cuenta por unidad, diálogo «Registrar pago».
- **Referencia de diseño:** prototipo `/administradora/cuotas/estado-de-cuenta`; componente `app/administradora/cuotas/estado-de-cuenta/EstadoDeCuenta.tsx` › `RegistrarPago`; estados en `states-edge-cases.md` › «Estado de cuenta».
- **Reglas:** *Fuente:* F2b (P, Q).
  - Monto, fecha y medio son obligatorios; la referencia es opcional.
  - Pago exacto: la unidad queda al día y se quitan los bloqueos por mora.
  - Pago de más: saldo a favor para la próxima cuota.
  - Abono: queda saldo pendiente, aplicado primero a intereses y luego a la cuota más antigua. **Bloqueado:** el orden de aplicación lo confirma el contador o el abogado (`STATUS.md` › Preguntas abiertas).
  - Cada pago aplicado tiene recibo y aviso al residente.
- **Dependencias:** CU-1.02.05.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /unidades/{id}/pagos` con `{ monto, fecha, medio, referencia }` → `Pago` con `origen: registro_administradora`, `estado: aplicado`.

## CU-1.02.10 Anular un pago registrado por error
**Como** administradora **quiero** anular un pago con un motivo **para** corregir un error sin perder la trazabilidad.

- **Pantalla:** A5 Estado de cuenta, diálogo «¿Anular este pago?».
- **Referencia de diseño:** `EstadoDeCuenta.tsx` › `AnularPago`. Escenario «anular-mora».
- **Reglas:** el pago no se borra: queda «Anulado» con el motivo y el saldo se recalcula. Si la unidad vuelve a quedar en mora, el aviso lo dice, vuelven los bloqueos y se avisa al residente. *Fuente:* F2 › Decisión 3 y Casos borde, `edge-cases.md` › `/cuotas/estado-de-cuenta` (B10).
- **Dependencias:** CU-1.02.09.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `POST /pagos/{id}/anular` con `{ motivo }`.

## CU-1.02.11 Recibo y paz y salvo
**Como** administradora o propietario **quiero** descargar el recibo de un pago y el paz y salvo de una unidad al día **para** tener el soporte.

- **Pantallas:** A5 Estado de cuenta; C2 Mi cuenta.
- **Referencia de diseño:** `EstadoDeCuenta.tsx` › `Recibo`; `MiCuenta.tsx` › `DetalleCuota`.
- **Reglas:** el recibo trae número, unidad, propietario, fecha, medio, referencia, cuota a la que se aplicó y monto; se descarga en PDF o se reenvía. El paz y salvo solo aparece sin saldo pendiente y solo para el propietario. *Fuente:* `design-system.md` › Recibo por pago, F6 › Qué puede hacer cada uno.
- **Dependencias:** CU-1.02.09.
- **Repos:** `@backend` `@web`.
- **Endpoints (*Supuesto*):** `GET /pagos/{id}/recibo.pdf`, `POST /pagos/{id}/recibo/reenviar`, `GET /unidades/{id}/paz-y-salvo.pdf`.
- *Dato pendiente:* formato legal del paz y salvo y la numeración del recibo (el prototipo usa «RC-» de ejemplo).

## CU-1.02.12 Interés de mora y recordatorios
**Tarea** `@backend`

- **Interés:** simple, sobre la cuota vencida, por días: capital × tasa mensual × días ÷ 30. Nunca compuesto. *Fuente:* F2 › Reglas del cálculo, `data/cuotas.ts` (`interesSimple`).
  - **Bloqueado:** el tope (1,5 veces el interés bancario corriente, Ley 675 art. 30) y la prohibición del interés compuesto los confirma el abogado (`STATUS.md` › Preguntas abiertas). La tasa del prototipo (1,5 % mensual) es *Supuesto*.
- **Recordatorios:** salen antes del vencimiento y el día límite, por app y correo. *Dato pendiente:* cuántos días antes.
- **Mora:** una cuota sin pagar después de su fecha límite queda vencida. Los bloqueos por mora y su umbral viven en E09 (CU-1.09.07).

---

## Fuera de estos tickets
- Pantalla «Mora y recordatorios» de A5 (tasa con tope y simulación): no está en las rutas del prototipo y depende del tope legal.
- Cuotas extraordinarias como pantalla propia (en el prototipo solo aparecen como columna de la vista previa).
- Interés compuesto y multas (descartados en F2 y fuera del MVP 1).
- Pasarela de pago.
