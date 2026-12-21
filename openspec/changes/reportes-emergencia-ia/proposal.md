# Proposal

## Why

`agent.md` pide crear con IA una forma de **generar reportes para policía, bomberos, ambulancia y empresas de energía, agua o gas**, con un chat en el que el residente cuente lo sucedido y la IA formule el reporte para la entidad que corresponda. Hoy no existe.

> **Bloqueado por una decisión externa y de riesgo:** requiere un modelo de lenguaje (Azure OpenAI), define cómo llega el reporte a la entidad (no hay integración conocida con las líneas de atención) y toca seguridad de las personas. El sistema **no reemplaza** la llamada a emergencias. No se implementa hasta que el CEO y Hawin aprueben el alcance.

## What Changes

- Un **chat de emergencia** guiado: el residente cuenta lo ocurrido y el sistema pregunta lo mínimo (qué, dónde, personas afectadas, riesgo).
- La IA **redacta un reporte estructurado** para la entidad sugerida (policía, bomberos, ambulancia, energía, agua, gas) con los datos del conjunto y la unidad.
- Siempre se muestra **«Si hay peligro, llama al 123»** y el teléfono de la entidad; el residente **revisa y confirma** antes de usar el reporte.
- El reporte se **entrega** como texto para copiar o compartir (primer corte) y queda registrado; copia a la administración y a portería.
- **No es breaking.**

## Capabilities

### New Capabilities
- `emergency-reports`: chat guiado, reporte estructurado por entidad, revisión del residente, registro y aviso a la administración.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo nuevo `Emergencies` con esquema `emergencies` (migración); `IReportDraftingService` con IA y una plantilla sin IA como respaldo.
- **Privacidad y seguridad:** el chat contiene datos sensibles (salud, ubicación); minimizar lo que sale al modelo, no guardar más de lo necesario y definir retención (*Dato pendiente*).
- **Entrega a entidades:** sin integración confirmada; el primer corte no envía nada por su cuenta.
- **Frontend:** pantalla de chat de emergencia accesible desde el Inicio del residente; textos en `es.json` y `en.json`.
