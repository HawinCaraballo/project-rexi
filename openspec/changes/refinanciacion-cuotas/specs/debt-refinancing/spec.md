## Purpose

Permitir que el propietario de una unidad con cuotas vencidas refinancie su deuda en cuotas adicionales a la cuota de administración, con aprobación de la administradora, aceptación electrónica de un acuerdo con cláusula de incumplimiento y seguimiento del cumplimiento.

## ADDED Requirements

### Requirement: El conjunto configura la refinanciación
El panel de reglas MUST ofrecer «Refinanciación de cartera», apagada por defecto, y tres parámetros por conjunto: «Cuotas vencidas para refinanciar» (3 por defecto; opciones 2, 3, 4, 6), «Máximo de meses para refinanciar» (24 por defecto; opciones 3, 6, 10, 12, 18, 24, 36; mínimo 2) y «Cuotas del acuerdo sin pagar para incumplir» (2 por defecto; opciones 1, 2, 3). Cada cambio SHALL quedar en el historial de reglas.

#### Scenario: Valores de partida
- **WHEN** la administradora abre el panel de reglas de un conjunto que nunca configuró la refinanciación
- **THEN** ve «Refinanciación de cartera» apagada, 3 cuotas vencidas, 24 meses máximo y 2 cuotas para incumplir

#### Scenario: Cambio de un parámetro
- **WHEN** la administradora cambia el máximo de meses de 24 a 36
- **THEN** el historial de reglas registra quién hizo el cambio, cuándo y el valor anterior y el nuevo, y las solicitudes nuevas permiten hasta 36 meses

#### Scenario: Activar sin plantilla revisada
- **WHEN** la administradora activa la refinanciación y la plantilla vigente del conjunto no tiene revisión legal
- **THEN** ve la advertencia de que el documento es un borrador sin revisión de abogado y debe confirmarla para activar

### Requirement: La activación registra el acta que aprueba la política
Para activar «Refinanciación de cartera», la administradora MUST registrar el número y la fecha del acta del consejo o de la asamblea que aprobó la política. El acta SHALL quedar en el historial de reglas y en la cláusula de antecedentes de cada acuerdo. Con la política aprobada, cada acuerdo MUST NOT requerir aprobación del consejo.

#### Scenario: Activar sin acta
- **WHEN** la administradora intenta activar la refinanciación sin el número o la fecha del acta
- **THEN** la regla sigue apagada y ve un error de validación en español

#### Scenario: El acta llega al documento
- **WHEN** se aprueba una solicitud en un conjunto que registró el acta 12 del 2026-11-20
- **THEN** la cláusula de antecedentes del acuerdo menciona esa acta y su fecha

### Requirement: Solo el propietario con suficientes cuotas vencidas puede solicitar
El sistema SHALL ofrecer la refinanciación solo al propietario de la unidad, con la regla activa, cuando la unidad tenga tantas cuotas vencidas como el umbral del conjunto o más, y no tenga otra solicitud o acuerdo en curso. La opción MUST NOT mostrarse al arrendatario ni en unidades bajo el umbral. El backend MUST validar lo mismo.

#### Scenario: Propietario sobre el umbral
- **WHEN** un propietario con 3 cuotas vencidas, en un conjunto con umbral de 3 y la regla activa, abre Mi cuenta
- **THEN** ve la opción «Refinanciar mi deuda»

#### Scenario: Bajo el umbral
- **WHEN** la unidad tiene 2 cuotas vencidas y el umbral es 3
- **THEN** no ve la opción, y una solicitud directa a la API recibe un error de validación en español

#### Scenario: Arrendatario
- **WHEN** un arrendatario de una unidad con 4 cuotas vencidas abre Mi cuenta
- **THEN** no ve la opción y la API rechaza la solicitud con un error de permiso

#### Scenario: Ya hay un acuerdo en curso
- **WHEN** la unidad tiene una solicitud pendiente o un acuerdo activo
- **THEN** no puede crear otra solicitud y ve el estado de la que está en curso

### Requirement: La deuda incluye todo lo vencido y se divide sin interés
La deuda a refinanciar SHALL ser la suma de lo pendiente de las cuotas vencidas a la fecha de corte (ordinaria, parqueadero, depósito, extraordinaria, multas, zonas comunes e interés facturado) más el interés de mora causado y aún sin facturar. La cuota adicional SHALL ser la deuda ÷ los meses, redondeada al peso; la diferencia de redondeo MUST ir a la última cuota. El acuerdo MUST NOT cobrar interés de financiación.

#### Scenario: Ejemplo exacto
- **WHEN** la deuda es $1.000.000 y el propietario elige 10 meses
- **THEN** el plan muestra 10 cuotas adicionales de $100.000

