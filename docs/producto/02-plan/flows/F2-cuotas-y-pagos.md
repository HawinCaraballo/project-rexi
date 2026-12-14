# F2 · Generar las cuotas del mes y registrar un pago

> **Aprobado 2026-12-11.** Superficies A (A5) y C (C2). Prueba **S9** (cuotas que cuadran con la contabilidad) y **S10** (el residente consulta y reporta su pago). Resuelve **P1**.
> Base: WF-ADMIN-05/06 y WF-OWNER-02 de Rexi, fórmula del PRD §4.3–4.4 y pantallas S15, S17, S19 y S20 de Stitch. Ajustes por las reglas de negocio: el pago es **por fuera**, la administradora lo **registra**, el residente puede **subir el comprobante**, y la pasarela queda para después.

## F2a · Generar las cuotas del mes (administradora)
```mermaid
flowchart TD
  A[A5 · Generar cuotas] --> B{¿Estructura lista?<br/>coeficientes = 100 % o cuota fija}
  B -- No --> B1[Bloqueado: qué falta + ir a A2] --> Z1((Fin))
  B -- Sí --> C[Elegir periodo · mes y fecha límite]
  C --> D{¿Ya hay cuotas de ese mes?}
  D -- Sí --> D1[Aviso: solo se generan las unidades que faltan; no se duplica]
  D1 --> E
  D -- No --> E[Vista previa por unidad<br/>base + parqueadero + depósito + extraordinarias + interés de mora − saldo a favor<br/>total del conjunto]
  E --> F{¿Ajustar alguna unidad?}
  F -- Sí --> F1[Ajuste manual con motivo · queda en el historial] --> E
  F -- No --> G[Confirmar]
  G --> H[Cuotas creadas → recibo PDF por unidad → aviso a residentes]
  H --> I[Recordatorios según configuración: antes del vencimiento y el día límite]
  I --> J{¿Pagó antes de la fecha límite?}
  J -- No --> K[Mora: interés según la regla del conjunto · bloqueos que el conjunto activó · aviso al residente]
  J -- Sí --> Z2((Al día))
```

## F2b · Registrar un pago (dos entradas)
```mermaid
flowchart TD
  R1[Residente · C2 Mi cuenta] --> R2[Subir comprobante<br/>foto o PDF · monto · fecha · cuota que paga]
  R2 --> R3[Estado: por validar → aparece en pendientes de A1]
  R3 --> V[A5 · Comprobantes por validar]
  V --> V1{¿Coincide con lo recibido en la cuenta?}
  V1 -- No --> V2[Rechazar con motivo → aviso al residente] --> R2
  V1 -- Sí --> P
  A1[Administradora recibe pago directo<br/>consignación, transferencia o efectivo] --> P[Registrar pago<br/>monto · fecha · medio · referencia]
  P --> Q{¿Cubre lo que debe?}
  Q -- Exacto --> S
  Q -- Parcial --> Q1[Abono: queda saldo pendiente<br/>se aplica primero a intereses y luego a la deuda más antigua] --> S
  Q -- De más --> Q2[Saldo a favor para la próxima cuota] --> S
  S[Recibo + aviso al residente] --> T{¿Quedó al día?}
  T -- Sí --> T1[Se quitan los bloqueos por mora · paz y salvo disponible]
  T -- No --> T2[Sigue en mora, con el nuevo saldo]
```

## Reglas del cálculo
- **Cuota por coeficiente:** (coeficiente de la unidad + del parqueadero + del depósito) × presupuesto anual ÷ 12 *(Rexi PRD §4.3)*.
- **Cuota fija:** el mismo valor para todas las unidades. Se configura en el conjunto.
- **Extraordinarias:** la administradora las crea para un periodo y se suman a la cuota de ese mes.
- **Interés de mora:** lo define el conjunto en el panel de reglas.
  - **[Supuesto a verificar con abogado]**: la Ley 675 (art. 30) fija un tope de **1,5 veces el interés bancario corriente** y la asamblea puede fijar uno menor.
  - Por eso el sistema no deja guardar una tasa por encima del tope y solo ofrece **interés simple**. La opción de "interés compuesto" que aparece en Stitch (S20) se descarta, porque el cobro de intereses sobre intereses no estaría permitido.
- **Orden de aplicación de un abono:** primero intereses, luego la cuota más antigua. **[Supuesto: confirmar con el contador o el abogado]**.

## Casos borde
| Caso | Qué pasa |
|---|---|
| Generar dos veces el mismo mes | No se duplica; solo se crean las cuotas de las unidades que faltan |
| Cambia el presupuesto a mitad de año | Las cuotas ya generadas no cambian; se aplica desde el siguiente mes generado (con aviso) |
| Unidad nueva a mitad de mes | Entra en la próxima generación; se puede crear su cuota del mes desde la vista previa |
| Comprobante ilegible o de otro monto | La administradora lo rechaza con motivo; el residente lo vuelve a subir |
| Comprobante duplicado (misma referencia) | Aviso: "Ya hay un pago con esta referencia" antes de aprobar |
| Pago registrado por error | Se **anula** con motivo (no se borra) y se recalcula el saldo; queda en el historial |
| El arrendatario sube el comprobante | Se permite; la cuota es de la unidad y el pago queda a nombre de quien lo reportó |
| Pago de varias cuotas a la vez | El monto se reparte de la deuda más antigua a la más reciente |
| Residente sin acceso a la app | La administradora registra el pago directo; el flujo no depende del residente |
| Saldo a favor y nueva cuota | La vista previa del mes ya lo descuenta |

## Pantallas y estados que salen de F2
- **A5 · Generar cuotas:** estructura incompleta, periodo, vista previa con ajustes y confirmación.
- **A5 · Estado de cuenta por unidad:** registrar pago, anular, recibo y paz y salvo. Base: S17.
- **A5 · Comprobantes por validar:** lista vacía y con pendientes, detalle con la imagen, aprobar y rechazar.
- **A5 · Mora y recordatorios:** tasa con tope, simulación y recordatorios. Base: S19 y S20, sin interés compuesto ni multas.
- **A1 · Inicio:** comprobantes en la bandeja de pendientes.
- **C2 · Mi cuenta:** al día, con saldo pendiente, en mora (qué tiene bloqueado y cómo ponerse al día), comprobante por validar o rechazado, y saldo a favor.

## 🔄 Correcciones 2026-12-11 (simulación y revisión UX)
- **Generar y enviar son dos pasos:** primero se generan las cuotas (borrador que se puede anular o regenerar completo); los recibos se envían en un segundo paso, con confirmación que nombra el conjunto y el número de unidades (hallazgo 7 de `ux-review.md`).
- **Estado "Pago en validación":** al subir el comprobante, los bloqueos por mora de esa unidad se suspenden mientras la administradora valida. Si se rechaza, vuelven con aviso (H04).
- **Bloqueos por mora con debido proceso:** ver decisión 1 en `correcciones-plan.md` (pendiente del CEO).

## Decisiones para validar
1. **El pago se registra y no se cobra.** En el MVP 1 la plataforma no mueve dinero; la pasarela llega después.
2. **El comprobante del residente siempre pasa por la validación** de la administradora antes de afectar el saldo.
3. **Un pago no se borra; se anula con motivo.** Así queda la trazabilidad para la asamblea y la auditoría.
4. **Interés simple con tope legal**, configurable por conjunto. Se descarta el interés compuesto.
5. **Abonos y saldo a favor permitidos**, aplicados primero a los intereses y luego a la deuda más antigua.
