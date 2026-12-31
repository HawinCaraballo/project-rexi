# Design

## Context

- **Módulo `finance`.**
  - Una `Fee` es la suma de líneas: base, parqueadero, depósito, extraordinaria, multas, zonas comunes e interés de mora, menos el saldo a favor.
  - `GenerateFeesHandler` arma las cuotas del mes con `FeeCalculator`, `LateInterestBilling` y las partes de la extraordinaria (`ExtraordinaryChargeShare.FeeId`).
  - `AccountBuilder` reparte los pagos aplicados de la cuota más antigua a la más reciente, y cuenta como vencida la cuota con saldo pendiente y fecha límite pasada (`OverdueCount`).
  - `LateInterestCalculator` calcula interés simple sobre lo pendiente de cada cuota vencida, y `LateInterestLine` evita cobrar dos veces los mismos días.
- **Módulo `rules`.**
  - `RuleCatalog` define las reglas del panel, que son interruptores o parámetros con opciones. `RuleChange` es el historial, que solo se agrega.
  - `ArrearsBlocks` aplica los bloqueos desde `cuotas-para-bloquear`, que vale 2 por defecto, y se recalcula en cada consulta.
- **Servicios disponibles:**
  - `IPdfService` genera PDF a partir de un título y filas;
  - `IStorageService` guarda archivos;
  - `IEmailService` envía correos.
- **Consentimiento.** El único precedente es `Resident.DataConsentAt`, que guarda solo la fecha y la hora.
- **Antecedente funcional.** E02 (línea 118) muestra un ajuste manual con el motivo «Acuerdo de pago aprobado por el consejo».

## Goals / Non-Goals

**Goals:**
- Refinanciar sin interés la deuda vencida de una unidad en N meses, cobrada como una línea de la cuota de administración.
- Cumplir el flujo residente solicita → administradora aprueba → residente firma, con evidencia de la aceptación electrónica.
- Ofrecer una plantilla por conjunto con textos editables y cláusulas obligatorias, cuyas versiones quedan ligadas a cada acuerdo.
- Congelar la mora mientras el residente cumple y declarar el incumplimiento automáticamente.
- Dejar en el repositorio una revisión legal asistida por skills, con firma humana, para la plantilla base.

**Non-Goals:**
- Interés de financiación y cuota inicial.
- Firma con certificado digital de una entidad acreditada (firma digital, Ley 527 art. 28).
- Un asistente de IA dentro de la app para redactar la plantilla. El usuario no lo eligió, y la IA se usa en el repositorio.
- Acuerdos para arrendatarios. Refinanciar varias unidades en un solo acuerdo.
- Cobro jurídico o reporte a centrales de riesgo tras el incumplimiento.

## Decisions

### 1. Entidades nuevas en el esquema `finance`
- **`RefinancingAgreement`** (es un `AuditableEntity`):
  - identificación: `ComplexId`, `UnitId`, `OwnerResidentId`, `RequestId`;
  - estado: `Status`, que puede ser `Requested`, `Rejected`, `PendingSignature`, `Expired`, `Active`, `Completed`, `Breached` o `Cancelled`;
  - montos: `Debt`, `Months`, `InstallmentAmount` y `CutoffDate`;
  - documento: `TemplateVersionId`, `RenderedText`, `DocumentKey` y `DocumentSha256`;
  - fechas y motivos: `ApprovedAt`, `SignatureDeadline`, `ActivatedAt`, `RejectionReason` y `BreachedAt`.
- **`RefinancingDebtItem`**: la cuota de origen y el monto, con el detalle de la deuda que muestra el documento.
- **`RefinancingInstallment`**: `Number`, `Amount` y `FeeId?`. Igual que `ExtraordinaryChargeShare`, `FeeId` liga la cuota del acuerdo con la cuota de administración que la cobra.
- **`RefinancingEvent`**: el historial, que solo se agrega. Guarda tipo, autor, fecha y detalle en JSON.
- **`RefinancingAcceptance`**: `UserId`, `At`, `Ip`, `UserAgent`, `DocumentSha256` y `TemplateVersionId`.
- **`RefinancingOtp`**: el hash del código, su vencimiento y los intentos.
- **Índices:**
  - único sobre `(ComplexId, RequestId)` para la idempotencia;
  - único parcial sobre `UnitId` cuando el estado es `Requested`, `PendingSignature` o `Active`.