#### Scenario: Redondeo
- **WHEN** la deuda es $1.000.001 y elige 3 meses
- **THEN** las cuotas son $333.334, $333.334 y $333.333, y la suma es exactamente $1.000.001

#### Scenario: Cuota del mes aún no vencida
- **WHEN** la unidad tiene una cuota enviada que todavía no vence
- **THEN** esa cuota no entra en la deuda refinanciada y se paga normalmente

#### Scenario: Simulación antes de solicitar
- **WHEN** el propietario cambia el número de meses en el simulador, entre 2 y el máximo del conjunto
- **THEN** ve el detalle de la deuda, el valor de la cuota adicional y el mes de la primera y la última cuota, sin crear nada

### Requirement: El interés de mora refinanciado no genera interés
El acuerdo SHALL guardar aparte la parte de capital y la parte de interés de mora de la deuda, y cada cuota del acuerdo MUST repartirse en esas dos partes en proporción a la deuda. El interés de mora futuro MUST calcularse solo sobre la parte de capital, para no cobrar interés sobre interés (Código Civil, art. 2235).

#### Scenario: Reparto proporcional
- **WHEN** la deuda es $1.000.000, de los cuales $100.000 son interés de mora, y se refinancia a 10 meses
- **THEN** cada cuota del acuerdo es de $100.000, con $90.000 de capital y $10.000 de interés

#### Scenario: Cuota del acuerdo vencida
- **WHEN** vence sin pagar una cuota de administración que incluye una cuota del acuerdo de $90.000 de capital y $10.000 de interés
- **THEN** el interés de mora de esa cuota se calcula sobre los $90.000 y no sobre los $10.000

### Requirement: La administradora aprueba o rechaza la solicitud
La administradora del conjunto SHALL ver las solicitudes en una bandeja con la unidad, el propietario, la deuda, los meses y la fecha. SHALL poder aprobarla, lo que genera el documento para firmar, o rechazarla con un motivo obligatorio que el residente ve. Al aprobar, el sistema MUST recalcular la deuda con la fecha de corte del día de aprobación.

#### Scenario: Aprobar
- **WHEN** la administradora aprueba una solicitud
- **THEN** el acuerdo pasa a «Por firmar», se genera el documento con la deuda recalculada y el residente recibe un aviso en la app y por correo

#### Scenario: Rechazar sin motivo
- **WHEN** la administradora intenta rechazar sin escribir el motivo
- **THEN** el sistema no lo permite y muestra «Escribe el motivo del rechazo.»

#### Scenario: La unidad se puso al día antes de aprobar
- **WHEN** la unidad pagó y quedó bajo el umbral antes de que la administradora decidiera
- **THEN** la aprobación falla con un error en español y la solicitud se puede rechazar o cancelar

### Requirement: El residente acepta el acuerdo electrónicamente
El propietario SHALL leer el documento completo y aceptarlo con un código de un solo uso de 6 dígitos enviado a su correo, válido por 15 minutos y con un máximo de 5 intentos. El sistema MUST registrar usuario, fecha y hora, IP, navegador, versión de la plantilla y la huella SHA-256 del PDF. El acuerdo no firmado dentro de 5 días MUST vencer.

#### Scenario: Firma correcta
- **WHEN** el propietario marca «Leí y acepto el acuerdo» e ingresa el código correcto dentro del plazo
- **THEN** el acuerdo pasa a «Activo», el PDF firmado se guarda sin cambios, se le envía una copia por correo y se registra la aceptación

#### Scenario: Código vencido o equivocado
- **WHEN** el código es incorrecto o venció
- **THEN** el acuerdo sigue «Por firmar», se descuenta un intento y el residente puede pedir un código nuevo

#### Scenario: Vence el plazo de firma
- **WHEN** pasan 5 días desde la aprobación sin firma
- **THEN** el acuerdo pasa a «Vencido» y la unidad puede solicitar de nuevo

### Requirement: El acuerdo activo congela la deuda y se cobra en la cuota
Al activarse, las cuotas refinanciadas SHALL quedar saldadas por una compensación que no es un recaudo de dinero; por eso dejan de contar como vencidas y no generan más interés de mora. Cada cuota de administración generada después MUST sumar la siguiente cuota del acuerdo en la línea «Refinanciación (n de N)», hasta completar el plan.

#### Scenario: Se levantan los bloqueos
- **WHEN** se activa el acuerdo de una unidad bloqueada para reservas por mora
- **THEN** la unidad queda sin cuotas vencidas y el bloqueo se quita en la siguiente consulta

#### Scenario: Línea en la cuota
- **WHEN** la administradora genera las cuotas del mes siguiente a la activación
- **THEN** la cuota de la unidad suma la línea «Refinanciación (1 de 10)» por $100.000 y el total la incluye

