# Cambios de OpenSpec pendientes

Fase 1 (planear): un cambio por funcionalidad de `agent.md` que aún no está construida. Ninguno se implementa sin que el CEO apruebe el alcance (*Supuesto*) o llegue la decisión externa que lo bloquea (ver `docs/TRASPASO.md`).

| Cambio | Qué cubre | Estado | Lo que espera |
|---|---|---|---|
| `cuota-extraordinaria` | Cuota extraordinaria en una fecha | Listo para revisión | Aprobación del CEO; forma de reparto |
| `canon-zonas-comunes` | Canon de zonas comunes cobrado en la cuota | Listo para revisión | Aprobación del CEO |
| `control-de-gastos` | Gastos, presupuesto por categoría, fondo de reserva e informe | Listo para revisión | Aprobación del CEO; formato del contador |
| `encuestas-votaciones` | Encuestas consultivas por unidad | Listo para revisión | Aprobación del CEO |
| `tickets-mantenimiento` | Tickets, proveedores y mantenimiento preventivo | Listo para revisión | Aprobación del CEO; límite con PQRS |
| `interes-de-mora` | Interés parametrizable y recordatorios | **Bloqueado** | Abogado o contador (CU-1.02.12) |
| `pago-en-linea-pse` | Pago en línea con webhook | Construido con pasarela de prueba, apagado | Elegir proveedor (Wompi o PayU), comisión y llaves |
| `centro-notificaciones` | Bandeja, servicio único y canales | Parcial: la app puede ir primero | Proveedor de correo y push |
| `reportes-novedades-ia` | Novedades con triage de IA | Parcial: el reporte manual puede ir primero | Proveedor de IA y datos personales |
| `chatbot-reglamento` | Biblioteca de documentos y bot RAG | Parcial: la biblioteca puede ir primero | IA, `pgvector` y Blob Storage |
| `reportes-emergencia-ia` | Chat que redacta reportes a entidades | **Bloqueado** | CEO y Hawin: alcance, IA, datos sensibles |
| `reconocimiento-facial` | Rostro opcional y reconocimiento en portería | **Bloqueado** | CEO y abogado (Ley 1581), proveedor y hardware |

Sin cambio todavía (decisión externa): selector de conjunto de la cabecera (CEO), vigilantes y turnos con PIN (Ingeniería), librería de PDF y de QR (Hawin), almacenamiento en Azure Blob, abono parcial y deuda al cambiar de propietario (abogado o contador).

Orden sugerido: los que agregan una línea a la cuota (`cuota-extraordinaria`, `canon-zonas-comunes`) tocan `Fee`; implementarlos uno a uno para no mezclar migraciones.

## Archivados

Terminados: sus requisitos ya son la referencia en `openspec/specs/`.

| Cambio | Qué cubre | Especificaciones | Sigue como *Supuesto* |
|---|---|---|---|
| [`agregar-multas`](changes/archive/2026-12-22-agregar-multas/) | Multas, apelaciones y cobro en la cuota | `fines`, `fine-appeals`, `fine-billing` | Alcance (CEO); plazo de apelación, valor máximo y debido proceso (abogado) |
