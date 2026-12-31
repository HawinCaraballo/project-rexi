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

### 3b. El interés refinanciado va aparte y no genera interés (anatocismo)
- El interés de mora causado, facturado o no, entra en la deuda, pero `RefinancingAgreement` guarda aparte `PrincipalDebt` e `InterestDebt`.
- Cada `RefinancingInstallment` reparte su valor en `PrincipalAmount` e `InterestAmount`, proporcional a la deuda; la última cuota absorbe el redondeo de ambas partes.
- `Fee` lleva `RefinancingAmount` (capital) y `RefinancingInterestAmount` (interés). `LateInterestCalculator.Principal` suma la primera y excluye la segunda, igual que hoy excluye las líneas de interés. Si una cuota del acuerdo se vence sin pagar, la mora solo corre sobre su capital.
- Al incumplir, el saldo se cobra en dos líneas: «Refinanciación · saldo por incumplimiento» y «Refinanciación · interés de mora refinanciado»; solo la primera genera mora.
- Así se respeta el Código Civil, art. 2235. Decisión del usuario; *Supuesto* hasta que el abogado lo confirme.

*Alternativa:* dejar el interés fuera del acuerdo y cobrarlo aparte. Es más seguro en lo legal, pero no resuelve toda la deuda; se descartó por decisión del usuario.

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
- Al llegar al parámetro del conjunto, el acuerdo pasa a `Breached`, las cuotas del acuerdo sin facturar se agrupan en las líneas de saldo por incumplimiento (capital e interés refinanciado, decisión 3b), que se cobran en la siguiente cuota, y se avisa por app y correo.
- El interés de mora vuelve a correr desde el vencimiento de esa cuota, solo sobre la parte de capital (decisión 3b). **No es retroactivo:** el interés congelado durante el acuerdo nunca se cobra. Decisión del usuario; *Supuesto* hasta que el abogado lo confirme.

*Alternativa:* recalcular como si no hubiera habido acuerdo y cobrar toda la mora congelada. Se descartó por decisión del usuario: es más compleja y más discutible frente al tope de la Ley 675, art. 30.

### 7. Aceptación electrónica con código de un solo uso
- El código tiene 6 dígitos y se guarda solo su hash. Vence a los 15 minutos y admite 5 intentos.
- Se envía al correo de la cuenta del propietario.
- El PDF se genera al aprobar. Al firmar, se le agrega una página de constancia con el nombre, la fecha y hora en la zona de Colombia, la IP, la huella del PDF sin la constancia y el identificador del acuerdo. Luego se guarda en `IStorageService` y se calcula la huella final.
- Es una firma electrónica simple según la Ley 527 y el Decreto 2364 de 2012. **No se exige pagaré:** el certificado de deuda que expide la administradora ya es título ejecutivo (Ley 675, art. 48), y el acuerdo firmado prueba el plan y la aceptación. Decisión del usuario; *Supuesto* hasta que el abogado lo confirme.

*Alternativas:* firma manuscrita en un PDF subido, y firma digital certificada o pagaré. Ambas se descartaron por decisión del usuario: añaden fricción y, en el segundo caso, costo y un proveedor externo.

### 7b. Abono anticipado que acorta el plazo
- Un `Payment` real con `Origin` normal y un campo nuevo, `RefinancingAgreementId`. `AccountBuilder` lo excluye del reparto a las cuotas de administración, porque paga cuotas del acuerdo que todavía no se han facturado. Sí genera recibo y sí cuenta en el recaudo.
- Se aplica a las `RefinancingInstallment` sin `FeeId`, empezando por la última: cada una queda con `PrepaidAmount` y, si se cubre del todo, con `PrepaidByPaymentId`. Si una cuota del acuerdo queda cubierta en parte, se factura solo lo que falta.
- `GenerateFeesHandler` salta las cuotas del acuerdo ya cubiertas, así que el plazo se acorta y la cuota adicional no cambia.
- **Cómo entra el abono:**
  - la administradora lo registra como pago por fuera con destino «Abono al acuerdo de refinanciación»;
  - o el residente sube un comprobante con ese destino, que pasa por la validación existente.
- No hay pago en línea: el 2026-12-10 se decidió que los pagos se hacen por fuera y que la pasarela viene después (`STATUS.md`). El abono la usará cuando exista.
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