#### Scenario: La compensación no es recaudo
- **WHEN** la administradora consulta el recaudo del mes o los recibos de la unidad
- **THEN** la compensación no aparece como pago ni genera recibo

#### Scenario: Fin del plan
- **WHEN** se paga la cuota que incluye la última cuota del acuerdo
- **THEN** el acuerdo pasa a «Cumplido» y no se agregan más líneas de refinanciación

### Requirement: El propietario puede abonar por anticipado al acuerdo
El propietario SHALL poder abonar por anticipado, sin penalidad, el saldo total o una parte del acuerdo activo. El abono MUST aplicarse a las cuotas del acuerdo aún no facturadas, empezando por la última: la cuota adicional no cambia y el plazo se acorta. El abono es un pago real que genera recibo y cuenta en el recaudo. Un abono mayor al saldo no facturado MUST rechazarse.

#### Scenario: Abono parcial acorta el plazo
- **WHEN** en un acuerdo de 10 cuotas de $100.000 con 3 ya facturadas, se aplica un abono anticipado de $250.000
- **THEN** las cuotas 10 y 9 quedan pagadas, la cuota 8 baja a $50.000, el plan termina en la cuota 8 y la cuota adicional de los meses siguientes sigue en $100.000

#### Scenario: Abono total
- **WHEN** se aplica un abono igual a todo el saldo no facturado del acuerdo
- **THEN** no se facturan más cuotas del acuerdo y este pasa a «Cumplido» cuando se paguen las cuotas de administración que ya incluían cuotas del acuerdo

#### Scenario: Abono mayor al saldo
- **WHEN** el abono supera el saldo no facturado del acuerdo
- **THEN** el sistema no lo aplica y muestra «El abono supera el saldo pendiente del acuerdo.»

#### Scenario: Registro del abono
- **WHEN** la administradora registra un pago por fuera con destino «Abono al acuerdo de refinanciación», o valida un comprobante del residente con ese destino
- **THEN** el abono se aplica al acuerdo, se genera su recibo y el residente ve el plan actualizado

### Requirement: El incumplimiento hace exigible el saldo
Una tarea diaria SHALL declarar «Incumplido» el acuerdo cuando haya tantas cuotas del acuerdo vencidas sin pagar como el parámetro del conjunto. Desde ese momento, el saldo no facturado MUST cobrarse completo en la siguiente cuota, con el interés de mora normal desde su vencimiento solo sobre el capital. El interés congelado durante el acuerdo MUST NOT cobrarse. Se MUST avisar al residente y a la administradora.

#### Scenario: Dos cuotas sin pagar
- **WHEN** el parámetro es 2 y vencen sin pagar las cuotas que incluyen las cuotas 3 y 4 del acuerdo
- **THEN** el acuerdo pasa a «Incumplido», la siguiente cuota suma «Refinanciación · saldo por incumplimiento» y «Refinanciación · interés de mora refinanciado» con el saldo de las cuotas 5 a 10, y se avisa al residente y a la administradora

#### Scenario: Sin cobro de la mora congelada
- **WHEN** un acuerdo de 10 meses se incumple en el mes 4
- **THEN** no se factura el interés de mora de los meses 1 a 4 sobre la deuda refinanciada; la mora corre solo desde el vencimiento de la cuota con el saldo

#### Scenario: Se pone al día antes de la tarea
- **WHEN** la unidad paga una de las dos cuotas vencidas antes de que corra la tarea diaria
- **THEN** el acuerdo sigue «Activo»

### Requirement: La refinanciación deja historial y no se duplica por reintento
Cada solicitud, aprobación, rechazo, envío de código, firma, vencimiento, cuota facturada, abono anticipado, incumplimiento, cumplimiento y cancelación SHALL quedar en un historial del acuerdo que solo se agrega, con quién, cuándo y el detalle. La solicitud, la aprobación, la firma y el abono MUST aceptar un identificador de petición y devolver el mismo resultado si se repiten.

#### Scenario: Doble clic al solicitar
- **WHEN** el residente envía dos veces la misma solicitud con el mismo identificador
- **THEN** existe una sola solicitud y ambas respuestas la devuelven

#### Scenario: Consultar el historial
- **WHEN** la administradora abre el detalle de un acuerdo
- **THEN** ve en orden cronológico cada evento con su autor y fecha, y puede descargar el PDF firmado

### Requirement: Solo la administración del conjunto y el propietario ven el acuerdo
Las acciones de la administradora SHALL requerir el permiso de finanzas del conjunto. El propietario SHALL ver solo los acuerdos de sus unidades. Los demás residentes y la portería MUST NOT poder ver solicitudes, acuerdos ni documentos.

#### Scenario: Otro residente
- **WHEN** un residente pide por la API el acuerdo de otra unidad
- **THEN** recibe un error de no encontrado
