# Módulos

Un módulo por contexto del backend (`docs/architecture/backend.md`). Cada uno lleva sus `services/` (llamadas a la API), `hooks/` (TanStack Query) y `schemas/` (Zod).

Mientras no exista el backend, los servicios devuelven los datos de `src/lib/demo/store.ts` cuando `USE_DEMO_DATA` es verdadero (`src/lib/constants.ts`). Cada acción del almacén de la demo es un endpoint del backend real.

| Módulo | Épicas (docs/producto/handoff/tickets) | Fase |
|---|---|---|
| `auth` | E06 activar residente, ingreso | 1 |
| `complexes` | E01 importar estructura, E09 reglas | 2 |
| `people` | E06 propietarios y arrendatarios | 2 |
| `finance` | E02 cuotas y pagos | 2 |
| `security` | E03 vehículos, E04 visitantes, E05 portería, E09 vigilantes | 3 |
| `facilities` | E07 encomiendas y reservas | 3 |
| `communication` | E08 comunicados, PQRS, informe | 3 |
