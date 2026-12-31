# Tasks

## 1. Skills de revisión legal en el repositorio

- [ ] 1.1 Instalar `anthropics/knowledge-work-plugins@review-contract` y `anthropics/knowledge-work-plugins@legal-risk-assessment` en `.claude/skills/` con `npx skills add` y registrarlas en `skills-lock.json`. Verificar que ambas carpetas tengan `SKILL.md` y que `skills-lock.json` tenga su commit y hash.
- [ ] 1.2 Crear `.claude/skills/revision-legal-colombia/SKILL.md` (más su copia en `.agents/skills/` si aplica) con:
  - el marco colombiano: Ley 675 de 2001 (arts. 29 y 30), Ley 527 de 1999 y Decreto 2364 de 2012, Ley 1581 de 2012, Código Civil (arts. 1546, 1602 y 2235), Ley 1480 de 2011 y la tasa de usura de la Superintendencia Financiera;
  - la lista de verificación de la plantilla de refinanciación;
  - el formato del informe;
  - la orquestación de las dos skills de 1.1;
  - el aviso de que no sustituye al abogado.

  Verificar invocando la skill sobre un texto de prueba y comprobando que el informe trae hallazgos con gravedad, cláusula y la marca «requiere abogado».
- [ ] 1.3 Crear `docs/legal/README.md` con el proceso: cambio de la plantilla con IA → informe de la skill en `docs/legal/revisiones/` → firma del abogado → versión marcada «Revisada por abogado». Agregar la regla a `CLAUDE.md` (o `AGENTS.md`), en la sección de backend. Verificar que el README enlaza la skill y la plantilla.

## 2. Plantilla base del acuerdo

- [ ] 2.1 Redactar `rexi-backend/src/Rexi.Application/Finance/Refinancing/Templates/acuerdo-refinanciacion.v1.md` usando la skill `revision-legal-colombia`:
  - las cláusulas obligatorias: partes, antecedentes (con `{{acta_politica}}`), objeto, deuda y detalle (capital e interés aparte), plan de pagos, pago anticipado, congelamiento del interés, incumplimiento con cláusula aceleratoria (sin cobro de la mora congelada), datos personales, aceptación electrónica y firma;
  - los campos `{{…}}`;
  - el encabezado con «Borrador sin revisión».

  Guardar el informe en `docs/legal/revisiones/<fecha>-acuerdo-refinanciacion-v1.md`. Verificar que el informe no tiene hallazgos de gravedad alta sin resolver.
- [ ] 2.2 Implementar el analizador de la plantilla: cláusulas marcadas `[obligatoria:…]` y `[adicional]`, campos permitidos, rechazo de HTML y de campos desconocidos. Implementar la combinación con los datos, con los números en cifras y en letras («dos (2) cuotas», «un millón de pesos ($1.000.000)»). Verificar con pruebas unitarias del escenario «Quitar un campo obligatorio» y de los números en letras.
- [ ] 2.3 Agregar una verificación en CI (un paso del workflow o una prueba de arquitectura) que falle si cambia `Templates/acuerdo-refinanciacion.*.md` sin un informe nuevo en `docs/legal/revisiones/`. Verificar con un commit de prueba local.

## 3. Dominio, datos y reglas

- [ ] 3.1 Crear en `Rexi.Domain/Finance` las clases `RefinancingAgreement` (con sus estados y transiciones válidas), `RefinancingDebtItem`, `RefinancingInstallment`, `RefinancingEvent`, `RefinancingAcceptance`, `RefinancingOtp` y `RefinancingTemplate`, más `RefinancingPlan.Split(debt, interest, months)`, que reparte capital e interés en proporción y el redondeo de ambos en la última cuota. Verificar con pruebas de «Ejemplo exacto», «Redondeo» y «Reparto proporcional» y de las transiciones de estado inválidas.
- [ ] 3.2 Agregar `Fee.RefinancingAmount` y `Fee.RefinancingInterestAmount`, sus líneas en `FeeAmounts.Total` y `PaymentOrigin.RefinancingSettlement`. Excluir `RefinancingInterestAmount` de `LateInterestCalculator.Principal`. Configurar EF Core con snake_case en `finance`, los índices únicos `(ComplexId, RequestId)` y `(AgreementId, Number)`, y el índice parcial de un solo acuerdo en curso por unidad. Generar la migración `Refinancing`. Verificar con `dotnet build` y con la migración aplicada en una base de prueba.
- [ ] 3.3 Agregar a `RuleCatalog` las reglas `refinanciacion` (interruptor, riesgo alto), `cuotas-para-refinanciar` (3), `meses-refinanciacion` (24; opciones 3, 6, 10, 12, 18, 24 y 36) y `cuotas-incumplimiento` (2), con sus opciones, y sus propiedades en `RuleSet`. Verificar «Valores de partida» y «Cambio de un parámetro» con pruebas del panel de reglas.
- [ ] 3.4 Crear `RefinancingPolicy` (número y fecha del acta por conjunto) y exigirla al encender `refinanciacion`, con el cambio en `RuleChange`. Verificar «Activar sin acta» y «El acta llega al documento».

