# Design

## Context

No existe módulo de IA. `agent.md` propone Azure OpenAI para la formulación de reportes. Portería ya registra urgencias con motivo (`POST api/v1/gate/emergencies`, E09), que sirven como referencia de tipos (Salud, Policía, Bomberos, Otra urgencia). La administración recibe avisos solo por log.

## Goals / Non-Goals

**Goals**
- Convertir un relato en un reporte claro para la entidad correcta, revisado por el residente.

**Non-Goals**
- Llamar o enviar datos automáticamente a las entidades.
- Diagnóstico médico o instrucciones de primeros auxilios por IA.
- Reemplazar el 123.

## Decisions

1. **Módulo `Emergencies`**, esquema `emergencies`: `emergency_reports` (entidad, borrador, texto final, confirmado, quién y cuándo) y `emergency_report_messages` (mensajes del chat con retención corta).
2. **`IReportDraftingService`** con IA (Azure OpenAI, salida JSON validada) y plantilla sin IA; la IA solo redacta y sugiere entidad, no da consejos médicos ni legales.
3. **Directorio de entidades y teléfonos** como dato configurable del sistema (123, 112, líneas de energía, agua y gas por ciudad); *Dato pendiente:* lista oficial por ciudad.
4. **Confirmación obligatoria:** el reporte solo se registra al confirmar; el borrador sin confirmar se borra.
5. **Minimización y retención:** los mensajes del chat se borran a los 30 días (*Supuesto*); el reporte final guarda lo necesario. Datos de salud son sensibles (Ley 1581).
6. **Aviso a la administración y portería** al confirmar, vía `centro-notificaciones`.
7. **API:** `api/v1/me/emergency-chat` (mensajes y borrador) y `api/v1/me/emergency-reports` (confirmar, listar); límite de tasa por usuario; DTOs `sealed record`; CQRS con MediatR 12.

## Risks / Trade-offs

- [El residente espera que el sistema llame a la entidad] → el aviso del 123 siempre visible y lenguaje claro de que el reporte es un apoyo.
- [Datos sensibles al proveedor de IA] → minimización, contrato y retención corta.
- [Respuesta lenta en una emergencia] → plantilla sin IA siempre disponible y tiempo límite corto.
- [La IA inventa datos] → solo usa lo que dijo el residente y marca lo que falta.

## Migration Plan

Migración aditiva con esquema nuevo. Se despliega con la IA apagada (solo plantilla) hasta aprobar el proveedor.

## Open Questions

- ¿Hay un canal oficial para enviar reportes a las entidades?
- ¿Qué retención y qué base legal para datos de salud y ubicación?
- ¿Teléfonos de energía, agua y gas por ciudad?
- ¿El reporte se comparte también con portería?
