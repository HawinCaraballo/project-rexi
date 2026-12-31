# Proposal

## Why

Hoy un propietario con varias cuotas vencidas solo puede ponerse al día pagando todo de una vez. Mientras tanto acumula interés de mora y sufre los bloqueos por mora (reservas, visitantes). El único antecedente es un ajuste manual con el motivo «Acuerdo de pago aprobado por el consejo» (E02, línea 118), que no deja plan de pagos, documento firmado ni seguimiento. Un acuerdo de refinanciación formal, firmado y cobrado dentro de la cuota de administración, ayuda a recuperar la cartera y da seguridad jurídica al conjunto y al residente.

## What Changes

- **Solicitud de refinanciación.** El propietario de una unidad con **3 o más cuotas vencidas** puede solicitarla desde Mi cuenta y elegir en cuántos meses pagar. Ambos números se configuran por conjunto: el umbral (3 por defecto) y el máximo de meses (24 por defecto, hasta 36; el mínimo es 2). Tiene 5 días para firmar después de la aprobación.
- **Deuda refinanciada.** Incluye todo lo vencido: cuota ordinaria, extraordinaria, multas, zonas comunes e interés de mora ya causado. La cuota adicional es igual a la deuda dividida entre los meses, redondeada al peso. Ejemplo: $1.000.000 en 10 meses da $100.000 adicionales a cada cuota. **No cobra interés de financiación.**
- **Flujo.** El residente solicita, la administradora aprueba o rechaza con motivo, y el residente firma.
- **Documento del acuerdo.** Se genera en PDF desde la plantilla del conjunto, con el plan de pagos y la **cláusula de incumplimiento**. El residente lo acepta electrónicamente en la app con un código de un solo uso enviado a su correo. Queda registro de fecha, hora, IP, versión de la plantilla y huella del PDF (*Supuesto:* Ley 527 de 1999). La copia firmada se guarda sin cambios y se envía por correo.
- **Acuerdo activo:**
  - las cuotas refinanciadas dejan de contar como vencidas, así que se levantan los bloqueos por mora;
  - el interés de mora queda **congelado** sobre lo refinanciado mientras el residente cumpla;
  - cada cuota de administración nueva suma la línea «Refinanciación (n de N)».
- **Incumplimiento.** Si quedan **2 cuotas del acuerdo** vencidas sin pagar (configurable por conjunto), el acuerdo se declara incumplido: el saldo pendiente se vuelve exigible en la siguiente cuota y la mora vuelve a correr desde ese momento, solo sobre el capital. La mora congelada no se cobra.
- **Interés refinanciado aparte.** El interés de mora que entra en el acuerdo se guarda separado del capital y nunca genera nuevo interés (Código Civil, art. 2235).
- **Acta de la política.** Para activar la regla, el conjunto registra el acta del consejo o de la asamblea que la aprobó; con eso, la administradora aprueba cada acuerdo sin pasar por el consejo.
- **Abono anticipado.** El propietario puede pagar el saldo completo o hacer abonos parciales, sin penalidad. El abono cubre las últimas cuotas del acuerdo, así que el plazo se acorta y la cuota adicional no cambia.
- **Plantilla del acuerdo:**
  - Rexi entrega una plantilla base versionada, marcada como *Supuesto* hasta la revisión de un abogado;
  - cada conjunto puede editar sus textos, pero no puede quitar las cláusulas obligatorias (objeto, valor, plan de pagos, pago anticipado, incumplimiento, tratamiento de datos y aceptación electrónica) ni los campos de datos;
  - cada versión queda guardada y cada acuerdo apunta a la versión con la que se firmó.
- **Panel de reglas.** Se agregan la regla «Refinanciación de cartera» (apagada por defecto) y los parámetros de umbral, máximo de meses y cuotas para declarar incumplimiento.
- **Revisión legal asistida.** Se instalan en el repositorio las skills `review-contract` y `legal-risk-assessment` de Anthropic, y se crea una skill propia, `revision-legal-colombia`, con el marco colombiano (Ley 675 de 2001, Ley 527 de 1999, Ley 1581 de 2012, Código Civil). Toda modificación de la plantilla base hecha con IA debe pasar por esa skill y por la firma de un abogado antes de publicarse.
- **Auditoría e idempotencia.** Cada paso del acuerdo queda en un historial que solo se agrega. La solicitud, la aprobación y la firma no se duplican por reintento.

## Capabilities

### New Capabilities
- `debt-refinancing`: requisitos para refinanciar, solicitud, aprobación, cálculo de la cuota adicional, aceptación electrónica, cobro en la cuota de administración, congelamiento de la mora, incumplimiento, cierre, auditoría e idempotencia.
- `refinancing-agreement-template`: plantilla base versionada, personalización de textos por conjunto con cláusulas y campos obligatorios, vista previa, generación del documento con cláusula de incumplimiento, y estado de la revisión legal.

### Modified Capabilities
<!-- Ninguna spec principal cambia. La regla de congelar la mora se declara en debt-refinancing; depende del cambio interes-de-mora, que todavía no está archivado. -->

## Impact

- **Backend (`finance`):**
  - entidades nuevas: `RefinancingAgreement`, `RefinancingInstallment`, `RefinancingEvent`, `RefinancingTemplate`, `RefinancingAcceptance` y `RefinancingPolicy` (acta de la política);
  - dos líneas nuevas en `Fee` y en `FeeAmounts`: capital e interés refinanciado, este último fuera de la base de la mora;
  - un origen de pago nuevo, la «compensación por refinanciación», sin recibo y fuera del recaudo;
  - cambios en `GenerateFeesHandler`, en `LateInterestBilling` (congelamiento) y en `AccountBuilder` (de forma indirecta);
  - una tarea diaria de incumplimiento;
  - una migración.
- **Reglas:** cuatro entradas nuevas en `RuleCatalog`.
- **PDF:** `IPdfService` debe admitir documentos con párrafos y tablas, no solo filas.
- **Correo:** el código de un solo uso para firmar, y la copia firmada.
- **Almacenamiento:** `IStorageService` guarda el PDF firmado.
- **Frontend:**
  - Mi cuenta: tarjeta para solicitar, simulador, documento y firma;
  - administradora: bandeja de solicitudes y acuerdos (`/administradora/cuotas/refinanciaciones`), editor de la plantilla y nuevos parámetros en `/administradora/reglas`;
  - textos en `es.json` y `en.json`, y acciones en el almacén de demostración;
  - sin prototipo previo: las pantallas y los textos se proponen y el CEO los aprueba antes de fusionar el PR del frontend.
- **Repositorio:** `.claude/skills/` (tres skills nuevas y `skills-lock.json`) y `docs/legal/` con las revisiones de la plantilla.
- **Producto:** se registra en `docs/producto/STATUS.md`. Cartera y mora figuraban como MVP 2. Las cuatro decisiones legales quedan como *Supuesto* hasta que el abogado las confirme.
