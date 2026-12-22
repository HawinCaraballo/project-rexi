# Proposal

## Why

`agent.md` pide una opción para **reportar novedades en el conjunto** (daños, ruidos, fugas, seguridad) en la que la IA **categorice la prioridad** para informar a la administración, y también reportes manuales. Hoy no existe nada parecido: PQRS (#41) es para peticiones formales con plazo legal, no para novedades.

> **Proveedor decidido, activación pendiente:** el triage usa Gemini (decisión de ingeniería, 2026-12-22; `agent.md` proponía Azure OpenAI). El contrato, la región y el tratamiento de datos personales no están decididos, así que la IA queda apagada por configuración. El **reporte manual con prioridad elegida por una persona** no depende de IA y puede ir primero. No se implementa hasta que se apruebe el alcance.

## What Changes

- Residentes y portería **reportan una novedad** con texto libre, ubicación y foto opcional.
- La **IA propone categoría y prioridad** (baja, media, alta, urgente) con una explicación corta; la **persona puede cambiarla**.
- Las novedades **urgentes avisan de inmediato** a la administración.
- La administración ve una **bandeja ordenada por prioridad**, cambia el estado y responde.
- Sin IA disponible, el reporte se crea con prioridad «Sin clasificar» y la administración la asigna.
- **No es breaking.**

## Capabilities

### New Capabilities
- `incident-reports`: reporte manual de novedades, bandeja, estados y respuesta.
- `ai-triage`: clasificación asistida por IA de categoría y prioridad, con revisión humana y respaldo sin IA.

### Modified Capabilities
<!-- No hay specs previos en openspec/specs/. -->

## Impact

- **Backend:** módulo nuevo `Incidents` con esquema `incidents` (migración); interfaz `ITriageService` con una implementación de IA y una de reglas por palabras clave; fotos por `IStorageService`.
- **Privacidad:** el texto de los residentes sale a un proveedor de IA; hace falta aviso, minimización de datos y contrato (*Dato pendiente*). No enviar nombres ni documentos al modelo.
- **Avisos:** urgentes por `centro-notificaciones`.
- **Frontend:** `modules/incidents` y bandeja de la administradora; textos en `es.json` y `en.json`.
