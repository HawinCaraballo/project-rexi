# E08 Flujos cortos: comunicados, PQRS e informe de asamblea

> Sale de `02-plan/flows/F8-flujos-cortos.md` (aprobado el 2026-12-11: comunicados sin comentarios, PQRS privada con plazo y cierre a 5 días, informe de asamblea mínimo con cifras agregadas, sin lista de morosos hasta confirmar con el abogado). Superficies A (A6, A7) y C (C1, C5).
> Resuelve **P5** (lo que pasa por WhatsApp queda en un solo canal) y toca **P1** (transparencia en el recaudo, con el informe).
> Criterios de aceptación: `E08-flujos-cortos.feature`. Reglas transversales: `E00-transversal.md`.
> Datos de ejemplo: `prototype/src/app/administradora/comunicados/datos.ts`, `prototype/src/app/residente/pqrs/datos.ts` y `prototype/src/app/administradora/informes/asamblea/datos.ts`. Ahora: viernes 11 dic 2026, 10:00. Administradora de la demo: Carolina Ruiz.

**Lo logra cuando:** la administradora avisa a quien corresponde y sabe quién no recibió el aviso, cada PQRS tiene número, plazo y respuesta, y la asamblea recibe cifras agregadas en un PDF.

**Almacén de la demo:** comunicados, PQRS e informe no están en `lib/demo/store.ts`; usan datos fijos de cada pantalla. Sus endpoints son *Supuesto*.

**Datos de ejemplo:**
- Comunicados: «Corte de agua el martes 15» (todo el conjunto, importante hasta el 15 dic, lo leyeron 28 de 48) | «Pintura de fachada de la Torre B» (programado para el 20 dic a las 9:00) | «Asamblea ordinaria 2027» (solo propietarios, editado, con `convocatoria-asamblea.pdf`) | «Horario de la piscina en diciembre» | «Fumigación de zonas comunes» (retirado). Todo el conjunto: 48 residentes con cuenta activa y 2 sin cuenta.
- PQRS de A-103: PQRS-2026-041 (queja por ruido, recibida) | PQRS-2026-036 (petición de mantenimiento, respondida, se cierra sola el 14 dic) | PQRS-2026-030 (reclamo de cobro, reabierta y vencida) | PQRS-2026-022 (sugerencia, cerrada sola). Otras: PQRS-2026-028 de B-302 (vencida el 7 dic) | PQRS-2026-033 de B-201 (queda 1 día hábil) | PQRS-2026-035 de B-104 | PQRS-2026-040 de A-204 | PQRS-2026-039 de A-102 (enlazada a PQRS-2026-019) | PQRS-2026-025 de B-203 (cerrada por fin de contrato). La siguiente es PQRS-2026-042.

---

## CU-1.08.01 Crear y publicar un comunicado
**Como** administradora **quiero** publicar o programar un comunicado para todo el conjunto, unas torres o unas unidades **para** avisar a quien corresponde sin grupos de WhatsApp.

- **Superficie y pantalla:** A6 Nuevo comunicado.
- **Referencia de diseño:**
  - Prototipo: `/administradora/comunicados/nuevo`.
  - Componente: `03-design-build/prototype/src/app/administradora/comunicados/nuevo/NuevoComunicado.tsx`.
  - Estados: `04-test-launch/handoff/states-edge-cases.md` › «Nuevo comunicado».