## 4. Casos de uso del residente

- [ ] 4.1 Crear `GetRefinancingEligibilityQuery`, que devuelve si puede, el motivo, la deuda con su detalle, el rango de meses y el estado en curso, y `SimulateRefinancingQuery`. Verificar «Propietario sobre el umbral», «Bajo el umbral», «Arrendatario», «Ya hay un acuerdo en curso», «Cuota del mes aún no vencida» y «Simulación antes de solicitar».
- [ ] 4.2 Crear `RequestRefinancingCommand` con `RequestId`, validación de FluentValidation y un evento en el historial. Verificar «Doble clic al solicitar» y que se rechace una solicitud con meses fuera del rango.
- [ ] 4.3 Crear `SendRefinancingCodeCommand`, con un código de 6 dígitos guardado como hash, vigencia de 15 minutos, 5 intentos y envío con `IEmailService`, y `SignRefinancingCommand`, con `RequestId`, la casilla de aceptación, la constancia, la huella SHA-256, el guardado con `IStorageService`, el `Payment` de compensación, el paso a `Active` y la copia por correo. Verificar «Firma correcta», «Código vencido o equivocado», «Se levantan los bloqueos» y que una firma repetida no cree dos compensaciones.
- [ ] 4.4 Crear los endpoints del residente en `MyHome`: elegibilidad, simulación, solicitud, código, firma, detalle y PDF, con ProblemDetails en español. Agregar un archivo `.http`. Verificar con pruebas de integración y con «Otro residente» (404).

## 5. Casos de uso de la administradora

- [ ] 5.1 Crear `ListRefinancingsQuery` (por estado y con búsqueda por unidad o propietario) y `GetRefinancingQuery` (con el detalle, el plan, el historial y el PDF), bajo la política `ManageFinance`. Verificar «Consultar el historial».
- [ ] 5.2 Crear `ApproveRefinancingCommand` con `RequestId`, que recalcula la deuda al corte, registra el interés causado como `LateInterestLine` con `RefinancingId`, combina la plantilla vigente, genera el PDF, pasa a `PendingSignature`, fija el plazo de 5 días y avisa. Crear también `RejectRefinancingCommand`, con motivo obligatorio. Verificar «Aprobar», «Rechazar sin motivo» y «La unidad se puso al día antes de aprobar».
- [ ] 5.3 Extender `IPdfService` con `PdfAgreementSpec` (secciones, tabla del plan y página de constancia) sin cambiar el método de filas. Verificar con una prueba que genere el PDF de ejemplo y compruebe que contiene la cláusula de incumplimiento con el parámetro del conjunto.
- [ ] 5.4 Crear el endpoint de la plantilla del conjunto:
  - obtener la vigente con su estado de revisión;
  - guardar una versión nueva, con la confirmación de la revisión del asesor y las validaciones de 2.2;
  - volver a la de Rexi;
  - ver el historial de versiones;
  - generar la vista previa con datos inventados.

  Verificar «Editar una cláusula», «Quitar un campo obligatorio», «Volver a la plantilla de Rexi», «Previsualizar», «Plantilla sin revisión» y «Cambio posterior de plantilla».

## 6. Cobro, mora e incumplimiento

- [ ] 6.1 Modificar `GenerateFeesHandler` para que ligue la siguiente `RefinancingInstallment` de cada acuerdo `Active` y sume la línea. Al anular una cuota, liberar su parte del acuerdo. Verificar «Línea en la cuota», que no se cobre dos veces al regenerar y «Fin del plan».
- [ ] 6.2 Excluir `RefinancingSettlement` del recaudo, los recibos, el reenvío de recibos, la conciliación y los informes de asamblea. Verificar «La compensación no es recaudo» con pruebas de cada consulta afectada.
- [ ] 6.3 Crear `SyncRefinancingBreachesCommand`, una tarea diaria con el mismo programador que la de avisos de mora. Debe declarar `Breached` al llegar al parámetro, agrupar el saldo en las líneas «saldo por incumplimiento» (capital) e «interés de mora refinanciado» de la siguiente cuota, sin facturar la mora congelada, avisar por app y correo, pasar a `Expired` las firmas vencidas (anulando sus líneas de interés) y pasar a `Completed` los acuerdos ya pagados. Verificar «Dos cuotas sin pagar», «Sin cobro de la mora congelada», «Cuota del acuerdo vencida», «Se pone al día antes de la tarea», «Vence el plazo de firma» y que la tarea sea idempotente.
- [ ] 6.4 Mostrar en el estado de cuenta y en el PDF de la cuota la línea «Refinanciación (n de N)» y la de saldo por incumplimiento. Verificar con las pruebas de `GetMyFeeReceiptPdf` y del estado de cuenta.
- [ ] 6.5 Implementar el abono anticipado (design 7b):
  - `Payment.RefinancingAgreementId`, excluido del reparto en `AccountBuilder`;
  - aplicación a las cuotas del acuerdo sin facturar, empezando por la última (`PrepaidAmount` y `PrepaidByPaymentId`);
  - `RegisterRefinancingPrepaymentCommand` con `RequestId` para la administradora;
  - el destino «Abono al acuerdo de refinanciación» en los comprobantes del residente;
  - reversión al anular el pago;
  - `GenerateFeesHandler` salta las cuotas cubiertas.

  Verificar «Abono parcial acorta el plazo», «Abono total», «Abono mayor al saldo» y «Registro del abono», y que el abono genere recibo y cuente en el recaudo.

