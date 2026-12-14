# Referentes · benchmark de patrones

> Etapa 3 · Diseñar y construir. Investigación web del 2026-12-11.
> Cada afirmación lleva su fuente. Lo que no se pudo comprobar está marcado como **Supuesto** o como *No documentado públicamente*.
> Son referentes de **patrón**, no de estilo: la base visual es la de Rexi (`source-audit.md`, `tokens/tokens.json`).

## Resumen
| Producto | Categoría | Mercado | Áreas que aporta |
|---|---|---|---|
| Vivook | Administración de condominios | México, LatAm | Cartera, estado de cuenta, registro de pago, portería |
| Buildium | Administración de inmuebles y HOA | EE. UU., Canadá | Cartera, estado de cuenta, registro de pago |
| Stripe Invoicing | Fintech de cobros | Global | Cartera, registro de pago |
| Mercado Pago | Fintech de pagos | LatAm | Registro de pago (estados y motivos) |
| Wompi | Pasarela de pagos | Colombia | Registro de pago (estados) |
| Envoy Visitors | Gestión de visitantes | Global | Portería, sin conexión |
| Kisi | Control de acceso | Global | Portería (señal de resultado), sin conexión |
| Verkada (Guest y Access) | Visitantes y control de acceso | Global | Portería, sin conexión |

**Áreas:** 1 tabla de cartera, 2 estado de cuenta, 3 registro de pago, 4 resultado de portería (Autorizado / No autorizado), 5 modo sin conexión.

**Referencia legal (no es un producto):** Ciencuadras resume que en propiedad horizontal no se le puede negar al copropietario moroso el acceso a su unidad, a la portería ni al citófono ([fuente](https://www.ciencuadras.com/blog/propiedad-horizontal/que-debemos-evitar-con-un-propietario-moroso)). No cita artículos: **Supuesto** hasta que lo confirme el abogado con la Ley 675 de 2001.

---

## Fichas

### Vivook
Software mexicano de administración de condominios, con app para residentes y vigilantes.

1. **Cartera (reporte de morosos)**
   - Columnas ordenables: vivienda, clasificación presupuestal, fondo, concepto, vencimiento y saldo pendiente ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15515435-como-consultar-el-reporte-de-morosos)).
   - Filtros por días de retraso y por monto mínimo de deuda, además de vivienda, concepto y fondo ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15515435-como-consultar-el-reporte-de-morosos)).
   - Vista agrupada (saldo por vivienda) y desglosada (cada cuota vencida), exportable, con gráfica de morosidad por mes ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15515435-como-consultar-el-reporte-de-morosos)).
   - Esos mismos filtros definen quién es moroso para las restricciones de acceso y reservas: una sola definición de mora ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15515435-como-consultar-el-reporte-de-morosos)).
2. **Estado de cuenta**
   - Al aplicar un comprobante se abre el estado de cuenta de la unidad y el pago se liga al cargo; la administración también sube comprobantes desde ahí ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15441831-como-verifico-y-aplico-los-comprobantes-de-pago-de-los-residentes)).
   - Columnas del estado de cuenta: *No documentado públicamente*.
3. **Registro de pago (comprobantes)**
   - Estados del comprobante: en espera, aplicado, rechazado y duplicado ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15441831-como-verifico-y-aplico-los-comprobantes-de-pago-de-los-residentes)).
   - El detalle muestra archivo, monto declarado, fecha y comentarios; las acciones son aplicar (con referencia), rechazar, marcar duplicado o cerrar ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15441831-como-verifico-y-aplico-los-comprobantes-de-pago-de-los-residentes)).
   - El comprobante es evidencia: no crea el ingreso por sí solo. El residente recibe aviso y ve el estado ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15441831-como-verifico-y-aplico-los-comprobantes-de-pago-de-los-residentes)).
   - "Control de ingresos" filtra por periodo, vivienda y forma de pago, con acciones en lote ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15441583-que-es-el-control-de-ingresos-y-para-que-sirve)).
