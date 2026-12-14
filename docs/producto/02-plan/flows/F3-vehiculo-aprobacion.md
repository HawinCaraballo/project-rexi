# F3 · Vehículo: registro → aprobación

> **Aprobado 2026-12-11.** Superficies C (C3), A (A4, A1) y B (B1). Prueba **S1** (el residente registra solo) y **S2** (aprobar a mano es sostenible). Resuelve **P2**.
> Base: WF-GUARD-02 y PRD §4.6 de Rexi y `ux/vehicles-list.html`; en Stitch no hay pantalla de vehículos. Reglas: solo la administradora aprueba, a mano. Propietarios e inquilinos pueden registrar. Se permiten varios vehículos por residente. Los parqueaderos asignados los define el conjunto.

## Flujo
```mermaid
flowchart TD
  R1[C3 · Mis vehículos → Registrar] --> R2[Tipo: carro o moto · placa · marca · color<br/>foto de la tarjeta de propiedad]
  R2 --> R3{¿Formato de placa válido?<br/>carro ABC123 · moto ABC12D}
  R3 -- No --> R3x[Error en el campo con el formato esperado] --> R2
  R3 -- Sí --> R4[Estado: por aprobar → aviso a la administradora · pendientes en A1]
  R4 --> A1[A4 · Vehículos por aprobar<br/>filtros: torre, fecha, con alertas]
  A1 --> A2[Revisar: placa vs. tarjeta, unidad y alertas<br/>placa en otra unidad · tarjeta a otro nombre]
  A2 --> A3{¿Aprobar?}
  A3 -- Rechazar --> A3x[Rechazo con motivo → aviso al residente] --> A3y[El residente corrige y vuelve a enviar]
  A3 -- Aprobar uno o en lote --> A4[Aprobado → aviso al residente]
  A4 --> P1[B1 · Portería busca la placa → Autorizado<br/>unidad · residente · parqueadero asignado]
```

**Otros eventos:**
- Si el residente **edita la placa o cambia la tarjeta**, el vehículo vuelve a "por aprobar".
- Si el residente o la administradora lo **dan de baja**, deja de salir como autorizado en portería en ese momento.

## Aprobación en lote (S2)
- La lista se puede filtrar por torre y por fecha, y tiene una pestaña **"Con alertas"**.
- Se seleccionan varios vehículos y se aprueban de una vez. Los que tienen alertas **no** se pueden aprobar en lote: hay que abrirlos uno por uno.
- Al arrancar el conjunto, la administradora también puede **cargar los vehículos en la importación (F1)** como "aprobados por la administración", para no aprobar cientos a mano. **[Propuesta, por validar]**

## Alertas que ve la administradora
| Alerta | Qué significa |
|---|---|
| Placa ya registrada en otra unidad | Posible vehículo compartido, vendido o error de digitación |
| La tarjeta está a nombre de otra persona | Carro de la empresa, de un familiar o en *leasing*: decide ella |
| La unidad no tiene parqueadero asignado | Puede registrarlo igual; en portería sale "sin parqueadero asignado" |
| La unidad ya tiene más vehículos que parqueaderos | Solo informativo; no bloquea (decisión del CEO, 2026-12-10) |

## Casos borde
| Caso | Qué pasa |
|---|---|
| Foto de la tarjeta ilegible | Se rechaza con el motivo "foto ilegible" |
| El arrendatario registra su carro | Se permite; queda ligado a la unidad y a su usuario |
| El arrendatario se va (el propietario lo retira en F6) | Sus vehículos se dan de baja automáticamente |
| Residente en mora | **No afecta** los vehículos: el acceso a la vivienda no se restringe (riesgo legal) |
| Portería busca una placa "por aprobar" | Ve **"No autorizado: pendiente de aprobación"** y la unidad; puede llamar al residente |
| Placa de un vehículo dado de baja | En portería sale "No autorizado: dado de baja" |
| Se pierde la conexión al subir la foto | Se conserva lo escrito y se reintenta la foto |

## Datos personales
La tarjeta de propiedad trae datos personales del dueño. Solo la ve la administradora: portería nunca la ve. Se guarda mientras el vehículo esté activo. **[Supuesto: definir la política de retención con el abogado]**

## Pantallas y estados que salen de F3
- **C3 · Mis vehículos:** sin vehículos, por aprobar, aprobado, rechazado (con el motivo) y dado de baja.
- **C3 · Registrar vehículo:** formulario con validación de placa y foto de la tarjeta.
- **A4 · Vehículos:** pestañas por aprobar, con alertas, aprobados y dados de baja; aprobación en lote; detalle con la foto de la tarjeta.
- **A1 · Inicio:** vehículos en la bandeja de pendientes.
- **B1 · Resultado de portería:** autorizado, pendiente de aprobación y dado de baja.

## Decisiones para validar
1. **El residente registra y la administradora aprueba**, uno a uno o en lote. Los que tienen alertas se revisan uno por uno.
2. **Las alertas informan y no bloquean**, incluida la de más vehículos que parqueaderos.
3. **Editar la placa o la tarjeta obliga a volver a aprobar.**
4. **La mora no afecta a los vehículos.**
5. **Vehículos en la importación inicial** como aprobados por la administración (propuesta, para la puesta en marcha).
