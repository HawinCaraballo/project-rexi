# Design

## Context

Portería ya busca por código, QR, unidad, placa y documento (E05, #25, #35) y registra entradas en `gate.events`. La ficha de residente viene de `residents`/`UnitResident`. El desk research de `docs/producto` marca la biometría como sensible (Ley 1581). `agent.md` propone Azure AI Face; no hay hardware definido.

## Goals / Non-Goals

**Goals**
- Registro opcional y revocable del rostro, y reconocimiento asistido en portería con confirmación humana.

**Non-Goals**
- Apertura automática de puertas o talanqueras.
- Reconocimiento de visitantes.
- Rostros de menores o de terceros.

## Decisions

1. **Módulo `Biometrics`**, esquema `biometrics`: `face_consents` (autorización con fecha y versión del texto) y `face_enrollments` (identificador del proveedor, estado, fecha).
2. **Solo se guarda el identificador del proveedor**, nunca la imagen ni el vector; la foto se envía al proveedor y se descarta.
3. **Interfaz `IFaceService`** (registrar, buscar en un grupo, borrar) con Azure AI Face y un doble para pruebas; **un grupo por conjunto** para aislar búsquedas.
4. **Confirmación humana:** el servicio devuelve candidatos con puntaje; sobre el umbral se muestra la ficha y el vigilante confirma; el umbral y su calibración son *Supuesto*.
5. **Borrado en cascada:** retirar la autorización, revocar acceso, cambio de propietario o fin de contrato borran el rostro en el proveedor (`TenantAccess.CloseAsync` ya centraliza el cierre).
6. **Autorización separada** de la activación de la cuenta y versionada; no es condición para usar la app.
7. **Seguridad:** llaves del proveedor en Key Vault; límites de tasa; el rol de portería solo puede buscar, no ver los enrolamientos.
8. **API:** `api/v1/me/face` (autorizar, registrar, retirar) y `POST api/v1/gate/face/search`; DTOs `sealed record`; CQRS con MediatR 12.

## Risks / Trade-offs

- [Sesgo y falsos positivos] → confirmación humana, umbral conservador y respaldo con los demás métodos.
- [Fuga de datos biométricos] → no guardar imagen ni vector propios, borrado en cascada y acceso mínimo.
- [Cumplimiento legal incompleto] → no implementar sin concepto del abogado y aviso de privacidad aprobado.
- [Hardware sin definir] → el primer corte usa la cámara del dispositivo de portería.

## Migration Plan

Migración aditiva con esquema nuevo. Se despliega apagado con un indicador de configuración por conjunto.

## Open Questions

- ¿Qué base legal, retención y registro ante la SIC aplican?
- ¿Azure AI Face en qué región? ¿Qué hardware hay en la entrada?
- ¿Qué umbral y qué hacer ante falsos positivos?
- ¿Se activa conjunto por conjunto?