**Acta de la política.** Para encender `refinanciacion`, la administradora MUST registrar el número y la fecha del acta del consejo o de la asamblea que aprobó la política. Se guardan en `RefinancingPolicy` (una fila por conjunto, con historial en `RuleChange`) y salen en la cláusula de antecedentes del acuerdo (`{{acta_politica}}`). Con eso, la administradora aprueba cada acuerdo sin pasar por el consejo. Decisión del usuario; *Supuesto* hasta que el abogado lo confirme.

*Alternativa:* que el consejo apruebe cada acuerdo. Da más control, pero añade un rol y hace el flujo más lento; se descartó.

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
- **Pantallas y textos.** No hay prototipo. Por decisión del usuario, se implementan backend y frontend completos. Las pantallas siguen `specs.md` y los componentes de `src/components/ui/`, y los textos se proponen en `es.json` y `en.json`, espacios de nombres `refinancing` y `refinancingTemplate`, marcados como *Supuesto*.
- **Aprobación del CEO.** El CEO MUST aprobar la visualización (capturas en 390, 768 y 1280) antes de fusionar el PR del frontend. Sus cambios de texto o de diseño se aplican en el mismo PR. Hasta entonces la funcionalidad no se activa en producción.

## Risks / Trade-offs

- [Riesgo] El texto legal no tiene la revisión de un abogado. → Mitigación: la regla viene apagada, el documento lleva el aviso de borrador, la revisión con la skill es obligatoria y la firma del abogado se registra en la versión.
- [Riesgo] Un conjunto puede redactar cláusulas abusivas. → Mitigación: las cláusulas obligatorias son fijas, la administradora confirma la revisión de su asesor y la versión queda en el historial.
- [Riesgo] Validez probatoria de un código enviado por correo. → Mitigación: constancia con IP, navegador, hora y huella, y PDF guardado sin cambios. Para el cobro se usa el certificado de deuda (Ley 675, art. 48), no el acuerdo.
- [Riesgo] Las decisiones legales de este diseño son del usuario y no de un abogado. → Mitigación: quedan como *Supuesto*, la regla viene apagada y no se activa en producción sin la revisión del abogado.
- [Riesgo] Las pantallas no salen de un prototipo aprobado. → Mitigación: el PR del frontend no se fusiona sin la aprobación del CEO.
- [Riesgo] La compensación puede confundirse con un recaudo. → Mitigación: tiene un origen propio y se excluye de los informes, los recibos y la conciliación, con pruebas.
- [Riesgo] Generar dos veces las cuotas de un mes puede cobrar dos veces la parte del acuerdo. → Mitigación: `FeeId` en `RefinancingInstallment` y un índice único `(AgreementId, Number)`.
- [Riesgo] Interacción con `interes-de-mora`, que aún no está archivado. → Mitigación: este cambio depende de él. Si se archiva antes, se agrega un delta MODIFIED en `late-interest` para la regla de congelamiento.

## Migration Plan

1. Una migración `Refinancing` con tablas nuevas en `finance`, la columna `fees.refinancing_amount` (con valor por defecto 0) y el valor nuevo de `PaymentOrigin`.
2. Las reglas nuevas no necesitan datos: sin fila guardada toman su valor por defecto, y la regla principal está apagada.
3. La plantilla base v1 entra como «Borrador sin revisión».
4. Despliegue sin efecto mientras ningún conjunto encienda la regla. Para revertir, basta apagarla; los acuerdos activos siguen hasta terminar.

## Open Questions

No quedan preguntas que bloqueen la implementación. Resueltas por el usuario el 2026-12-31:

| Pregunta | Decisión | Dónde |
|---|---|---|
| ¿Se cobra la mora congelada al incumplir? | No; la mora corre desde el incumplimiento | Decisión 6 |
| ¿Basta la firma con código? | Sí, sin pagaré | Decisión 7 |
| ¿Se refinancia el interés de mora? | Sí, aparte y sin generar interés | Decisión 3b |
| ¿El consejo aprueba cada acuerdo? | No; se registra el acta de la política | Decisión 10 |
| Textos y pantallas | Se implementan; el CEO aprueba antes de fusionar | Decisión 13 |
| Pago del abono en línea | No por ahora; pasarela después (decidido el 2026-12-10) | Decisión 7b |

Pendiente de validación externa, sin bloquear el código: el abogado confirma las cuatro decisiones legales y firma la plantilla v1; el CEO aprueba las pantallas.
