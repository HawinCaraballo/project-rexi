# Documentación de producto y diseño de Rexi

Esta carpeta trae, completa, la documentación del proyecto de diseño (repositorio `heinerrp/conjunto-360`, carpeta `projects/conjunto-360/`): investigación, flujos aprobados, sistema de diseño, specs, estados y las historias de usuario con sus criterios de aceptación. El código del prototipo pasó a [`../../rexi-frontend/`](../../rexi-frontend/).

## Qué manda cuando dos documentos no coinciden
1. **Pantallas, textos, estados y reglas de negocio:** esta carpeta y el código de `rexi-frontend`. El prototipo es la fuente de los textos finales.
2. **Arquitectura, stack y base de datos:** [`../architecture/`](../architecture/) (Hawin).
3. Los mockups HTML de [`/ux`](../../ux/) y las tareas de [`../tasks/`](../tasks/) quedan como referencia; donde contradigan a esta carpeta, gana esta carpeta.

## Por dónde empezar
| Para | Lee |
|---|---|
| Qué es el producto, alcance del MVP 1 y supuestos | [`brief.md`](brief.md) |
| Decisiones aprobadas por el CEO, con fecha, y preguntas abiertas | [`STATUS.md`](STATUS.md) |
| Problemas que resuelve | [`01-understand/problems.md`](01-understand/problems.md) |
| Flujos aprobados F1 a F9 y casos borde | [`02-plan/flows/`](02-plan/flows/), [`02-plan/edge-cases.md`](02-plan/edge-cases.md) |
| Mapa de pantallas | [`02-plan/screens.md`](02-plan/screens.md) |
| Sistema de diseño, textos y movimiento | [`03-design-build/design-system.md`](03-design-build/design-system.md), [`03-design-build/contenido.md`](03-design-build/contenido.md), [`03-design-build/motion/`](03-design-build/motion/) |
| Paquete de entrega a ingeniería | [`04-test-launch/handoff/README.md`](04-test-launch/handoff/README.md) |
| Reglas globales y ficha de cada componente | [`04-test-launch/handoff/specs.md`](04-test-launch/handoff/specs.md) |
| Qué ve el usuario en cada estado de cada pantalla | [`04-test-launch/handoff/states-edge-cases.md`](04-test-launch/handoff/states-edge-cases.md) |
| **Historias de usuario y criterios de aceptación** (10 épicas, 110 casos de uso, 511 escenarios en Gherkin) | [`04-test-launch/handoff/tickets/`](04-test-launch/handoff/tickets/) |
| Plan de pruebas con usuarios | [`04-test-launch/test-plan.md`](04-test-launch/test-plan.md) |
| Material de origen (conversaciones con el CEO, investigación web, capturas) | [`inputs/`](inputs/) |

## Rutas que cambiaron
Los documentos se escribieron en el repo de diseño. Al leerlos aquí:
- `03-design-build/prototype/` → [`rexi-frontend/`](../../rexi-frontend/) (por ejemplo, `prototype/src/lib/demo/store.ts` → `rexi-frontend/src/lib/demo/store.ts`).
- `03-design-build/tokens/tokens.json` → [`rexi-frontend/tokens/tokens.json`](../../rexi-frontend/tokens/tokens.json).
- `inputs/2026-12-10-repo-rexi/` es una copia de este mismo repositorio, por eso no se trajo.