*Alternativa descartada:* reusar el ajuste manual de `Fee`. No deja plan de pagos, documento ni seguimiento.

### 2. La deuda se salda con una compensación, no con una marca en la cuota
Al firmar se crea un `Payment` con `Origin = RefinancingSettlement`, `Status = Applied` y un monto igual a la deuda. Como `AccountBuilder` reparte de la cuota más antigua a la más reciente, y la deuda está formada justamente por las cuotas vencidas más antiguas, la compensación las salda:
- `OverdueCount` baja;
- los bloqueos se levantan solos;
- `LateInterestCalculator` deja de causar interés porque el pendiente queda en 0.

Los informes de recaudo, la lista de recibos y el reenvío de recibos MUST excluir ese origen.

*Alternativa:* agregar `Fee.RefinancingId` y excluir esas cuotas en `AccountBuilder`, `LateInterestBilling`, informes y bloqueos. Obliga a tocar más consumidores y es fácil olvidar uno.

### 3. Corte de la deuda y causación de interés
- La deuda se calcula en la simulación y se **recalcula al aprobar**. Ese día queda la `CutoffDate`.
- El interés causado y no facturado hasta el corte se registra como `LateInterestLine` con un `FeeId` nulo y `RefinancingId`, para no cobrarlo dos veces.
- Entre la aprobación y la firma (5 días como máximo) no se causa interés nuevo sobre lo refinanciado. Decisión confirmada, favorable al residente.
- Si la firma no llega, la solicitud vence y esas líneas se anulan.

### 4. Cuotas del acuerdo en `GenerateFees`
- `Fee` y `FeeAmounts` suman `RefinancingAmount` al total, y la cuota muestra la línea «Refinanciación (n de N)».
- `GenerateFeesHandler` toma la siguiente `RefinancingInstallment` sin `FeeId` de cada acuerdo `Active` de la unidad y la liga a la cuota.
- Si la cuota se anula, la parte del acuerdo se libera (`FeeId = null`), igual que una extraordinaria.
- La primera cuota del acuerdo se cobra en la primera cuota de administración que se genere después de la firma.

### 5. Reparto del redondeo
Cada cuota del acuerdo vale `Math.Round(Debt / Months, 0, AwayFromZero)` y la última absorbe la diferencia (patrón de `ExtraordinaryDistribution`). Como el redondeo es hacia arriba desde la mitad, las primeras cuotas pueden salir un peso por encima y la última un peso por debajo; la suma siempre es exactamente la deuda.

### 6. Incumplimiento en una tarea diaria
- `SyncRefinancingBreachesCommand` corre con el mismo programador que `SyncArrearsNoticesCommand`.
- Cuenta como vencidas sin pagar las cuotas del acuerdo cuya cuota de administración (`FeeId`) está vencida con saldo pendiente.
- Al llegar al parámetro del conjunto, el acuerdo pasa a `Breached`, las cuotas del acuerdo sin facturar se agrupan en una sola línea, «saldo por incumplimiento», que se cobra en la siguiente cuota, y se avisa por app y correo.
- El interés de mora vuelve a correr desde el vencimiento de esa cuota. No es retroactivo: es *Supuesto* y queda como pregunta para el abogado.

### 7. Aceptación electrónica con código de un solo uso
- El código tiene 6 dígitos y se guarda solo su hash. Vence a los 15 minutos y admite 5 intentos.
- Se envía al correo de la cuenta del propietario.
- El PDF se genera al aprobar. Al firmar, se le agrega una página de constancia con el nombre, la fecha y hora en la zona de Colombia, la IP, la huella del PDF sin la constancia y el identificador del acuerdo. Luego se guarda en `IStorageService` y se calcula la huella final.
- Es una firma electrónica simple según la Ley 527 y el Decreto 2364 de 2012. *Supuesto* hasta el concepto del abogado.

*Alternativa:* firma manuscrita en un PDF subido. Se descartó por decisión del usuario.

