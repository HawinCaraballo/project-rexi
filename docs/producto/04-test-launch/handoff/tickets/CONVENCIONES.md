# Convenciones de los tickets (MVP 1)

Los tickets viven en esta carpeta, una épica por flujo aprobado. Cada épica tiene dos archivos:

- `E<nn>-<slug>.md`: la épica y sus casos de uso. Cada caso trae historia de usuario, referencia de diseño, reglas, dependencias y repos.
- `E<nn>-<slug>.feature`: los criterios de aceptación en Gherkin (`# language: es`), un `Escenario` o `Esquema del escenario` por criterio.

## Identificadores y etiquetas
- Caso de uso: `CU-1.<épica>.<caso>`, por ejemplo `CU-1.03.02` (fase 1 = MVP 1, épica 03, caso 02).
- Cada escenario lleva una etiqueta estable `@CU-1.<épica>.<caso>-<nn>`, más el repo que lo implementa: `@backend`, `@web` o los dos. Así un caso de uso se parte en un ticket por repo.
- `@bloqueado` con un comentario `# Bloqueado: …` cuando depende de una decisión abierta (`STATUS.md` › Preguntas abiertas) o de un *Dato pendiente*.

## Reglas
- Los textos de la interfaz salen tal cual del código del prototipo (`03-design-build/prototype/src`). Nunca se inventan etiquetas de botones ni mensajes.
- Valores concretos en los ejemplos: placas, montos, códigos y unidades de los datos de ejemplo (todos inventados).
- El detalle del front (componentes, validaciones, qué abre cada acción, mensajes por estado) vive en la referencia de diseño, no en el ticket: el ticket la enlaza.
- Solo alcance confirmado: lo que está «por evaluar» o fuera del MVP 1 no se vuelve ticket listo.
- Las reglas transversales (botones, foco, dinero, fechas, bitácora, fidelidad a las capturas) van una sola vez en `E00-transversal`.
- Repositorio del producto: en GitHub, nombre *Dato pendiente*. Los endpoints son *Supuesto* hasta que ingeniería los defina; las acciones del almacén de la demo (`src/lib/demo/store.ts`) muestran qué guarda cada una.
