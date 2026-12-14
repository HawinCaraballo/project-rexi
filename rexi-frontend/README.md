# rexi-frontend

Aplicación web de Rexi: administradora, residente y portería. Parte del prototipo aprobado (repo de diseño `heinerrp/conjunto-360`) con la arquitectura de [`docs/architecture/frontend.md`](../docs/architecture/frontend.md).

## Correr
```bash
npm install
npm run dev
```
Sin `NEXT_PUBLIC_API_URL` (ver `.env.example`) las pantallas usan los datos inventados de la demo (`src/lib/demo/store.ts`).

## Revisar
```bash
npx next build
npm run check
```
`check` corre `tokens:check`, `check:layout`, `check:focus`, `check:a11y`, `check:texto`, `check:contraste` y `check:consistencia` con el Chrome del equipo. `CHECK_RUTAS` limita las rutas y `CHECK_DETALLE=1` muestra el HTML de cada infracción de axe.

## Docker
```bash
docker build -t rexi-frontend --build-arg NEXT_PUBLIC_API_URL=https://api.ejemplo/api/v1 .
docker run -p 3000:3000 rexi-frontend
```

## Estructura
| Carpeta | Qué hay |
|---|---|
| `src/app/[locale]/` | Rutas por superficie: `administradora/`, `residente/`, `porteria/`. `componentes/` es el catálogo del sistema de diseño. Español sin prefijo, inglés en `/en` |
| `src/i18n/` | Idiomas (next-intl): rutas, navegación que conserva el idioma y textos `messages/es.json` y `en.json` |
| `src/components/ui/` | Componentes del sistema de diseño (fichas en `docs/producto/04-test-launch/handoff/specs.md`) |
| `src/modules/` | Lógica por módulo del backend (servicios, hooks, esquemas Zod) |
| `src/services/api.ts` | Cliente Axios con token y renovación ante 401 |
| `src/store/` | Estado global (Zustand): sesión |
| `src/types/` | Contratos de la API y permisos por rol |
| `src/data/`, `src/lib/demo/` | Datos inventados y almacén de la demo |
| `tokens/` | Tokens de diseño (W3C DTCG) |
| `scripts/` | Revisiones automáticas de interfaz |