- **Reglas de negocio:**
  - Título y texto obligatorios. Adjunto opcional: PDF, JPG o PNG de hasta 10 MB (*Supuesto* de ingeniería en `edge-cases.md`). *Fuente:* F8a.
  - Audiencia: todo el conjunto, torres o unidades, y propietarios, arrendatarios o ambos. Antes de publicar se dice cuántos lo reciben y cuántos no tienen cuenta activa. Audiencia vacía: no se publica. *Fuente:* F8 › Casos borde.
  - «Importante» lo deja fijo arriba en el Inicio del residente hasta la fecha elegida. *Fuente:* F8a.
  - Publicar ahora o programar en una fecha y hora futuras. Al publicar se notifica a los residentes con cuenta activa.
  - Sin comentarios ni respuestas. *Fuente:* F8 › Decisión 1.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /comunicados` `{ titulo, texto, adjunto?, audiencia: { tipo, torres?, unidades?, rol }, importanteHasta?, publicarEn? }`, `GET /comunicados/alcance?audiencia=` → `{ reciben, sinCuenta }`. Trabajo programado que publica los programados.

## CU-1.08.02 Editar, retirar o cancelar la programación
**Como** administradora **quiero** corregir o retirar un comunicado **para** arreglar un error sin borrar el historial.

- **Superficie y pantalla:** A6 Detalle del comunicado y Editar.
- **Referencia de diseño:** prototipo `/administradora/comunicados/detalle?id=<id>` y `/administradora/comunicados/nuevo?id=<id>` | componentes `comunicados/detalle/Detalle.tsx` y `nuevo/NuevoComunicado.tsx`.
- **Reglas de negocio:**
  - Editar un publicado deja la marca «Editado» para los residentes. *Fuente:* F8a.
  - Retirar lo oculta a los residentes y queda en «Retirados». Nada se borra. *Fuente:* F8a.
  - Un programado se edita o se cancela hasta su hora.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `PUT /comunicados/{id}`, `POST /comunicados/{id}/retirar`, `POST /comunicados/{id}/cancelar-programacion`.

## CU-1.08.03 Ver lecturas y quién no lo recibió
**Como** administradora **quiero** saber cuántos leyeron el comunicado y a quiénes no les llegó **para** avisarles por otro medio.

- **Superficie y pantalla:** A6 Comunicados (lista) y Detalle.
- **Referencia de diseño:** prototipo `/administradora/comunicados` | componentes `comunicados/Comunicados.tsx` y `detalle/Detalle.tsx` | estados: `states-edge-cases.md` › «Comunicados».
- **Reglas de negocio:** lecturas como «leyeron de destinatarios con cuenta». Los residentes sin cuenta activa salen en «No lo recibieron», con el estado de su cuenta. *Fuente:* F8 › Casos borde.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /comunicados?estado=`, `GET /comunicados/{id}` → `{ …, leidos, destinatarios, noAlcanzados: [{ nombre, unidad, cuenta }] }`.

## CU-1.08.04 Leer los comunicados (residente)
**Como** residente **quiero** ver los comunicados que me tocan y el importante fijo en Inicio **para** enterarme sin buscar en WhatsApp.

- **Superficie y pantallas:** C1 Inicio (importante fijo); C5 Comunicados y detalle.
- **Referencia de diseño:** prototipo `/residente/comunicados` y `/residente/comunicados/detalle?id=<id>` | componentes `app/residente/comunicados/Comunicados.tsx` y `detalle/page.tsx` | estados: `states-edge-cases.md` › «C5 | Comunicados».
- **Reglas de negocio:**
  - Solo los de su audiencia. Abrir el detalle cuenta como leído.
  - Para preguntar, el detalle lleva a crear una PQRS. *Fuente:* F8 › Decisión 1.
  - Un comunicado retirado ya no se ve y su enlace explica que se retiró.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /residente/comunicados`, `GET /residente/comunicados/{id}` (marca la lectura).

## CU-1.08.05 Radicar una PQRS
**Como** residente **quiero** radicar una petición, queja, reclamo o sugerencia **para** tener número, plazo y respuesta por escrito.

- **Superficie y pantalla:** C5 Nueva PQRS.
- **Referencia de diseño:** prototipo `/residente/pqrs/nueva` | componente `app/residente/pqrs/nueva/NuevaPqrs.tsx` | estados: `states-edge-cases.md` › «Nueva PQRS».
- **Reglas de negocio:**
  - Tipo, categoría y texto obligatorios; foto opcional. Privada: solo la ven el residente y la administración. A nombre de la unidad, no anónima. *Fuente:* F8b, Decisión 2.
  - Número consecutivo por año (PQRS-2026-042) y plazo de 15 días hábiles con festivos de Colombia, configurable en A8 (E09). *Fuente:* F8b.
  - Si se crea desde una PQRS ya reabierta, queda enlazada a ella.
  - Una PQRS sobre otro residente se permite. *Fuente:* F8 › Casos borde.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /pqrs` `{ tipo, categoria, texto, foto?, enlazadaA? }` → `{ numero, vence }`.

## CU-1.08.06 Bandeja de PQRS con plazos
**Como** administradora **quiero** ver las PQRS por estado y plazo, con las vencidas primero **para** responder a tiempo.

