# Journey — Conjunto360 · MVP 1

> **Aprobado 2026-12-11.** Cuenta cómo un conjunto pasa de firmar a operar en el día a día. Se apoya en el mapa del sitio aprobado (A, B, C), en `problems.md` y en las reglas de negocio del brief.
> Las emociones y los dolores son **[Supuesto]**: no hay entrevistas. Los momentos críticos (⚠️) son donde el producto se gana o se pierde, y son los primeros flujos que se diseñan.

## Fases
| | 1 · Puesta en marcha | 2 · Activar residentes | 3 · Primer cobro | 4 · Día a día en portería | 5 · Comunidad | 6 · Cierre de mes y mora | 7 · Asamblea |
|---|---|---|---|---|---|---|---|
| **Administradora** | Configura el conjunto, carga torres y unidades por Excel, define las reglas en el panel (A0, A2, A8) | Invita a propietarios; aprueba vehículos en lote (A3, A4) | Genera las cuotas del mes, revisa la vista previa y envía recibos (A5) | Consulta la bitácora y la actividad (A1, A7) | Publica comunicados, responde PQRS, aprueba reservas (A6) | Valida comprobantes, registra pagos, aplica la mora y envía recordatorios (A5) | Saca el informe de ingresos y morosidad (A7) |
| **Residente** | — | Recibe la invitación, crea su contraseña, registra vehículos e invita a su arrendatario (C0, C3, C6) | Ve su cuota y su recibo (C1, C2) | Registra visitantes y comparte el QR (C4) | Lee comunicados, reserva, crea una PQRS (C5) | Paga por fuera y sube el comprobante (C2) | — |
| **Portería** | Recibe su usuario | — | — | Busca placa, QR o documento → autoriza o niega → entrada y salida; registra encomiendas (B1–B3) | Entrega encomiendas (B3) | — | — |
| **Sistema** | Valida la importación y muestra los errores por fila | Avisa a la administradora de los pendientes | Calcula por coeficiente o cuota fija | Controla el cupo y la duración ≤ 24 h; marca las visitas vencidas | Aplica las reglas de reserva | Calcula el interés y aplica los bloqueos que el conjunto activó | Arma los totales del periodo |
| **Emoción [Supuesto]** | 😟 "¿Me va a tocar volver a digitar todo?" | 😐 Cientos de aprobaciones de golpe | 😟 "¿Me cuadra con la contabilidad?" | 😤 Fila de carros, presión | 🙂 Menos WhatsApp | 😟 Comprobantes sueltos, cobro incómodo | 🙂 Informe sin armar a mano |
| **Momento crítico** | ⚠️ **Importación** (S9) | ⚠️ **Aprobación en lote** (S2) · **Primer registro del residente** (S1) | ⚠️ **Primer mes que cuadra** (S9) | ⚠️ **Búsqueda en segundos** (S3) | | ⚠️ **Mora sin conflicto legal** (panel de reglas) | |
| **Oportunidad** | Plantilla + errores por fila + guardar a medias | Bandeja de pendientes con filtros y acción en lote | Vista previa antes de confirmar; ajuste por unidad | Resultado grande y claro, con el motivo | Un solo canal oficial | Comprobante con foto → validar en un toque | Exportar PDF y Excel |

## Flujos prioritarios que salen del journey
Ordenados por riesgo; se diseñan en este orden.
1. **F1 · Importar la estructura del conjunto** (A2): plantilla → carga → errores por fila → confirmar. *S9*
2. **F2 · Generar las cuotas del mes y registrar un pago** (A5, C2): incluye el comprobante del residente y su validación. *S9, P1*
3. **F3 · Vehículo: registro → aprobación** (C3 → A4), con aprobación en lote y rechazo con motivo. *S1, S2*
4. **F4 · Visitante con QR** (C4 → B1): cupo, duración ≤ 24 h, vencimiento y bloqueo por mora si está activo. *S1, P4*
5. **F5 · Búsqueda en portería** (B1, B2): placa, QR o documento → autorizado o no autorizado → entrada o salida. *S3, P3*
6. **F6 · Activar a un residente** (A3 → C0 → C6): invitación, contraseña e invitación al arrendatario. *S1*
7. **F7 · Encomienda y reserva** (B3, C5, A6). *P5*

Informe de asamblea, comunicados y PQRS van como flujos cortos después de F7.