### 7b. Abono anticipado que acorta el plazo
- Un `Payment` real con `Origin` normal y un campo nuevo, `RefinancingAgreementId`. `AccountBuilder` lo excluye del reparto a las cuotas de administración, porque paga cuotas del acuerdo que todavía no se han facturado. Sí genera recibo y sí cuenta en el recaudo.
- Se aplica a las `RefinancingInstallment` sin `FeeId`, empezando por la última: cada una queda con `PrepaidAmount` y, si se cubre del todo, con `PrepaidByPaymentId`. Si una cuota del acuerdo queda cubierta en parte, se factura solo lo que falta.
- `GenerateFeesHandler` salta las cuotas del acuerdo ya cubiertas, así que el plazo se acorta y la cuota adicional no cambia.
- **Cómo entra el abono:**
  - la administradora lo registra como pago por fuera con destino «Abono al acuerdo de refinanciación»;
  - o el residente sube un comprobante con ese destino, que pasa por la validación existente.
- El pago en línea queda como pregunta para el CEO.
- **Validaciones:** el acuerdo debe estar `Active` y el monto no puede superar el saldo no facturado. Usa `RequestId` para no duplicarse.
- Si se anula el pago, se revierte la aplicación al acuerdo.

*Alternativa:* recalcular una cuota adicional menor y conservar el plazo. Se descarta porque el usuario eligió acortar el plazo.

### 8. Plantilla en Markdown con campos y cláusulas marcadas
- **Plantilla base.** Es un recurso embebido versionado: `rexi-backend/src/Rexi.Application/Finance/Refinancing/Templates/acuerdo-refinanciacion.v1.md`. Sus metadatos van en el encabezado: versión, estado de revisión, abogado, tarjeta profesional y fecha.
- **Cláusulas.** Cada una se delimita como `## [obligatoria:incumplimiento] Incumplimiento` o `## [adicional] …`.
- **Campos.** Se escriben como `{{deuda}}`.
- **Plantilla del conjunto.** `RefinancingTemplate` es una fila por versión, que solo se agrega, con `Sections` en JSON, `ConfirmedLegalReview` y el autor.
- **Validación al guardar.** El sistema verifica que estén las cláusulas obligatorias y sus campos. Los campos desconocidos y el HTML se rechazan, para evitar inyecciones en el PDF.
- **Números en el documento.** Los montos se escriben con cifras y en letras (en español, con una función propia sin dependencias externas). Las cuotas para incumplir se escriben como «dos (2) cuotas».

*Alternativa:* un editor de texto enriquecido. Es más riesgoso de validar y se descarta para la primera versión.

### 9. `IPdfService` acepta documentos con secciones
Se agrega `PdfAgreementSpec`, con título, subtítulo, secciones (encabezado y párrafos), tabla del plan y la página de constancia. El método actual de filas no cambia.

### 10. Reglas nuevas en `RuleCatalog`
| Clave | Tipo | Valor por defecto | Opciones | Riesgo |
|---|---|---|---|---|
| `refinanciacion` | Interruptor | Apagado | — | Alto: pide confirmar que el reglamento o la asamblea lo autorizan |
| `cuotas-para-refinanciar` | Parámetro | 3 | 2, 3, 4, 6 | — |
| `meses-refinanciacion` | Parámetro | 24 | 3, 6, 10, 12, 18, 24, 36 (mínimo 2 al solicitar) | — |
| `cuotas-incumplimiento` | Parámetro | 2 | 1, 2, 3 | — |

Si la plantilla vigente no tiene revisión legal, al encender `refinanciacion` aparece una advertencia adicional.

### 11. Revisión legal asistida en el repositorio
- **Skills que se instalan** con `npx skills add` y quedan registradas en `skills-lock.json`:
  - `anthropics/knowledge-work-plugins@review-contract`, 4.5K instalaciones, para revisar el texto cláusula por cláusula;
  - `anthropics/knowledge-work-plugins@legal-risk-assessment`, 6.2K instalaciones, para clasificar los riesgos.
- **Skill propia, `.claude/skills/revision-legal-colombia/SKILL.md`.** Contiene:
  - el marco colombiano: Ley 675 de 2001 (arts. 29 y 30, mora y cobro), Ley 527 de 1999 y Decreto 2364 de 2012 (firma electrónica), Ley 1581 de 2012 (datos), Código Civil (arts. 1602 y 1546, cláusula aceleratoria), Ley 1480 de 2011 si aplica, y la tasa de usura de la Superintendencia Financiera;
  - una lista de verificación de la plantilla: cláusulas obligatorias, coherencia de campos y montos, lenguaje claro, ausencia de cláusulas abusivas e interés dentro del tope;
  - el formato del informe: hallazgos con gravedad, cláusula, texto sugerido y la marca «requiere abogado».
  - La skill propia orquesta las dos de Anthropic y deja claro que no sustituye al abogado.