## 7. Frontend

- [ ] 7.1 Invocar las skills `next-best-practices`, `nextjs-app-router-patterns`, `vercel-react-best-practices` y `vercel-composition-patterns`. Luego agregar los servicios y las acciones del almacén de demostración, una por endpoint, con datos inventados. Verificar con las pruebas de los servicios en modo demostración.
- [ ] 7.2 En Mi cuenta (residente):
  - la tarjeta «Refinanciar mi deuda», visible solo si cumple los requisitos;
  - el simulador con el detalle de la deuda y la cuota adicional;
  - el envío y el estado;
  - el visor del documento y la firma con código (React Hook Form + Zod);
  - el estado del acuerdo activo con sus cuotas pagadas y pendientes, y la opción de enviar un comprobante de abono anticipado.

  Los textos van en `es.json` y `en.json`, espacio de nombres `refinancing`. Verificar los escenarios del residente en 390, 768 y 1280.
- [ ] 7.3 Para la administradora:
  - crear `/administradora/cuotas/refinanciaciones`, con pestañas, buscador, aprobar, rechazar con motivo y el detalle con historial y PDF;
  - agregar los parámetros nuevos, el acta de la política y la advertencia legal en `/administradora/reglas`;
  - crear el editor de la plantilla en `/administradora/reglas/refinanciacion`, con vista previa, confirmación de la revisión del asesor, «Usar la plantilla de Rexi» e historial de versiones.

  Usar `src/components/ui`, el chip de estado y `@/i18n/navigation`. Verificar los escenarios de la administradora.
- [ ] 7.4 Ejecutar `npx next build` y `npm run check` (layout, foco, axe, texto al 200 % y alto contraste). Verificar que ambos terminen sin problemas.
- [ ] 7.5 Tomar capturas de cada pantalla nueva en 390, 768 y 1280, adjuntarlas al PR y pedir la aprobación del CEO. Los textos propuestos van marcados como *Supuesto* en la descripción. Verificar que el PR del frontend no se fusione sin la aprobación del CEO y que sus cambios queden aplicados.

## 8. Producto, documentación e integración

- [ ] 8.1 Registrar en `docs/producto/STATUS.md` la funcionalidad, los supuestos y decisiones (umbral 3, máximo de 24 meses y mínimo de 2, 2 cuotas para incumplir, firma con código, 5 días para firmar, solo el propietario, sin interés, abono anticipado que acorta el plazo, regla apagada por defecto) y las decisiones legales del 2026-12-31 (mora congelada no se cobra al incumplir, firma con código sin pagaré, interés refinanciado aparte y sin generar interés, acta de la política sin aprobación del consejo por acuerdo), marcadas como *Supuesto* hasta el concepto del abogado. Agregar la historia y los criterios de aceptación a la épica E02 (`E02-cuotas-y-pagos.md` y `.feature`). Verificar que las cuatro decisiones legales figuren en la lista para el abogado.
- [ ] 8.2 Actualizar `docs/architecture/database.md` con las tablas nuevas de `finance`. Verificar que el diagrama y la lista coincidan con la migración.
- [ ] 8.3 Prueba de punta a punta en el backend: solicitar, aprobar, firmar, generar 3 meses de cuotas, aplicar un abono anticipado parcial, dejar 2 sin pagar y ejecutar la tarea de incumplimiento, comprobando el saldo, los bloqueos y el interés en cada paso. Verificar con `dotnet test` en verde y `dotnet build` sin NU1903.

## Workflow follow-up

- Revisión del texto de la plantilla v1 por un abogado colombiano y registro de su firma antes de que un conjunto active la regla en producción.
- Confirmación del abogado de las cuatro decisiones legales del design (Open Questions).
- Aprobación del CEO de las pantallas y textos del frontend (tarea 7.5).
- Pago en línea del abono cuando exista la pasarela.
- Si `interes-de-mora` se archiva antes, agregar un delta MODIFIED en `late-interest` con la regla de congelamiento.
- Archivar con `openspec archive refinanciacion-cuotas` cuando esté implementado y verificado.
