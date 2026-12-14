# F7 · Encomienda y reserva de zona común

> **Aprobado 2026-12-11.** Superficies B (B3), C (C1, C5) y A (A6). Resuelve **P5**: lo que hoy pasa por WhatsApp queda en un solo canal y deja rastro.
> Base:
> - **Encomienda:** WF-GUARD-05 y `ux/packages.html` de Rexi.
> - **Reserva:** WF-OWNER-05/06, PRD §4.7, `ux/common-areas.html` y `ux/common-area-booking.html` de Rexi; pantallas S24, S25 y S26 de Stitch.
>
> Reglas: "bloquear reservas por mora" lo activa el conjunto (zonas comunes no esenciales, C-328/2019). La mora **no** afecta las encomiendas.

## F7a · Encomienda
```mermaid
flowchart TD
  P1[B3 · Encomiendas → Registrar llegada] --> P2[Unidad (autocompletar) · tipo: paquete, sobre o documento<br/>empresa o remitente opcional · foto opcional]
  P2 --> P3[Guardar → aviso al residente · aparece en C1 por recoger<br/>con código de retiro de 4 dígitos]
  P3 --> R1{¿El residente la recoge?}
  R1 -- Sí, en persona o un tercero con el código --> P4[B3 · Entregar: busca por unidad · pide el código]
  P4 --> P5{¿Código correcto?}
  P5 -- Sí --> P6[Entregada · quién la recibió y a qué hora · aviso al residente]
  P5 -- No o sin app --> P5x[Entregar con nombre y documento de un residente de la unidad · queda en la bitácora] --> P6
  R1 -- No en 3 días --> P7[Recordatorio al residente · sigue en por recoger]
```

## F7b · Reserva de zona común
```mermaid
flowchart TD
  R1[C5 · Reservar → elegir zona] --> R0{¿Regla de bloqueo de reservas por mora activa<br/>y el residente está en mora?}
  R0 -- Sí --> R0x[Bloqueado: motivo y cómo ponerse al día · enlace a C2]
  R0 -- No --> R2[Calendario: bloques disponibles según los horarios de A6]
  R2 --> R3[Elegir bloque · número de personas · nota]
  R3 --> R4{¿Cumple las reglas?<br/>antelación mínima · máximo por mes · capacidad}
  R4 -- No --> R4x[Explica qué regla no cumple y sugiere otro bloque] --> R2
  R4 -- Sí --> R5{¿La zona requiere aprobación?}
  R5 -- No --> R6[Confirmada → aviso al residente]
  R5 -- Sí --> R7[Pendiente · el bloque queda apartado → aviso a la administradora]
  R7 --> A1{A6 · ¿Aprueba?}
  A1 -- Sí --> R6
  A1 -- No --> A1x[Rechazada con motivo → el bloque se libera → aviso al residente]
  R6 --> R8{¿Cancela alguien?}
  R8 -- El residente, antes del plazo --> R9[Cancelada → el bloque se libera]
  R8 -- La administradora, por mantenimiento --> R10[Cancelada con motivo → aviso al residente]
```

## Reglas por zona (A6, base S26)
Horarios por día de la semana, duración del bloque, capacidad, antelación mínima, plazo para cancelar, máximo de reservas por unidad al mes y si requiere aprobación.

**Sin cobro en el MVP 1.** Si una zona tiene costo, se suma a la cuota del mes como cargo extra en F2. **[Propuesta, por validar]**

## Casos borde
| Caso | Qué pasa |
|---|---|
| **Encomienda** · no se sabe la unidad | Se registra "sin unidad" y queda en una bandeja de B3 para resolver |
| **Encomienda** · varias para la misma unidad | Se agrupan; el código sirve para todas las pendientes |
| **Encomienda** · el residente manda a un tercero | Comparte el código de retiro |
| **Encomienda** · cambio de turno | B3 muestra las pendientes de todos los turnos |
| **Reserva** · dos residentes piden el mismo bloque a la vez | Gana el que confirma primero; al otro se le avisa y se le sugiere otro bloque |
| **Reserva** · el residente entra en mora con una reserva ya confirmada | **[Propuesta]** Se mantiene; el bloqueo aplica solo a reservas nuevas |
| **Reserva** · nadie aprueba una pendiente | Recordatorio a la administradora 24 h antes; si no responde, se cancela sola y se avisa |
| **Reserva** · zona en mantenimiento | La administradora bloquea fechas; las reservas afectadas se cancelan con aviso |
| **Reserva** · el arrendatario reserva | Se permite (F6); queda a nombre de la unidad |

## Pantallas y estados que salen de F7
- **B3 · Encomiendas:** registrar, por entregar (todas las del turno y anteriores), sin unidad y entregar con código o con documento.
- **C1 · Inicio:** encomiendas por recoger con el código de retiro.
- **C5 · Reservar:** zonas, calendario, bloque no disponible, regla no cumplida, bloqueo por mora, pendiente, confirmada y cancelada.
- **C5 · Mis reservas:** próximas y pasadas; cancelar.
- **A6 · Zonas comunes:** reglas y horarios por zona y bloqueo de fechas.
- **A6 · Reservas:** calendario y pendientes por aprobar (también en la bandeja de A1).

## Decisiones para validar
1. **Código de retiro de 4 dígitos** para entregar la encomienda a la persona correcta. Si alguien no tiene la app, se entrega con nombre y documento.
2. **La mora no afecta las encomiendas.**
3. **Las reservas pendientes apartan el bloque** y se cancelan solas si nadie las aprueba a tiempo.
4. **El bloqueo por mora aplica solo a reservas nuevas** (propuesta).
5. **Sin cobro de zonas en el MVP 1.** Si una zona tiene costo, se suma a la cuota (propuesta).
