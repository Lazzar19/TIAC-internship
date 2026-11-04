# WebAPI — Product & User Management REST API

![CI](https://github.com/Lazzar19/TIAC-internship/actions/workflows/ci.yml/badge.svg)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A REST API service built during an internship program, implemented in **ASP.NET Core (.NET 10)** with a focus on clean layered architecture, secure authentication, environment-specific infrastructure, Redis caching, and full containerization.

## Table of Contents

- [My Contribution](#my-contribution)
- [Overview](#overview)
- [Architecture](#architecture)
- [Engineering Decisions](#engineering-decisions)
- [Tech Stack](#tech-stack)
- [Features](#features)
- [Project Structure](#project-structure)
- [Quick Start](#quick-start)
- [API Documentation](#api-documentation)
- [API Examples](#api-examples)
- [Authentication](#authentication)
- [Testing](#testing)
- [CI/CD](#cicd)
- [Project Status](#project-status)
- [License](#license)

## My Contribution

I built this project during the internship program at TIAC. I wrote all of the code in this repository myself. I designed and implemented the layers, the authentication and session handling, inventory logic, caching, Docker setup, tests, and the CI pipeline. Mentors at TIAC provided guidelines, pointed out areas to focus on during review (security, consistency, testability), and shared learning materials. The implementation decisions and their trade-offs described below are my own.

## Overview

The API manages products (`Product`) and users (`User`), linked through a `UserProduct` join entity that tracks how many units of a given product a given user owns, with stock validation and atomic inventory updates on every assignment. It supports full CRUD operations, pagination and filtering, JWT authentication with refresh token rotation and role-based authorization, rate limiting, and input validation.

## Architecture

The project follows a **layered (Clean/Onion) architecture**, split into four separate projects within a single solution:

```
Domain  ←  Application  ←  Infrastructure  ←  Api
(core)                                       (outermost layer)
```

Dependencies flow in a single direction only — inner layers never depend on outer ones.

| Layer | Contains | Depends on |
|---|---|---|
| **Domain** | Entities (`Product`, `User`, `UserProduct`, `RefreshToken`) and `Role` | Nothing (no references) |
| **Application** | DTOs, query parameters, validators, repository interfaces, and services for assignment, session revocation, and product cache coordination | Domain |
| **Infrastructure** | `ApplicationDbContext`, repositories, `TokenService`, password hashing, and the Redis cache | Application + Domain |
| **Api** | Controllers, `Program.cs`, middleware, Swagger/JWT configuration, health checks, rate limiting | Everything else |

Controllers authorize the caller, call a service, and map the result to an HTTP status. Repositories run queries and `SaveChanges`. After a successful save, the service updates the product cache. Assignment and refresh-token revocation can be tested without HTTP. The conditional stock update stays in the repository because it is a database statement. Swapping SQLite for PostgreSQL stays inside Infrastructure.

## Engineering Decisions

**Refresh tokens.** Only a SHA-256 hash of each refresh token is stored. A refresh token lives for 1 day and is rotated on every use: the old token is revoked and linked to its successor. On relational databases the old token is claimed with a single conditional `UPDATE` inside a transaction, so two concurrent refreshes cannot both succeed. Presenting an already revoked token is treated as reuse and revokes all active tokens of that user. A session cannot be extended past 7 days from login. `POST /api/auth/logout` revokes all refresh tokens of the caller.

**Password hashing.** PBKDF2 (HMAC-SHA256) with a 128-bit random salt per password and 600,000 iterations. The hash format (`v1.<iterations>.<salt>.<subkey>`) stores the iteration count, so it can be raised later; older hashes still verify at 100,000 iterations. Comparison uses `CryptographicOperations.FixedTimeEquals`.

**Inventory consistency.** Stock changes only through assignment and unassignment. Each change is one conditional `UPDATE ... SET Stock = Stock + delta WHERE Stock >= required`, so a sale is rejected when stock is no longer available instead of overselling under concurrency. Products carry a `RowVersion` concurrency token; a conflicting edit returns HTTP 409. Deleting a product that is still assigned to a user also returns 409.

**Caching.** Product reads go through Redis. List cache keys include a version number (`products:list:{version}:...`); every write bumps the version, so the next read misses the old entries instead of returning stale data. Any cache error is logged and the request falls back to the database.

**Health and startup ordering.** `/health` checks the database, and Redis when it is configured. In Docker Compose the API starts only after Redis (and PostgreSQL in the production stack) report healthy, and the API container itself is healthy once `/health` succeeds.

## Tech Stack

- **ASP.NET Core 10** — Web API framework
- **Entity Framework Core 10 + SQLite / PostgreSQL** — ORM and databases (SQLite for development, PostgreSQL for production)
- **FluentValidation** — declarative input validation
- **JWT (JSON Web Tokens)** — authentication with access + refresh token rotation
- **PBKDF2 (Rfc2898DeriveBytes)** — salted password hashing, 600,000 iterations, iteration count stored in the hash
- **Redis** — distributed caching for hot reads, with version-based invalidation
- **Serilog** — structured logging with per-request logging
- **Swashbuckle / Swagger** — OpenAPI documentation
- **xUnit + Moq + FluentAssertions** — unit and integration testing
- **Docker + Docker Compose** — containerization (separate dev and production stacks)
- **GitHub Actions** — CI/CD pipeline with automated Docker image publishing

## Features

- ✅ CRUD operations for products and users
- ✅ Repository pattern with interfaces (testability, swappable implementations)
- ✅ DTOs separated by purpose (`Create`, `Update`, read-only `Dto`) — prevents leaking internal/sensitive fields (e.g. `PasswordHash`) and prevents clients from setting server-generated fields (`Id`, `CreatedAt`)
- ✅ FluentValidation on all input models
- ✅ `GET /api/user/me` returns the user in the access token. The route does not take a user id
- ✅ JWT authentication (register/login) with hashed passwords (PBKDF2 + salt + `FixedTimeEquals` comparison resistant to timing attacks)
- ✅ Refresh token rotation: the database stores a SHA-256 hash, reuse of a revoked token ends that user's sessions, and a session cannot be refreshed after 7 days
- ✅ Rate limiting on register, login, and refresh (5 requests/min per IP) to mitigate brute-force attacks
- ✅ Stock changes only through assignment and unassignment. A conditional database update rejects a sale when stock is no longer available, and `RowVersion` rejects a conflicting product edit with HTTP 409
- ✅ Pagination and filtering (`GET /api/product?pageNumber=1&pageSize=10&search=...&minPrice=...&maxPrice=...`). Page number and page size are at least 1, and page size is at most 50. `GET /api/user` uses the same page shape
- ✅ Redis-backed caching for product reads. The list key includes a version, so a write is visible on the next read, and a cache failure falls back to the database
- ✅ Structured logging via Serilog (console sink, per-request request/response logging)
- ✅ Health check endpoint (`/health`) for the database, and Redis when it is configured
- ✅ Swagger UI with JWT Bearer authorization support
- ✅ Dockerized development stack with persistent SQLite data and Redis cache
- ✅ Docker Compose healthchecks for the API, PostgreSQL, and Redis. Redis has no published port and requires a password
- ✅ CI/CD pipeline (build + test on every push, Docker image publish to GHCR on `main`)
- ✅ 115+ unit and integration tests (validators, hashing, repository logic, full HTTP request/response flows)

## Project Structure

```
WebAPI/
├── WebAPI.sln
├── Dockerfile
├── docker-compose.yml
├── docker-compose.prod.yml
├── .dockerignore
├── .github/workflows/ci.yml
├── WebAPI/                        # Api layer
│   ├── Controllers/
│   ├── Middleware/
│   ├── Program.cs
│   ├── appsettings.json
│   └── appsettings.Production.json
├── WebAPI.Domain/                 # Domain layer
│   └── Entities/                  # Product, User, UserProduct, RefreshToken, Role
├── WebAPI.Application/            # Application layer
│   ├── DTO/
│   ├── Interfaces/
│   ├── Services/
│   ├── Validators/
│   └── Mapping/
├── WebAPI.Infrastructure/         # Infrastructure layer
│   ├── Migrations/
│   ├── ApplicationDbContext.cs
│   ├── DatabaseExtensions.cs      # provider + cache DI registration
│   └── (Repository implementations, TokenService, PasswordHasher)
└── WebAPI.Tests/                  # Unit + integration tests
```

## Quick Start

### Local (without Docker)

**Prerequisites:** .NET 10 SDK

```bash
git clone https://github.com/Lazzar19/TIAC-internship.git
cd TIAC-internship

dotnet user-secrets set "Jwt:Key" "<random-string-at-least-32-characters>" --project WebAPI
dotnet user-secrets set "Admin:Email" "admin@example.com" --project WebAPI
dotnet user-secrets set "Admin:Password" "<password>" --project WebAPI

dotnet run --project WebAPI
```

Swagger UI: `http://localhost:5080/swagger`. Startup applies EF Core migrations to SQLite. Without the admin values the API still starts, but no admin account is seeded.

### Docker (SQLite + Redis)

```bash
cp .env.example .env   # then fill in the values
docker compose up --build -d
```

Swagger UI: `http://localhost:8080/swagger`. `REDIS_PASSWORD` is required; Compose refuses to start without it.

### Production-like stack (PostgreSQL + Redis)

```bash
docker compose -f docker-compose.prod.yml up --build -d
```

Uses the same `.env` file, plus `POSTGRES_PASSWORD`. See [docs/deployment.md](docs/deployment.md) for environment variables, migrations, old-volume caveats and the production stack details.

## API Documentation

Full interactive documentation is available via Swagger UI (`/swagger`) once the app is running (Development only). `POST /api/auth/register` is the only public way to create an account. `POST /api/user` creates an account for an administrator.

Key endpoints:

| Method | Route | Description | Auth Required |
|---|---|---|---|
| `POST` | `/api/auth/register` | Register a new user. Returns 201 | No |
| `POST` | `/api/auth/login` | Log in, returns access + refresh tokens | No |
| `POST` | `/api/auth/refresh` | Exchange a valid refresh token for a new token pair | No |
| `POST` | `/api/auth/logout` | Revoke all refresh tokens for the user in the access token | Yes |
| `GET` | `/api/product` | List products (pagination + filtering) | Yes |
| `GET` | `/api/product/{id}` | Get product details | Yes |
| `POST` | `/api/product` | Create a product | Yes (Admin) |
| `PUT` | `/api/product/{id}` | Update name, description, and price. Stock is unchanged | Yes (Admin) |
| `DELETE` | `/api/product/{id}` | Delete a product. 409 while any user still owns units | Yes (Admin) |
| `GET` | `/api/user` | List users (`pageNumber`, `pageSize`) | Yes (Admin) |
| `GET` | `/api/user/me` | Current user from the access token | Yes |
| `GET` | `/api/user/{id}` | User details | Yes (self or Admin) |
| `POST` | `/api/user` | Create a user | Yes (Admin) |
| `PUT` | `/api/user/{id}` | Update a user | Yes (self or Admin) |
| `PUT` | `/api/user/{id}/password` | Change password | Yes (self or Admin) |
| `DELETE` | `/api/user/{id}` | Delete a user | Yes (Admin) |
| `GET` | `/api/users/{userId}/products` | Products assigned to a user | Yes (self or Admin) |
| `POST` | `/api/users/{userId}/products` | Set the total quantity a user owns. Replaces the previous quantity and adjusts stock by the difference | Yes (self or Admin) |
| `DELETE` | `/api/users/{userId}/products/{productId}` | Unassign a product, restoring stock | Yes (self or Admin) |
| `GET` | `/health` | Health check for the database, and Redis when it is configured | No |

## API Examples

Ports: `5080` for `dotnet run`, `8080` for Docker Compose.

**Register** (returns `201 Created` with the new user):

```bash
curl -X POST http://localhost:5080/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"username":"jane","email":"jane@example.com","password":"a-long-password-123"}'
```

```json
{ "id": 2, "userName": "jane", "email": "jane@example.com", "createdAt": "2026-01-01T10:00:00Z" }
```

**Log in:**

```bash
curl -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"jane@example.com","password":"a-long-password-123"}'
```

```json
{ "token": "eyJhbGciOiJIUzI1NiIs...", "username": "jane", "refreshToken": "q3Vb9...Zk=" }
```

**Authenticated request:**

```bash
curl "http://localhost:5080/api/product?pageNumber=1&pageSize=10" \
  -H "Authorization: Bearer <token>"
```

```json
{
  "items": [
    { "id": 1, "name": "Keyboard", "description": "Mechanical", "price": 79.99, "stock": 12, "createdAt": "2026-01-01T10:00:00Z" }
  ],
  "pageNumber": 1, "pageSize": 10, "totalCount": 1, "totalPages": 1
}
```

**Error response** (`ProblemDetails`, e.g. wrong password → `401`):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Invalid email or password",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

## Authentication

The API uses **JWT Bearer** authentication with refresh token rotation. After a successful login:

1. Copy the returned `token`.
2. In Swagger UI, click **Authorize** and enter `Bearer <token>`.
3. All protected endpoints (`[Authorize]`) are now accessible for the duration of the token.
4. When the access token expires, exchange the `refreshToken` via `/api/auth/refresh` for a new pair — the old refresh token is revoked on use.

After logout the access token stays valid until it expires (30 minutes). Logout revokes refresh tokens, so they can no longer extend the session.

Passwords are stored exclusively as **PBKDF2 hashes** (HMAC-SHA256, 128-bit random salt per user) — never as plain text. New hashes use 600,000 iterations and store that count, so it can be raised later. Older `salt-subkey` hashes still verify at 100,000 iterations. A password must be 12 to 128 characters. Register, login, and refresh are rate-limited to mitigate brute-force attacks. The limit uses the connection's remote IP. Forwarded headers are not enabled, because this API is not configured to run behind a trusted proxy.

Error responses use `ProblemDetails`. The message is in `detail`, and an unhandled error is HTTP 500 in the same shape, with `traceId` and without a stack trace.

## Testing

```bash
dotnet test
```

The test project (`WebAPI.Tests`) contains 115+ tests (xUnit `Fact`/`Theory`, some theories expand into several cases) covering:
- FluentValidation rules, including boundary cases (e.g. exactly at `MaximumLength`, `GreaterThan(0)` limits)
- Password hashing and verification
- Repository logic (pagination, filtering, stock validation) using an EF Core in-memory database
- JWT token generation and claim content
- Full HTTP integration tests via `WebApplicationFactory`: auth flows, admin-only authorization, product/user CRUD, rate limiting behavior
- Cache fallback when the Redis client throws

The PostgreSQL container test uses a custom `[DockerFact]` attribute and is skipped automatically when Docker is not available (no `/var/run/docker.sock` and no reachable `DOCKER_HOST`).

## CI/CD

The [GitHub Actions workflow](.github/workflows/ci.yml) runs on every push and pull request to `main` (and manually via `workflow_dispatch`):

1. `build-and-test`: `dotnet restore`, `dotnet build --configuration Release`, `dotnet test` on `ubuntu-latest` with .NET 10.
2. `publish-docker-image`: only on pushes to `main` and only after tests pass, builds the `Dockerfile` and pushes it to GitHub Container Registry as `ghcr.io/lazzar19/tiac-internship:latest` and `:<commit-sha>`.

CI does not start the Docker Compose stacks; those are verified by running them locally.

## Project Status

This project is complete as an internship and portfolio project. It is not maintained as a production service. The items below are possible extensions, not unfinished core requirements:

- CORS policy configuration for browser-based clients
- API versioning (`/api/v1/...`)
- Soft delete for products and users, with audit history
- Automated tests for the full Compose stack (Redis failure handling is currently tested by mocking the cache client)

## License

[MIT](LICENSE) © 2026 Lazar Nikolic
