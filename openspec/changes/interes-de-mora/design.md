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

## Risks / Trade-offs

- [Tasa legal cambia cada mes] → guardar la tasa máxima como dato editable por Plataforma.
- [Cobrar interés mal puede ser ilegal] → no implementar hasta la respuesta del abogado.
- [El worker supone una sola instancia de la API] → mismo *Supuesto* ya documentado en `docs/TRASPASO.md`.

## Migration Plan

Migración aditiva. Sin configuración el comportamiento actual no cambia.

## Open Questions

- ¿Cuál es la base del cálculo (cuota completa o saldo) y la tasa máxima vigente?
- ¿Se cobra interés sobre el interés o sobre las multas y extraordinarias?
- ¿Con cuántos días de anticipación se avisa por defecto?
- ¿El interés se perdona al pagar el capital?
