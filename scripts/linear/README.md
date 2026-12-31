# Sincronización con Linear

`sync.mjs` mantiene el backlog de Linear (equipo `HAW`) al día con el repositorio. Lo ejecuta `.github/workflows/linear.yml` en cada PR hacia `main`; también se puede correr a mano.

## Qué hace

| Momento | Qué pasa en Linear |
|---|---|
| Se abre o actualiza un PR hacia `main` | Las tareas que el PR marca `[x]` en `openspec/changes/<cambio>/tasks.md` y las issues que menciona (`CU-1.xx.yy`, `T-1.xx.yy` o `HAW-n` en el título, la descripción o la rama) pasan a **In Review**. |
| Se fusiona el PR | 1. Cada cambio de OpenSpec que tocó el PR se crea o completa en **Rexi · Evolutivos (OpenSpec)**: una issue padre `OpenSpec · <cambio>` y una subissue por tarea (las líneas sin número son «Decisión pendiente», con la etiqueta `bloqueado`). 2. Lo nuevo de `docs/PRD.md` (cada sección `###`) y de `docs/TRASPASO.md` (cada viñeta de «Siguiente», «Bloqueado» y «Pendientes menores») se crea como `PRD · …` o `TRASPASO · …`; si solo se editó, se actualiza la descripción. 3. Lo que el PR implementó pasa a **Done**. |

- Es idempotente: busca por título (incluidas las archivadas) antes de crear.
- Nunca retrocede un estado (Done no vuelve a In Review).
- Lo que pasa a Done se archiva, porque el plan gratuito de Linear admite 250 issues activas (`LINEAR_ARCHIVE_DONE=false` lo desactiva).
- Las issues padre pasan a In Progress o Done según sus subissues.

## Uso manual

```powershell
$env:LINEAR_API_KEY = "<key>"            # nunca en el repositorio
node scripts/linear/sync.mjs openspec <cambio> --dry
node scripts/linear/sync.mjs pr-opened --text "feat/mi-rama CU-1.02.12" --dry
node scripts/linear/sync.mjs pr-merged --base <sha>^1 --head <sha> --dry
```

- `--dry` muestra lo que haría sin escribir.
- Sin `--base`, compara con `git merge-base origin/main HEAD`.
- En Windows, detrás del proxy corporativo, agrega `--use-system-ca` a `node`.

## Configuración

- Secreto del repositorio `LINEAR_API_KEY` (API key personal de Linear). Sin él, el workflow termina sin hacer nada.
- `LINEAR_TEAM` cambia el equipo (por defecto `HAW`).
- Los proyectos **Rexi · MVP 1** y **Rexi · Evolutivos (OpenSpec)** y las etiquetas `bloqueado`, `PRD` y `TRASPASO` se crean si no existen.

## Límites

- Con *rebase and merge* solo se lee el último commit; usa *merge* o *squash*.
- Solo se crean como nuevas las viñetas o secciones agregadas en el PR. Las que ya existían y no están en Linear se crean a mano.
