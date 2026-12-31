# Reglas del repositorio · Rexi

Producto SaaS para administrar conjuntos residenciales (propiedad horizontal) en Colombia: administradora, residente (propietario y arrendatario) y portería.

## Antes de programar
1. Lee [`docs/producto/README.md`](docs/producto/README.md) y [`docs/producto/STATUS.md`](docs/producto/STATUS.md): decisiones aprobadas y preguntas abiertas. No vuelvas a preguntar lo que ya está ahí.
2. Para una pantalla o un endpoint, abre su épica en [`docs/producto/04-test-launch/handoff/tickets/`](docs/producto/04-test-launch/handoff/tickets/) (historia de usuario y `.feature` con los criterios de aceptación) y sus estados en `states-edge-cases.md`.
3. Arquitectura y stack: [`docs/architecture/`](docs/architecture/). No modifiques ni borres [`agent.md`](agent.md).

## Qué manda
- **Producto y diseño** (pantallas, textos, estados, reglas de negocio): `docs/producto/` y el código de `rexi-frontend`. Los textos de la interfaz salen tal cual del prototipo; no se inventan.
- **Arquitectura:** `docs/architecture/`.
- Datos sin fuente se marcan como *Supuesto* o *Dato pendiente*; nunca se inventan. Lo bloqueado por una pregunta abierta no se implementa hasta que el CEO la responda.
- El CEO decide producto y diseño. Ingeniería (Hawin) decide stack y arquitectura.

## Idioma
- Conversación, documentación, commits y pull requests en **español**.
- Interfaz en español (Colombia) por defecto; inglés como segundo idioma.

## Frontend (`rexi-frontend/`)
- Next.js 16 (App Router), React 19, TypeScript, Tailwind v4 **solo como motor** con los tokens de Rexi (`tokens/tokens.json` ↔ `src/app/globals.css`), Radix sin el estilo de shadcn, íconos Phosphor. TanStack Query, Zustand, React Hook Form + Zod, Axios.
- Componentes de UI propios en `src/components/ui/`: úsalos antes de crear otro. Reglas globales en `docs/producto/04-test-launch/handoff/specs.md` (fechas con mayúscula, separador «|», una sola tarjeta destacada por pantalla, estados siempre en chip, listas que crecen con buscador, etc.).
- **Idiomas (next-intl):** español (Colombia) sin prefijo (`/administradora`) e inglés con `/en` (`/en/administradora`). Todas las rutas viven en `src/app/[locale]/`. Para enlazar y navegar usa `Link`, `useRouter` y `redirect` de `@/i18n/navigation`, nunca los de `next/link` o `next/navigation`. Los textos van en `src/i18n/messages/es.json` (fuente, sale del prototipo) y `en.json`, por espacio de nombres (`nav`, `shell`, uno por pantalla o módulo); en componentes, `useTranslations`. Al pasar una pantalla, mueve todos sus textos a la vez y deja igual el español.
- Mientras no exista backend, los servicios usan `src/lib/demo/store.ts` (`USE_DEMO_DATA`). Cada acción de ese almacén es un endpoint del backend.
- **Skills obligatorias en el frontend:** al implementar algo desde cero o mejorar código en `rexi-frontend/`, invoca antes de programar las skills de `.claude/skills/`: `next-best-practices` y `nextjs-app-router-patterns` (App Router, Server/Client Components, datos, caché), `vercel-react-best-practices` (rendimiento de React/Next.js) y `vercel-composition-patterns` (composición de componentes). Son guías genéricas: si chocan con este documento, `docs/producto` o los componentes de `src/components/ui/` (p. ej. Radix sin el estilo de shadcn, Tailwind solo como motor, `Link`/`useRouter` de `@/i18n/navigation`), mandan estos últimos.
- Antes de abrir un PR: `npx next build` y `npm run check` (tokens, layout a 390/768/1280, foco, axe, texto al 200 %, alto contraste y consistencia) sin problemas.

## Backend (`rexi-backend/`)
- .NET 10, ASP.NET Core, arquitectura limpia, monolito modular, EF Core + PostgreSQL con un esquema por módulo (snake_case), MediatR 12 (última versión con licencia libre)/CQRS, FluentValidation. Ver `docs/architecture/backend.md`, `database.md` y `rexi-backend/README.md`.
- Cada caso de uso es un comando o consulta en `Rexi.Application/<Módulo>/` que devuelve `Result`; el controlador lo traduce a ProblemDetails. Los títulos de error van en español, listos para mostrar.
- Reglas de negocio de `docs/producto` mandan sobre `docs/architecture` y `docs/tasks` (por ejemplo: interés de mora simple mensual, contraseña de 8 caracteres sin más exigencias).
- Antes de abrir un PR: `dotnet build` sin advertencias de vulnerabilidad (NU1903) y `dotnet test` en verde. Las pruebas de arquitectura impiden que Domain o Application dependan de Infrastructure o de la API.
- Secretos (`Jwt__Secret`, contraseñas) solo en variables de entorno o `.env` (ignorado).
- **Skills obligatorias en el backend:** al implementar algo desde cero o mejorar código en `rexi-backend/` (endpoints, casos de uso, entidades, migraciones, consultas, refactorizaciones), invoca antes de programar las skills de `.claude/skills/`: `dotnet-webapi` (diseño de la Web API), `dotnet-best-practices` (buenas prácticas de .NET y C#) y `optimizing-ef-core-queries` (cuando toques consultas o mapeos de EF Core). Son guías genéricas: si chocan con este documento, `docs/producto` o `docs/architecture` (p. ej. MediatR 12, mora simple, contraseña de 8 caracteres), mandan estos últimos.

## Git
- Nunca trabajes directo en `main`: crea una rama (`feat/…`, `fix/…`, `docs/…`) y abre un **pull request**.
- Commits pequeños y con mensaje en español.
- Nunca subas `.env*` (salvo `.env.example`), `.vercel/`, credenciales, tokens ni datos personales de residentes. Los datos de ejemplo son inventados.

## Linear
El backlog vive en Linear (equipo `HAW`, proyectos **Rexi · MVP 1** y **Rexi · Evolutivos (OpenSpec)**). `.github/workflows/linear.yml` lo sincroniza solo con `scripts/linear/sync.mjs` (ver su `README.md`):
- **Planeación nueva:** al fusionar un PR con un cambio de OpenSpec, o con algo nuevo en `docs/PRD.md` o `docs/TRASPASO.md`, se crea en Linear (cambio con una subissue por tarea, o `PRD · …`/`TRASPASO · …`).
- **Implementación:** al abrir el PR hacia `main`, sus tareas pasan a In Review; al fusionarlo, a Done.
- Para que se muevan, el PR marca `[x]` las tareas terminadas en `tasks.md` y nombra en el título, la descripción o la rama los `CU-1.xx.yy`, `T-1.xx.yy` o `HAW-n` que implementa.
- Si el workflow no corrió (falla, PR desde un fork o sin el secreto `LINEAR_API_KEY`), ejecuta el script a mano después del PR o del merge. La key va en una variable de entorno, nunca en el repositorio.
