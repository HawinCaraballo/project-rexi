# rexi-backend

API de Rexi en .NET 10 con arquitectura limpia (monolito modular), EF Core + PostgreSQL y MediatR (CQRS). Arquitectura completa: [`docs/architecture/backend.md`](../docs/architecture/backend.md). Reglas de negocio: [`docs/producto/`](../docs/producto/README.md).

## Estructura
| Proyecto | Qué hay | Depende de |
|---|---|---|
| `Rexi.Domain` | Entidades, roles | nada |
| `Rexi.Application` | Casos de uso (comandos y consultas MediatR), validaciones (FluentValidation), `Result`, interfaces | Domain |
| `Rexi.Infrastructure` | EF Core (`RexiDbContext`, un esquema por módulo, snake_case), Identity, JWT, tokens de refresco, correo | Application |
| `Rexi.API` | Controladores, ProblemDetails, CORS, límites de intentos, Scalar, Hangfire | Application, Infrastructure |
| `tests/` | Unitarias (NSubstitute), de integración (WebApplicationFactory + PostgreSQL) y de arquitectura (NetArchTest) | |

## Correr en local (sin Docker)
Requisitos: .NET 10 y PostgreSQL 17. En Mac: `brew install dotnet@10 postgresql@17`.

```bash
# Base y usuario de desarrollo (una vez)
psql -d postgres -c "CREATE ROLE rexi_dev LOGIN PASSWORD 'rexi_dev' CREATEDB;"
psql -d postgres -c "CREATE DATABASE rexi OWNER rexi_dev;"

# Secretos solo en variables de entorno (nunca en el repositorio)
export Jwt__Secret="$(openssl rand -base64 48)"
export Seed__DevPassword="una-clave-local"   # opcional: crea un usuario de ejemplo por rol

dotnet tool restore
dotnet run --project src/Rexi.API --launch-profile http
```
- API: `http://localhost:5080` (el 5000 lo ocupa AirPlay en macOS). Documentación: `/scalar`. Tareas: `/jobs`. Salud: `/health`.
- Al arrancar aplica las migraciones y crea los roles. Con `Seed__DevPassword` crea `admin@`, `propietario@`, `arrendatario@`, `porteria@` y `plataforma@ejemplo.test`.

## Con Docker
Desde la raíz del repo: `cp .env.example .env`, completa los valores y `docker compose up --build`.

## Pruebas
```bash
dotnet test
```
Las de integración usan la base `rexi_test` (se borra en cada corrida) o la de `REXI_TEST_DB`.

## Migraciones
```bash
dotnet ef migrations add <Nombre> -p src/Rexi.Infrastructure -s src/Rexi.API -o Persistence/Migrations
```

## Sesión (E06 › CU-1.06.05)
| Método | Ruta | Qué hace |
|---|---|---|
| POST | `/api/v1/auth/login` | Devuelve `accessToken` (15 min) y deja el refresco en la cookie httpOnly `rexi_refresh` |
| POST | `/api/v1/auth/refresh` | Rota el token de refresco. Reusar uno viejo cierra todas las sesiones del usuario |
| POST | `/api/v1/auth/logout` | Revoca el refresco y borra la cookie |
| POST | `/api/v1/auth/forgot-password` | Siempre responde igual; no revela si el correo existe. Enlace de 1 hora |
| POST | `/api/v1/auth/reset-password` | `{ email, token, newPassword }` |
| POST | `/api/v1/auth/change-password` | Con sesión |
| GET | `/api/v1/auth/me` | Perfil: `id, fullName, email, role, complexId, unitIds` |

- Contraseña de al menos 8 caracteres, sin exigir mayúsculas ni números (regla de producto, E06).
- Bloqueo de 15 minutos tras 5 intentos fallidos y límite de 10 intentos por minuto por IP.
- Errores como ProblemDetails, con títulos en español listos para mostrar; validación en 422 con errores por campo.
