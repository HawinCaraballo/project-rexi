# Design

## Context

`Fee` ya tiene `LateInterest` y `FeeAmounts` lo suma al total, pero el cálculo lo deja en 0. El umbral de mora y los bloqueos viven en `rules` y `ArrearsNoticesWorker` ya crea avisos diarios sin duplicarlos. Los avisos al residente hoy solo quedan en el log.

## Goals / Non-Goals

**Goals**
- Interés simple mensual (regla de `CLAUDE.md`) o valor fijo por día, parametrizable por conjunto.
- Recordatorios antes y al vencer.

**Non-Goals**
- Interés compuesto o sobre intereses.
- Cobro de gastos de cobranza.
- Entrega por correo o push (depende de `centro-notificaciones`).

## Decisions

1. **Configuración en el esquema `finance`:** tabla `late_interest_settings` por conjunto con tipo (`monthly_percent` o `fixed_per_day`), valor, tasa máxima y fecha de inicio; cada cambio queda en el historial de reglas (E09).
2. **Interés simple sobre el saldo vencido:** `interés = saldo × tasa mensual × días/30`. La base y el redondeo son *Supuesto* hasta que responda el abogado.
3. **Cálculo al generar la cuota y al consultar la cuenta:** `AccountBuilder` calcula el interés al corte para mostrarlo; la columna `LateInterest` de la cuota siguiente guarda el valor cobrado.
4. **Recordatorios con un worker diario:** mismo patrón que `ArrearsNoticesWorker` (tabla de avisos con índice único por cuota y tipo para no repetir).
5. **API:** `GET/PUT api/v1/complexes/{id}/late-interest` con `Policies.ManageComplex`; DTOs `sealed record`; CQRS con MediatR 12; `Result` → ProblemDetails.
6. **Tasa máxima:** parámetro del sistema actualizable (la usura cambia por periodo); no se hardcodea.

7. **Cada configuración es una versión con fecha:** un cambio agrega una fila que rige desde hoy; los días anteriores conservan la suya. Encender el interés no cobra la mora de antes.
8. **Tramos cobrados (`late_interest_lines`):** cada cuota guarda qué días de qué cuota vencida cobró, con saldo y tasa. Así la cuota siguiente solo cobra los días que faltan, Mi cuenta explica el cálculo y anular un borrador libera los días.
9. **Tasa máxima en la configuración de la API** (`LateInterest__MaxMonthlyPercent`), no en una pantalla de Plataforma, que no existe. Sin ella no se puede activar (409) y ningún cobro la supera, tampoco el valor fijo por día. Si baja, rige la menor.
10. **Base (*Supuesto*):** lo pendiente de administración, parqueadero, depósito y extraordinarias. No entran el interés ya cobrado, las multas ni el canon de zonas; un abono parcial se imputa primero al capital.

## Risks / Trade-offs

- [Tasa legal cambia cada mes] → variable de la API; cada configuración guarda la vigente al guardarla.
- [Cobrar interés mal puede ser ilegal] → apagado por defecto, con aviso legal en la pantalla y sin tasa máxima no se activa.
- [El worker supone una sola instancia de la API] → mismo *Supuesto* ya documentado en `docs/TRASPASO.md`.

## Migration Plan

Migración aditiva. Sin configuración el comportamiento actual no cambia.

## Open Questions

*(Los días de aviso quedaron en 5 por defecto, de 1 a 15 por conjunto; las demás siguen para el abogado.)*

- ¿Cuál es la base del cálculo (cuota completa o saldo) y la tasa máxima vigente?
- ¿Se cobra interés sobre el interés o sobre las multas y extraordinarias?
- ¿El interés se perdona al pagar el capital?
