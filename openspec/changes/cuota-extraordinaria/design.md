# Design

## Context

`Fee` ya guarda `ExtraordinaryAmount` y `FeeAmounts` ya suma `Extraordinary` al total, pero `FeeCalculator` lo deja en 0. El cálculo base reparte por coeficiente (`docs/producto` y `agent.md`). Las cuotas se generan como borrador, se ajustan y se envían (`FeeCommands`, #10 a #14). `agregar-multas` y `canon-zonas-comunes` también agregan una línea a la cuota.

## Goals / Non-Goals

**Goals**
- Definir una extraordinaria y repartirla entre las unidades.
- Cobrarla en la cuota del periodo de su fecha, sin cambiar las demás.

**Non-Goals**
- Pago en cuotas de la extraordinaria (diferido, ver preguntas abiertas).
- Votación o aprobación de la asamblea dentro del sistema (solo se guarda la referencia del acta).
- Interés de mora propio de la extraordinaria (lo define `interes-de-mora`).

## Decisions

1. **Dos tablas en el esquema `finance`** (estado guardado `Active` o `Cancelled`; «Cobrada» se deduce de que todas las cuotas que la incluyen ya se enviaron, así no hay que tocar el envío de recibos): `extraordinary_charges` (definición) y `extraordinary_charge_shares` (parte por unidad con `fee_id` nullable). Guardar la parte por unidad al crear evita que un cambio posterior de coeficientes altere lo ya acordado.
2. **Reparto por coeficiente con redondeo al peso:** la diferencia por redondeo se asigna a la unidad de mayor coeficiente para que la suma sea exacta. *Supuesto.*
3. **El cálculo toma las partes pendientes:** `FeeCalculator` recibe la suma de las partes con fecha de cobro dentro del periodo y sin `fee_id`; al generar la cuota se marcan con su `fee_id`. Anular el borrador las libera (mismo patrón que `agregar-multas`).
4. **Detalle por nombre:** el detalle sale de las partes ya enlazadas a la cuota (`fee_id`) unidas al nombre de su extraordinaria (`extraordinaryItems`); no se guarda una lista aparte ni hay columna nueva por nombre.
5. **Permisos y API:** controlador `ExtraordinaryFeesController` con `Policies.ManageComplex`; CQRS con MediatR 12 y `Result` → ProblemDetails; DTOs `sealed record`. Sigue las skills de backend de `CLAUDE.md`.
6. **Concurrencia:** `xmin` en `extraordinary_charges` para que dos ediciones simultáneas no se pisen, y en `extraordinary_charge_shares` para que generar las cuotas mientras se edita o cancela tampoco las descuadre: gana el primero que guarda y el otro recibe 409. Cancelar escribe todas las partes, también las libres, para que el choque se note.
7. **Frontend:** `modules/finance/extraordinarias` con lista, formulario y vista previa del reparto; textos nuevos en `es.json` y `en.json`.

## Risks / Trade-offs

- [Cambian los coeficientes después de crear la extraordinaria] → se guardan las partes al crearla; editar la extraordinaria las recalcula.
- [Varias líneas nuevas en `Fee` desde tres cambios] → coordinar el orden de migraciones; las tres usan el mismo patrón `fee_id` en su tabla.
- [Crear una extraordinaria, o pasarla a otro mes, justo mientras se generan las cuotas de ese mes] → no hay choque que detectar: queda «Programada» y sin cobrar. Se corrige editándola o anulando el borrador del mes.
- [Alcance es Supuesto] → no se implementa sin aprobación del CEO.

## Migration Plan

Migración aditiva (tablas nuevas, sin tocar `fees`). Las cuotas existentes quedan igual. Se muestra la migración sin aplicarla a una base sin aprobación.

## Open Questions

- ¿Se reparte por coeficiente, por partes iguales o ambos? (esta propuesta soporta los dos).
- ¿Se permite pagarla en cuotas (diferido) y con qué interés?
- ¿La administración necesita adjuntar el acta de asamblea?
- Confirmar con el abogado el tratamiento de la extraordinaria en mora (Ley 675).