- **Proceso.** Todo cambio de la plantilla base hecho con IA MUST incluir en el PR el informe de la skill en `docs/legal/revisiones/AAAA-MM-DD-acuerdo-refinanciacion-vN.md` y la firma del abogado (nombre, tarjeta profesional y fecha) antes de marcar la versión como «Revisada por abogado».
- Una verificación en CI rechaza un cambio en `Templates/acuerdo-refinanciacion.*.md` sin su informe de revisión.

### 12. Permisos y visibilidad
- Las acciones de la administradora usan la política `ManageFinance`.
- Los endpoints del residente usan `MyHome` y validan que el usuario sea el propietario de la unidad.
- Los errores de acceso a acuerdos ajenos devuelven 404.

### 13. Frontend
- **Residente.** En Mi cuenta aparece la tarjeta «Refinanciar mi deuda» solo si la unidad cumple los requisitos. El flujo sigue con el simulador (control deslizante o selección de meses), el envío y el estado. En «Por firmar» se ve el visor del documento y la firma con el código.
- **Administradora:**
  - `/administradora/cuotas/refinanciaciones`: bandeja con pestañas «Por aprobar», «Por firmar», «Activos» e «Historial», y buscador;
  - detalle del acuerdo con su historial y el PDF;
  - editor de la plantilla en `/administradora/reglas/refinanciacion` con vista previa;
  - los cuatro parámetros nuevos en `/administradora/reglas`.
- Los textos de la interfaz no están en el prototipo y quedan como *Supuesto* hasta que el CEO los apruebe. Se crean los espacios de nombres `refinancing` y `refinancingTemplate` en `es.json` y `en.json`.

## Risks / Trade-offs

- [Riesgo] El texto legal no tiene la revisión de un abogado. → Mitigación: la regla viene apagada, el documento lleva el aviso de borrador, la revisión con la skill es obligatoria y la firma del abogado se registra en la versión.
- [Riesgo] Un conjunto puede redactar cláusulas abusivas. → Mitigación: las cláusulas obligatorias son fijas, la administradora confirma la revisión de su asesor y la versión queda en el historial.
- [Riesgo] Validez probatoria de un código enviado por correo. → Mitigación: constancia con IP, navegador, hora y huella, y PDF guardado sin cambios. Se propone evaluar con el abogado la firma con certificado.
- [Riesgo] La compensación puede confundirse con un recaudo. → Mitigación: tiene un origen propio y se excluye de los informes, los recibos y la conciliación, con pruebas.
- [Riesgo] Generar dos veces las cuotas de un mes puede cobrar dos veces la parte del acuerdo. → Mitigación: `FeeId` en `RefinancingInstallment` y un índice único `(AgreementId, Number)`.
- [Riesgo] Interacción con `interes-de-mora`, que aún no está archivado. → Mitigación: este cambio depende de él. Si se archiva antes, se agrega un delta MODIFIED en `late-interest` para la regla de congelamiento.

## Migration Plan

1. Una migración `Refinancing` con tablas nuevas en `finance`, la columna `fees.refinancing_amount` (con valor por defecto 0) y el valor nuevo de `PaymentOrigin`.
2. Las reglas nuevas no necesitan datos: sin fila guardada toman su valor por defecto, y la regla principal está apagada.
3. La plantilla base v1 entra como «Borrador sin revisión».
4. Despliegue sin efecto mientras ningún conjunto encienda la regla. Para revertir, basta apagarla; los acuerdos activos siguen hasta terminar.

## Open Questions

Para el abogado, ninguna bloquea el diseño:
- ¿El incumplimiento debe restituir el interés de mora congelado, de forma retroactiva, o solo correr desde el nuevo vencimiento?
- ¿Basta la firma electrónica simple con un código por correo, o conviene exigir firma digital o un pagaré?
- ¿Se permite refinanciar el interés de mora causado (anatocismo, Código Civil art. 2235) o debe quedar aparte?
- ¿Hace falta la aprobación del consejo o de la asamblea para cada acuerdo, o basta con autorizarla una vez en el reglamento?

Para el CEO:
- Textos de la interfaz y pantallas en Stitch.
- ¿El residente podrá pagar el abono anticipado en línea (PSE) cuando exista la pasarela? Por ahora, pago por fuera o comprobante.
