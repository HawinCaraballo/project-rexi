# F8 · Flujos cortos: comunicados, PQRS e informe de asamblea

> **Aprobado 2026-12-11.** Superficies A (A6, A7) y C (C1, C5). Resuelve **P5**: lo que pasa por WhatsApp queda en un solo canal. El informe de asamblea toca **P1** (transparencia en el recaudo).
> Base:
> - **Comunicados:** S23 y S29 de Stitch y `ux/notifications.html` de Rexi.
> - **Informe:** `ux/assembly-report.html` de Rexi.
> - **PQRS:** pantalla nueva.
>
> Versión sencilla en el MVP 1 *(A)*.

## F8a · Comunicado
```mermaid
flowchart TD
  A[A6 · Nuevo comunicado] --> B[Título · texto · adjunto opcional (PDF o imagen)]
  B --> C[Audiencia: todo el conjunto, torres o unidades<br/>propietarios, arrendatarios o ambos]
  C --> D{¿Publicar ahora o programar?}
  D -- Ahora --> E[Publicado → notificación a la audiencia · aparece en C1 y C5]
  D -- Programar --> F[Programado · se puede editar o cancelar hasta la hora] --> E
  E --> G[A6 · ver cuántos lo leyeron]
```
- **Importante** es una marca opcional: deja el comunicado fijo arriba en C1 hasta la fecha que se elija (p. ej. corte de agua).
- Si se publica con un error, se puede **editar con la marca "editado"** o retirar. Nada se borra del historial.
- **No hay comentarios ni respuestas** en el MVP 1: para eso está la PQRS. Así no se replica un grupo de WhatsApp. **[Propuesta]**

## F8b · PQRS
```mermaid
flowchart TD
  R1[C5 · Nueva PQRS] --> R2[Tipo: petición, queja, reclamo o sugerencia<br/>categoría (ruido, mantenimiento, seguridad, cobro, otro) · texto · foto opcional]
  R2 --> R3[Radicada con número · estado: recibida → aviso a la administradora]
  R3 --> A1[A6 · Bandeja PQRS: ordenada por antigüedad · alerta de plazo]
  A1 --> A2{¿Responde de una vez?}
  A2 -- Sí --> A4[Respuesta · estado: respondida → aviso al residente]
  A2 -- No --> A3[En trámite · nota opcional al residente] --> A4
  A4 --> R4{¿El residente queda conforme?}
  R4 -- Sí o no responde en 5 días --> Z[Cerrada]
  R4 -- No --> R5[Reabre con un comentario · vuelve a la bandeja] --> A1
```
- **Plazo de respuesta:** 15 días hábiles (configurable en A8). A los 10 días se avisa a la administradora y vence en rojo. **[Supuesto: el plazo legal de una PQRS ante una persona jurídica privada se confirma con el abogado]**
- **Privada:** solo la ven el residente y la administración. El consejo no la ve en el MVP 1.
- **Anónima:** no en el MVP 1. **[Propuesta]** Queda a nombre de la unidad para que se pueda responder.
- Se reabre una sola vez; después hay que crear una nueva y se enlaza a la anterior.

## F8c · Informe de asamblea (alcance mínimo)
```mermaid
flowchart TD
  I1[A7 · Informe de asamblea] --> I2[Elegir periodo: año o rango de meses]
  I2 --> I3[El sistema arma: recaudo vs. facturado · cartera y mora por antigüedad<br/>unidades al día vs. en mora en % · PQRS por categoría y tiempo de respuesta<br/>uso de zonas comunes · accesos del periodo en totales]
  I3 --> I4[Vista previa · la administradora agrega notas por sección]
  I4 --> I5[Descargar PDF para proyectar o imprimir]
```
- **Solo cifras agregadas:** el informe no muestra nombres ni montos por unidad (Ley 1581). La lista de morosos con nombre **no** sale de aquí. **[Propuesta: confirmar con el abogado si la asamblea puede ver la cartera por unidad]**
- **Fuera del MVP 1:** quórum, votaciones, poderes y acta. Es el producto de asambleas, para más adelante.
- **No sustituye** los estados financieros del contador: es un resumen de gestión.

## Casos borde
| Caso | Qué pasa |
|---|---|
| Comunicado a una audiencia vacía (torre sin residentes activos) | Aviso antes de publicar: "Nadie lo va a recibir" |
| Residente sin cuenta activa | No recibe el comunicado; A6 lo muestra en "no alcanzados" para avisarle por otro medio |
| PQRS sobre otro residente (ruido) | Se permite; la respuesta no revela datos del otro residente |
| PQRS de un arrendatario cuando termina el contrato | Se cierra sola con la cuenta; el historial queda en la unidad |
| Informe con un periodo sin datos (conjunto nuevo) | Muestra lo que hay y marca "sin datos" por sección, sin ceros engañosos |
| Varias administradoras en el mismo conjunto | La bandeja PQRS muestra quién respondió |

## Pantallas y estados que salen de F8
- **A6 · Comunicados:** nuevo, programado, publicado, editado y retirado; lecturas y no alcanzados.
- **A6 · Bandeja PQRS:** filtros por estado y plazo; detalle con historial.
- **A7 · Informe de asamblea:** periodo, vista previa con notas y PDF.
- **C1 · Inicio:** comunicado importante fijo arriba.
- **C5 · Comunicados:** lista y detalle.
- **C5 · PQRS:** crear, mis PQRS y detalle con estado, respuesta y reabrir.

## Decisiones para validar
1. **Los comunicados van sin comentarios.** La conversación va por PQRS, para no replicar el WhatsApp.
2. **PQRS privada, con número, plazo configurable y alerta de vencimiento.** No es anónima en el MVP 1.
3. **Cierre automático a los 5 días** si el residente no reabre; se reabre una sola vez.
4. **Informe de asamblea mínimo:** solo cifras agregadas y un PDF. Quórum y votaciones quedan para otro producto.
5. **La lista de morosos por nombre no sale del informe** hasta que lo confirme el abogado.
