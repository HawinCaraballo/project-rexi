# F4 · Visitante con QR

> **Aprobado 2026-12-11.** Superficies C (C4) y B (B1, B2). Prueba **S1** (el residente registra solo) y resuelve **P4** (parqueaderos de visitantes acaparados).
> Base: WF-OWNER-04 y WF-GUARD-03 de Rexi, mockups `ux/visitor-form.html`, `ux/visitor-qr.html` y `ux/visitors-list.html`, y la pantalla S04 de Stitch.
> Reglas de negocio:
> - Cada visita dura **máximo 24 horas** (por defecto; el conjunto lo configura en A8).
> - Se permiten visitantes **frecuentes**.
> - El cupo de parqueaderos de visitantes es limitado y **sin cobro**.
> - Bloquear visitantes por mora es una regla **apagada por defecto**.

## Tipos de visitante
| Tipo | Para qué | Vigencia del QR |
|---|---|---|
| **Puntual** | Una visita: familiar, amigo, técnico | Fecha y hora de llegada + duración, máximo 24 h |
| **Frecuente** | Quien viene seguido: personal de servicio, niñera, familiar | **Días de la semana + franja horaria** (p. ej. lunes a viernes, 7:00–17:00). Cada día es una visita de máximo 24 h. Tiene fecha de fin opcional |

Con el **frecuente** no hay que registrar a la misma persona todos los días, y aun así nadie se queda más de 24 h seguidas. Así se cumple la regla del CEO.

## Flujo
```mermaid
flowchart TD
  R1[C4 · Visitantes → Registrar] --> R0{¿Regla activa: bloquear visitantes por mora<br/>y el residente está en mora?}
  R0 -- Sí --> R0x[Bloqueado: explica el motivo y cómo ponerse al día · enlace a C2]
  R0 -- No --> R2[Nombre · documento si el conjunto lo pide<br/>tipo: puntual o frecuente<br/>fecha y hora o días y franja · duración ≤ 24 h]
  R2 --> R3{¿Viene en vehículo?}
  R3 -- Sí --> R3a[Placa · se muestran los cupos de visitantes libres ahora]
  R3 -- No --> R4
  R3a --> R4[Confirmar → QR + enlace]
  R4 --> R5[Compartir por WhatsApp o copiar enlace]
  R5 --> P1[Llega el visitante · B1 Portería escanea el QR o busca la placa o el documento]
  P1 --> P2{¿QR vigente para esta hora?}
  P2 -- No --> P2x[No autorizado con el motivo: vencido · fuera del horario · cancelado<br/>opción: llamar al residente]
  P2 -- Sí --> P3{¿Viene en vehículo?}
  P3 -- Sí --> P4{¿Hay cupo de visitantes libre?}
  P4 -- No --> P4x[Sin cupo: puede entrar a pie o esperar · aviso al residente]
  P4 -- Sí --> P5
  P3 -- No --> P5[Registrar entrada → aviso al residente: llegó tu visita]
  P5 --> P6[B2 · En el conjunto ahora: tiempo restante]
  P6 --> P7{¿Sale antes de vencer?}
  P7 -- Sí --> P8[Registrar salida → libera el cupo]
  P7 -- No --> P9[Visita vencida: alerta en B2 + aviso al residente<br/>el residente puede extender, siempre ≤ 24 h desde la entrada]
  P9 --> P8
```

## Reglas del cupo
- **El cupo se ocupa al entrar y se libera al salir.** Al registrar, el residente ve cuántos cupos hay libres en ese momento, pero eso no reserva. **[Propuesta: más simple para el MVP. La alternativa es reservar el cupo por franja, que garantiza el espacio pero obliga a liberar a quien no llegue]**
- El cupo total lo define el conjunto en A8.
- Un residente **no puede usar un cupo de visitante para su propio vehículo**: si la placa es de un vehículo aprobado de la misma unidad, portería ve "es vehículo residente" (T2, Ley 675).

## Casos borde
| Caso | Qué pasa |
|---|---|
| Llega antes de la hora | Portería ve "Aún no vigente: empieza a las HH:MM" y puede llamar al residente |
| Llega sin QR | Portería busca por documento o placa; si no aparece, llama al residente (el flujo de hoy, pero queda en la bitácora) |
| El residente cancela la visita | El QR deja de servir al instante |
| Varias visitas con el mismo QR compartido | El QR es por visitante: si ya está adentro, portería ve "ya registró entrada a las HH:MM" |
| Visita vencida con el carro adentro | Alerta en B2 y aviso al residente; no hay sanción automática en el MVP 1 |
| Extender la visita | El residente puede, pero nunca más allá de 24 h desde la entrada |
| Visitante frecuente con fecha de fin | Pasada esa fecha, el QR deja de servir y sale en "Mis visitantes" como vencido |
| El residente se muda o el arrendatario se retira | Sus visitantes frecuentes se cancelan |
| Sin internet en la caseta | **[Supuesto: confirmar con ingeniería]** La búsqueda necesita conexión; se define un plan de respaldo en 3b |

## Datos personales
- El nombre del visitante es obligatorio. El documento solo se pide si el conjunto lo exige (A8).
- La foto **no** se pide (T1: la foto del visitante es opcional).
- Los datos se guardan para la bitácora durante el tiempo que defina el conjunto. **[Supuesto: definir con el abogado]**

## Pantallas y estados que salen de F4
- **C4 · Registrar visitante:** puntual o frecuente, con vehículo o sin vehículo, cupos libres y bloqueo por mora (si la regla está activa).
- **C4 · QR del visitante:** compartir, copiar y cancelar.
- **C4 · Mis visitantes:** próximos, adentro ahora, frecuentes y vencidos.
- **B1 · Resultado:** vigente, no vigente todavía, vencido, cancelado, ya adentro, sin cupo y "es vehículo residente".
- **B2 · En el conjunto ahora:** tiempo restante y visitas vencidas.

## Decisiones para validar
1. **Dos tipos de visitante.** El frecuente se define con días de la semana y franja horaria, y cada día dura máximo 24 h.
2. **El cupo se ocupa al entrar, no al registrar** (propuesta).
3. **La visita vencida alerta y no sanciona.** El residente puede extenderla dentro de las 24 h.
4. **Un QR por visitante**, que se puede cancelar en cualquier momento.
5. **Sin foto del visitante; el documento es opcional** según el conjunto.
