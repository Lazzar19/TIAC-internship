# Deployment

This document covers configuration, migrations and the Docker stacks. For a short version see [Quick Start](../README.md#quick-start).

## Configuration

| Setting | Local (`dotnet run`) | Docker env var (`.env`) |
|---|---|---|
| JWT signing key | `Jwt:Key` (user-secrets) | `JWT_KEY` |
| Admin email | `Admin:Email` | `ADMIN_EMAIL` (optional) |
| Admin password | `Admin:Password` | `ADMIN_PASSWORD` (optional) |
| Redis password | n/a (Redis optional locally) | `REDIS_PASSWORD` (required) |
| PostgreSQL password | n/a | `POSTGRES_PASSWORD` (production stack) |

Start from [`.env.example`](../.env.example): `cp .env.example .env`.

`Admin:Password` is read from user-secrets or environment variables. A value placed in `appsettings.json` is ignored. In Production the password is read only from the `Admin__Password` environment variable. If either admin value is missing, startup skips the admin account and writes a warning. Registration cannot set `Role`; the seeded account is the admin.

## Migrations

Startup applies the EF Core migrations, both for SQLite and PostgreSQL.

- **Old local `sqlite.db`:** if the file was created before migrations were introduced (when startup used `EnsureCreated`), delete it once. The old file has no `__EFMigrationsHistory` table, so migration cannot update it.
- **Old Docker volume:** a `webapi-data` volume created by the older `EnsureCreated` startup must be removed once: `docker compose down -v`.
- **New migrations:** generate them with `ASPNETCORE_ENVIRONMENT=Production` so the model snapshot stays on PostgreSQL.

## Development stack (`docker-compose.yml`)

```bash
docker compose up --build -d
docker compose down        # data is preserved in named volumes
```

- API on `http://localhost:8080` (`/swagger` in Development).
- SQLite database in the `webapi-data` volume, mounted at `/app/data`.
- Redis 7 with AOF persistence (`redis-data` volume), password-protected, no published port.
- Compose waits until Redis answers an authenticated ping before starting the API. The API container is healthy when `GET /health` succeeds, which checks the database and Redis.

## Production-like stack (`docker-compose.prod.yml`)

```bash
docker compose -f docker-compose.prod.yml up --build -d
```

- `ASPNETCORE_ENVIRONMENT=Production` (Swagger UI is not exposed).
- PostgreSQL 16 (`postgres-data` volume) and Redis 7, both with health checks.
- `POSTGRES_PASSWORD` and `REDIS_PASSWORD` are required. `ADMIN_PASSWORD` is needed only when an admin account should be seeded; the API does not read it from `appsettings`.
- The connection string comes from `ConnectionStrings__DefaultConnection`; `appsettings.Production.json` leaves that value empty.
- Compose starts the API after PostgreSQL and Redis are healthy. The API container is healthy when `GET /health` succeeds. Redis stays on the compose network, with a password and no published port.

## Container image

On every push to `main`, CI publishes the image to GHCR as `ghcr.io/lazzar19/tiac-internship:latest` and `:<commit-sha>`.
