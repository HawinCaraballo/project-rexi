# Proposal

## Why

`agent.md` pide un interés de mora parametrizable para la cuota (porcentaje o valor fijo por día de mora), calculado con la fecha de vencimiento y la fecha actual, y avisos antes del vencimiento. Hoy `Fee.LateInterest` existe pero `FeeCalculator` lo deja en 0, y los recordatorios (CU-1.02.12) no existen. `CLAUDE.md` fija la regla: **interés de mora simple mensual**.

> **Bloqueado por una decisión externa:** `docs/TRASPASO.md` dice que el interés de mora y los recordatorios (CU-1.02.12) esperan al abogado o contador. Este cambio deja la especificación lista; **no se implementa hasta que lleguen esas respuestas** (tasa máxima legal, base de cálculo).

## What Changes

- La administración **configura el interés** del conjunto: porcentaje mensual simple o valor fijo por día de mora, con la tasa máxima que permita la ley.
- El sistema **calcula el interés** de cada cuota vencida con la fecha de vencimiento y la fecha actual, y lo suma al total al generar la cuota siguiente (columna `LateInterest`).
- **Recordatorios** antes del vencimiento y cuando la cuota vence (avisos en la app; la entrega por correo es *Dato pendiente*).
- Mi cuenta y Estado de cuenta explican cómo se calculó el interés.
- **No es breaking:** sin configuración el interés es 0, como hoy.

## Capabilities

### New Capabilities
- `late-interest`: configuración y cálculo del interés de mora de las cuotas vencidas.
- `payment-reminders`: avisos antes del vencimiento y al vencer una cuota.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** `Finance`: configuración por conjunto (esquema `finance`, migración), `FeeCalculator` y `AccountBuilder` calculan el interés; tarea programada de recordatorios (patrón de `ArrearsNoticesWorker`).
- **Reglas (E09):** el umbral de mora ya existe en `rules`; el interés se configura aparte.
- **Frontend:** pantalla de configuración en la administradora y explicación en Mi cuenta.
- **Dependencias:** respuesta del abogado o contador; entrega por correo/app depende de `centro-notificaciones`.