4. **Portería**
   - La regla de morosos impide que el residente **genere pases**; el artículo no dice que se bloquee su propia entrada ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15547307-como-activar-y-configurar-el-modulo-de-control-de-accesos)).
   - El vigilante lee el QR o registra a mano la visita sin QR, con los datos que configure la administración ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15547307-como-activar-y-configurar-el-modulo-de-control-de-accesos)).
   - Bitácora con visitante, vivienda, ingreso y salida, estado del pase (activo, anulado, caducado, ingresó) y filtros hoy, próximos y pasados ([fuente](https://intercom.help/preguntas-mas-frecuentes/es/articles/15558582-como-consultar-la-bitacora-de-control-de-accesos)).
   - Pantalla de resultado del QR: *No documentado públicamente* (el [manual del vigilante](https://www.vivook.com/wp-content/uploads/2025/10/Manual-para-Vigilante-APP.pptx_compressed.pdf) es solo imágenes).
5. **Sin conexión:** *No documentado públicamente*.

### Buildium
Software estadounidense de administración de inmuebles y HOA.

1. **Cartera:** reportes de morosos con saldos por antigüedad para ver cuánto debe cada residente ([fuente](https://www.buildium.com/news/another-day-another-dollar-older)). Tramos y columnas: *No documentado públicamente*.
2. **Estado de cuenta (ledger):** registro corrido de cargos, pagos (fecha, monto, método, referencia), ajustes y saldo después de cada movimiento; el residente lo consulta en su portal y recibe recibos en PDF ([fuente](https://www.buildium.com/dictionary/tenant-ledger/)).
3. **Registro de pago:** los pagos electrónicos pendientes quedan aparte hasta la fecha de depósito, y la conciliación separa lo pendiente de lo no cobrado ([fuente](https://www.buildium.com/blog/reporting-on-epay-transactions), artículo de 2015). Registro manual paso a paso: *No documentado públicamente*.
4. y 5. No aplican.

### Stripe Invoicing
Módulo de facturación y cobro de Stripe ([fuente única](https://docs.stripe.com/invoicing/overview)).

1. **Cartera:** cinco estados de factura (borrador, abierta, pagada, anulada, incobrable) y una señal secundaria en las abiertas, como "vencida", con tooltip.
2. **Estado de cuenta:** la página de la factura sigue disponible aunque se anule y lo indica; las notas crédito reducen el saldo.
3. **Registro de pago**
   - Un pago iniciado y sin confirmar se ve como "pendiente" en la lista mientras la factura sigue abierta: separa el estado contable del pago en curso.
   - Un pago hecho por fuera se registra cambiando el estado a pagada (`paid_out_of_band` en la API).
   - Un pago aplicado por error se deshace y la factura vuelve a abierta; anular es definitivo y conserva el rastro.
4. y 5. No aplican.

### Mercado Pago
Fintech de pagos de LatAm (API de órdenes) ([fuente](https://www.mercadopago.com.ar/developers/es/docs/checkout-api-orders/payment-management/status/transaction-status)).

3. **Registro de pago**
   - Estado general más detalle: procesado o acreditado, y acción requerida (esperando transferencia o pago).
   - Estado propio de revisión manual, distinto del análisis automático.
   - Todo rechazo trae un motivo codificado (monto insuficiente, rechazado por el emisor, riesgo alto).
- Las demás áreas no aplican.

### Wompi
Pasarela de pagos colombiana de Bancolombia ([fuente](https://docs.wompi.co/en/docs/colombia/transacciones/)).

3. **Registro de pago:** toda transacción nace pendiente y termina aprobada, declinada, anulada (solo tarjetas) o en error. El estado final se confirma en el servidor por webhook. Cómo se comportan PSE y Nequi mientras están pendientes: *No documentado* en esa página.
- Las demás áreas no aplican. Sirve para cuando llegue la pasarela (fuera del MVP 1).

### Envoy Visitors
Registro de visitantes con kiosko en iPad.

4. **Portería**
   - Si la visita coincide con la lista de bloqueo, contactos designados revisan y aprueban o niegan la entrada ([fuente](https://envoy.com/blog/smart-workplace-safety-features)).
   - Si se niega, no se imprime el gafete ni se avisa al anfitrión ([fuente](https://envoy.com/visitor-management/updates-invite-visitors-from-your-calendar-and-more)).
   - Desde marzo de 2026 se aprueba o se niega desde Slack o Teams ([fuente](https://envoy.com/workplace-management/whats-new-at-envoy-march-2026-product-releases)).
   - Un documento sospechoso genera alerta a administradores, que deciden ([fuente](https://envoy.com/features/security)).
5. **Sin conexión:** si el iPad pierde la red, los visitantes se siguen registrando; los datos se guardan en el equipo y se sincronizan solos al volver ([fuente](https://envoy.com/features/saas)). Duración máxima y conflictos: *No documentado*.

### Kisi
Control de acceso en la nube con lectores y app ([fuente](https://docs.kisi.io/concepts/offline_support/)).

4. **Resultado:** verde = acceso concedido; rojo intermitente = negado (sin permiso, o sin conexión y fuera de la caché); rojo fijo = lector sin conexión. Una señal distinta para "sin conexión".
5. **Sin conexión**
   - Caché siempre activa que cubre caídas de hasta 36 horas.
   - Credenciales nuevas entran a la caché una vez al día; los cambios a las existentes, en minutos. Solo guarda las de uso frecuente.
   - Pasa a modo sin conexión tras 5 minutos sin red.
   - Sincronización de eventos al volver: *No documentado*.

### Verkada (Guest y Access)
Seguridad física: registro de visitantes (Guest) y control de acceso (Access).

4. **Portería (Guest)**
   - Si la revisión marca a alguien, el personal compara el documento y confirma o descarta ([fuente](https://help.verkada.com/en/articles/10145458-review-security-screening-results)).
   - Confirmado, la visita queda negada y se avisa a los contactos; un usuario autorizado puede dejarla entrar y la bitácora registra quién ([fuente](https://help.verkada.com/en/articles/10145458-review-security-screening-results)).
   - La lista de denegados admite una nota opcional que se muestra al recepcionista ([fuente](https://help.verkada.com/en/articles/6654517-customize-guest-deny-lists)).
5. **Sin conexión (Access)** ([fuente](https://help.verkada.com/en/articles/4428852-verkada-access-offline-operation))
   - El controlador sigue con la última configuración, aun si se reinicia.
   - Guarda los eventos en el equipo (1 a 3 meses); al reconectar, primero baja la configuración y luego sube los eventos.
   - Los cambios hechos durante la caída no llegan hasta que vuelve la red; si se llena el almacenamiento, se pierden los eventos más viejos.

---

## Patrones que tomamos para Rexi

### 1 · Tabla de cartera
- **Una sola definición de mora** (Vivook): el umbral de A8 ("N cuotas vencidas", 2 por defecto) alimenta la cartera, los bloqueos y la nota de portería, para que nunca se contradigan.
- **Antigüedad de la deuda en tramos** (Buildium). Los tramos 0–30, 31–60, 61–90 y más de 90 días son **Supuesto**: Buildium no los publica.
- **Estado principal más señal secundaria** (Stripe): "En mora" con la señal "Pago en validación" cuando hay un comprobante en espera, como ícono con tooltip.
- **Vista agrupada y desglosada** (Vivook): saldo por unidad o cada cuota vencida.

### 2 · Estado de cuenta
- **Libro corrido por unidad** (Buildium): fecha, concepto, cargo, abono, referencia y saldo tras cada movimiento, con recibo descargable.
- **Registrar el pago desde el estado de cuenta** (Vivook), ligado a las cuotas que cubre (F2: de la más antigua a la más reciente).
- **Corregir con rastro** (Stripe): anular conserva el registro, con motivo; nunca se borra (F2).

### 3 · Registro de pago
- **El comprobante es evidencia, no ingreso** (Vivook): coincide con F2. Estados: Pago en validación, Aplicado, Rechazado y Anulado; "Duplicado" de Vivook entra como motivo de rechazo. El residente ve el estado y recibe aviso.
- **Rechazo siempre con motivo** (Mercado Pago): monto no coincide, comprobante ilegible o referencia duplicada.
- **Estado de revisión propio** (Mercado Pago y Stripe) respalda que "Pago en validación" sea un estado aparte. Que suspenda los bloqueos es una regla de Rexi (F2, H04): ningún referente lo documenta.
- **Pago hecho por fuera** (Stripe): la administradora lo registra con monto, fecha, medio y referencia. Con pasarela, la confirmación vendrá del servidor (Wompi).

### 4 · Resultado de portería
- **Resultado binario y señal propia para "sin conexión"** (Kisi): franja grande Autorizado / No autorizado, motivo corto y un solo botón principal (F5).
- **Ante una alerta, decide una persona y queda en la bitácora** (Envoy, Verkada): aplica a visitantes. **Al residente nunca se le niega la entrada** (F5); Vivook también limita la mora a generar pases.
- **Nota corta sin datos sensibles** (nota de Verkada): la mora sale solo como "Comunicarse con la administración", sin montos. El texto exacto es regla de Rexi.
- **Bitácora con entrada, salida y estado del pase** (Vivook), más el registro rápido cuando no hay QR (F5).

### 5 · Modo sin conexión
- **Lista descargada y siempre lista** (Kisi, Verkada): la caseta valida contra la última lista de residentes, vehículos y QR vigentes, con un indicador visible de "sin conexión" (F9).
- **Guardar en el equipo y sincronizar solo** (Envoy); al reconectar, primero bajar la lista y luego subir los registros (Verkada).
- **Transparencia sobre los límites** (Kisi, Verkada): mostrar la hora de la última actualización y avisar que los cambios hechos durante la caída no se ven. Mostrar esa hora en la UI es **Supuesto** de diseño; lo confirma ingeniería.

## Sin verificar
- **ComunidadFeliz, Neivor y Propiedata:** sin documentación pública de cartera, comprobantes o portería.
- **AppFolio:** no se investigó.
- **Vivook:** pantalla de resultado del QR y modo sin conexión.
- **Buildium:** tramos y columnas de los reportes de morosos; registro manual paso a paso.
- **Envoy:** qué ve el visitante mientras espera la aprobación; la [ayuda de modo sin conexión](https://help.envoy.com/my-ipad-wi-fi-network-is-disconnected/) redirige y quedó incompleta.
- **Kisi:** sincronización de eventos al reconectar. **Verkada Guest:** qué muestra el kiosko al visitante marcado.
- **Wompi:** comportamiento de PSE y Nequi mientras están pendientes.
- **ButterflyMX y Brivo:** no se abrieron sus páginas; no se incluyen.