- **Superficie y pantalla:** A6 Bandeja de PQRS.
- **Referencia de diseño:** prototipo `/administradora/pqrs` | componente `app/administradora/pqrs/Bandeja.tsx` | estados: `states-edge-cases.md` › «A6 | PQRS».
- **Reglas de negocio:**
  - Filtros «Mostrar» y «Plazo»; la más antigua arriba. *Fuente:* F8 › Pantallas.
  - Plazo en días hábiles. A los 10 días hábiles se avisa a la administradora y al vencer sale en rojo. *Fuente:* F8b.
  - Columna «Responsable»: quién respondió. *Fuente:* F8 › Casos borde.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /pqrs?estado=&plazo=&pagina=`. Trabajo programado del aviso a los 10 días.

## CU-1.08.07 Responder o dejar en trámite
**Como** administradora **quiero** responder una PQRS o dejarla en trámite con una nota **para** que el residente sepa en qué va.

- **Superficie y pantalla:** A6 Detalle de la PQRS.
- **Referencia de diseño:** prototipo `/administradora/pqrs/detalle?id=<id>` | componentes `administradora/pqrs/detalle/Detalle.tsx` y `residente/pqrs/Historial.tsx`.
- **Reglas de negocio:**
  - Responder la deja respondida y el residente confirma o reabre. En trámite sigue abierta; la nota es opcional. *Fuente:* F8b.
  - En quejas por ruido se recuerda no incluir datos de otros residentes. *Fuente:* F8 › Casos borde.
  - Historial completo e inmutable: radicada, en trámite, respuesta, reabierta, cerrada.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /pqrs/{id}/respuesta` `{ texto }`, `POST /pqrs/{id}/tramite` `{ nota? }`.

## CU-1.08.08 Confirmar, reabrir y cierre automático
**Como** residente **quiero** confirmar que quedó resuelta o reabrirla una vez **para** no quedarme con una respuesta que no resuelve.

- **Superficie y pantalla:** C5 Detalle de la PQRS.
- **Referencia de diseño:** prototipo `/residente/pqrs/detalle?id=<id>` | componente `app/residente/pqrs/detalle/Detalle.tsx`.
- **Reglas de negocio:**
  - Se cierra sola 5 días después de la respuesta si el residente no la confirma ni la reabre. *Fuente:* F8 › Decisión 3. Días calendario o hábiles: el prototipo usa días calendario (14 dic tras responder el 9 dic).
  - Se reabre una sola vez, con lo que quedó pendiente; al reabrir corre un plazo nuevo de 15 días hábiles. *Fuente:* `STATUS.md` › 2026-12-11 (gate de wireframes, decisión 1).
  - Después de reabierta, si sigue sin resolverse se crea una nueva, enlazada.
  - La PQRS de un arrendatario se cierra al terminar su contrato; el historial queda en la unidad. *Fuente:* F8 › Casos borde. Depende de E06.
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `POST /pqrs/{id}/cerrar`, `POST /pqrs/{id}/reabrir` `{ comentario }`. Trabajo programado del cierre automático.

## CU-1.08.09 Informe de asamblea
**Como** administradora **quiero** generar un informe con cifras agregadas del periodo **para** proyectarlo o imprimirlo en la asamblea sin armarlo en Excel.

- **Superficie y pantalla:** A7 Informe de asamblea.
- **Referencia de diseño:** prototipo `/administradora/informes/asamblea` (escenarios «Con datos», «Conjunto nuevo», «Generando PDF», «Error al generar») | componentes `app/administradora/informes/asamblea/Informe.tsx` y `datos.ts` | estados: `states-edge-cases.md` › «Informe de asamblea».
- **Reglas de negocio:**
  - Periodo por año o rango de meses. Secciones: recaudo, cartera y mora, PQRS, zonas comunes y accesos. *Fuente:* F8c.
  - Solo cifras agregadas: sin nombres ni montos por unidad (Ley 1581). *Fuente:* F8c, Decisión 5.
  - Sin datos en una sección: «Sin datos en este periodo», nunca ceros engañosos. *Fuente:* F8 › Casos borde.
  - Notas por sección que salen en el PDF. No reemplaza los estados financieros del contador.
- **Dependencias:** E02 (recaudo y cartera), E04 y E05 (accesos), E07 (encomiendas y reservas).
- **Repos:** `@web` `@backend`.
- **Endpoints (*Supuesto*):** `GET /informes/asamblea?desde=&hasta=`, `POST /informes/asamblea/pdf` `{ desde, hasta, notas }` → archivo.

---

## Fuera de estos tickets
- Comentarios o respuestas en los comunicados: no en el MVP 1 (F8, Decisión 1).
- PQRS anónima y PQRS visibles para el consejo: no en el MVP 1 (F8b).
- Lista de morosos o cartera por unidad en el informe: hasta que lo confirme el abogado (F8c, Decisión 5).
- Quórum, votaciones, poderes y acta: producto de asambleas, más adelante (F8c).
- Varias administradoras con permisos por módulo: fuera del MVP (`edge-cases.md` E7).
- Configurar el plazo de la PQRS en el panel de reglas: E09.
