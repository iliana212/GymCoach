# GymCoach 🏋️

[Español](README.md) | **English**

[![CI](https://github.com/iliana212/GymCoach/actions/workflows/ci.yml/badge.svg)](https://github.com/iliana212/GymCoach/actions/workflows/ci.yml) ![.NET](https://img.shields.io/badge/.NET-10-512BD4) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1) ![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)

A **.NET 10** API built with **Clean Architecture** that combines a real exercise catalog ([GymFit API](https://www.gymfit-api.com/)) with an **AI agent**: it chats like a personal trainer, generates validated weekly workout routines and logs your training history.

> Portfolio project under development. Exercise data comes from GymFit API (free plan, non-commercial use only).

## What does it do?

- **Trainer agent (chat):** a language model with tools to search exercises, look up alternatives (easier, harder or equivalent) and calculate total daily energy expenditure (TDEE).
- **Routine generator:** builds a weekly routine based on goal, days per week, level and available equipment. The model only picks and organizes: it **never invents exercises**.
- **Sessions and history:** logs real sets (reps or duration, plus weight) and lets you query the history of any exercise.
- **Bilingual API:** error messages in Spanish or English depending on the request, and filters that accept Spanish values (`mancuernas`, `principiante`, `pecho`).
- **Swappable AI provider:** Groq, Ollama (local) or any OpenAI-compatible service, by changing configuration only.

## Architecture

Clean Architecture, with folders organized by feature inside each layer.

```mermaid
flowchart LR
    API --> Application
    API --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
    Infrastructure -.-> GymFit["GymFit API"]
    Infrastructure -.-> PG[("PostgreSQL")]
    Infrastructure -.-> RD[("Redis")]
    Infrastructure -.-> LLM["Groq / Ollama"]
    API -.-> KC["Keycloak"]
```

| Layer | Responsibility |
|---|---|
| `GymCoach.Domain` | Pure business rules: routine and session validation, TDEE calculation, filter vocabulary |
| `GymCoach.Application` | Use cases, agent tools and prompts, and the ports (`IExerciseCatalog`, `IRoutineRepository`, `ISessionRepository`, `IChatClient`) |
| `GymCoach.Infrastructure` | Adapters: GymFit HTTP client with caching, EF Core with PostgreSQL, and AI clients |
| `GymCoach.API` | Endpoints (Minimal APIs), localization and global error handling |

### Design decisions

- **The model does not invent exercises.** The code gathers real exercises from the catalog, the model picks and organizes them, and the code validates the result (allowed slugs and domain rules), retrying once if it fails.
- **Errors carry a code, not a text.** Exceptions carry a stable code; the API translates them into `ProblemDetails` in the request's language using `.resx` resource files.
- **English contract, localized messages.** Parameter names and values are a single set; anything a person reads is translated. Prompts and tool descriptions, which the model reads, are written in English.
- **Persistence fitted to the data.** Routines are stored as a document (`jsonb`); sessions and sets use relational tables, because per-exercise history is a relational query.
- **Two-level cache.** GymFit responses are kept in memory (30 min) and in Redis (6 h) with `HybridCache`: it saves quota, is shared by the API and the MCP server, and survives restarts. If Redis does not respond, the application keeps working.
- **Delegated identity.** The API stores no passwords and issues no tokens: it validates the Keycloak JWT and filters data by `sub`. Signing in with Google is Keycloak configuration, not code.
- **Rate limiting per person.** Each user (the token's `sub`) has their own counter: 120 requests per minute in general and 10 per minute on the endpoints that call the model (`/api/coach/chat`, `/api/routines/generate`), which protects the Groq and GymFit quotas. Going over answers `429` with `Retry-After`; the values are set in `RateLimiting`.
- **AI as an infrastructure detail.** The application depends on the `IChatClient` abstraction (Microsoft.Extensions.AI), not on a specific provider.

## Tech stack

.NET 10 · ASP.NET Core Minimal APIs · Entity Framework Core + Npgsql · PostgreSQL (`jsonb`) · Redis + HybridCache · Keycloak (OpenID Connect / JWT) · Microsoft.Extensions.AI · Groq / Ollama · Scalar (OpenAPI) · xUnit · Docker and Docker Compose

## Main endpoints

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/exercises/search` | Searches exercises (`query`, `equipment`, `difficulty`, `muscleGroup`, `limit`) |
| `GET` | `/api/exercises/{idOrSlug}` | Exercise detail with alternatives and easier or harder versions |
| `POST` | `/api/coach/chat` | Chats with the agent; returns the reply and the tools it used |
| `POST` | `/api/routines/generate` | Generates and saves a weekly routine |
| `GET` | `/api/routines` · `/api/routines/{id}` | Lists or retrieves saved routines |
| `POST` | `/api/sessions` | Logs a workout session |
| `GET` | `/api/sessions` · `/api/sessions/{id}` | Lists or retrieves sessions |
| `GET` | `/api/exercises/history/{slug}` | Set history for an exercise |
| `GET` | `/health` · `/health/ready` | Process status and PostgreSQL connectivity (no sign-in) |

Interactive documentation is available at `/scalar`.

### Examples

Generate a routine:

```json
POST /api/routines/generate
{
  "goal": "Hypertrophy",
  "daysPerWeek": 3,
  "level": "Beginner",
  "equipment": ["Dumbbell", "Bodyweight"]
}
```

`goal` accepts `Strength`, `Hypertrophy`, `FatLoss` and `GeneralFitness`. Filters also accept Spanish: `"level": "principiante"`, `"equipment": ["mancuernas", "peso corporal"]`.

Log a session:

```json
POST /api/sessions
{
  "routineId": "A_ROUTINE_ID",
  "dayNumber": 1,
  "notes": "Felt good",
  "sets": [
    { "exerciseSlug": "goblet-squat-dumbbell", "setNumber": 1, "reps": 10, "weightKg": 12.5 },
    { "exerciseSlug": "plank", "setNumber": 1, "durationSeconds": 45 }
  ]
}
```

## Quick start with Docker

Requirements: [Docker](https://www.docker.com/) and API keys from [GymFit API](https://www.gymfit-api.com/) and [Groq](https://console.groq.com/) (both have a free plan with no credit card; check their current limits).

```bash
git clone https://github.com/iliana212/GymCoach.git
cd GymCoach
cp .env.example .env     # on Windows: copy .env.example .env
```

Edit `.env` with your values and start everything:

```bash
docker compose up -d --build
```

Open **http://localhost:8080/scalar**. The API, PostgreSQL, Redis and Keycloak start up, and migrations are applied on startup.

| Variable | Description |
|---|---|
| `POSTGRES_PASSWORD` | Database password (required) |
| `GROQ_API_KEY` | Groq key |
| `GYMFIT_API_KEY` | GymFit API key |
| `AI_PROVIDER` | `Groq` (default) or `Ollama` |
| `KEYCLOAK_USER` · `KEYCLOAK_PASSWD` | Keycloak administrator (required) |

> The compose file sets `ASPNETCORE_ENVIRONMENT=Development` (automatic migrations and Scalar enabled). It is intended for local use and demos.

### Using a local model with Ollama

```bash
docker compose --profile ollama up -d
docker exec gymcoach-ollama ollama pull qwen3:4b-instruct-2507-q4_K_M
```

Set `AI_PROVIDER=Ollama` in `.env` and restart the API with `docker compose up -d api`.

> On CPU, models with mandatory reasoning are far too slow for an agent. The generic `qwen3:4b` tag points to a variant of that kind, which is why the *Instruct* variant is used.

## Authentication (Keycloak)

Tokens are issued by **Keycloak** (realm `gymcoach`, imported from `keycloak/realm-gymcoach.json`); the API only validates them. Every endpoint requires a signed-in user and **each person only sees their own routines and sessions** (they are stored with the token's `sub` as `UserId`; someone else's routine answers `404`).

Demo users, for development only: `demo` and `demo2`, password `Demo123!`. Keycloak administration: http://localhost:8180.

```bash
TOKEN=$(curl -s -X POST http://localhost:8180/realms/gymcoach/protocol/openid-connect/token \
  -d client_id=gymcoach-api -d grant_type=password -d username=demo -d 'password=Demo123!' | jq -r .access_token)

curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/routines
```

In Scalar add the `Authorization: Bearer <token>` header. Without a token the API answers `401`. A token from the development realm lasts one hour.

### Signing in with Google (optional)

Keycloak acts as the broker: the API does not change, it only sees Keycloak tokens.

1. In [Google Cloud Console](https://console.cloud.google.com/) create an *OAuth client ID* of type *Web application* with the redirect URI `http://localhost:8180/realms/gymcoach/broker/google/endpoint` (while the consent screen is in *Testing* mode, add your account as a test user).
2. In the Keycloak console: realm `gymcoach` → *Identity providers* → *Google*, and paste the *Client ID* and *Client secret*.
3. The login page will show the Google button. The token's `sub` is still the Keycloak user's.

> The Google secret does **not** go in the repository: the realm export masks it, so this setup is done by hand in each environment.

### Data created before authentication

Earlier rows keep an empty `UserId`, so nobody sees them. To claim them: `UPDATE routines SET "UserId" = '<your sub>' WHERE "UserId" = '00000000-0000-0000-0000-000000000000';` (same for `workout_sessions`), or reset the database with `docker compose down -v`.

## MCP server

`GymCoach.MCP` exposes your routines and history to AI clients through the [Model Context Protocol](https://modelcontextprotocol.io/), reusing the application's use cases and repositories.

| Tool | What it does |
|---|---|
| `list_routines` · `get_routine` | Read the saved routines |
| `log_session` | Log a workout session |
| `get_exercise_history` | Set history for an exercise |
| `get_last_exercise_performance` | What you did last time on an exercise |
| `search_exercises` | Search real exercises in the catalog |

Over HTTP it requires the same Keycloak token as the API (and each person only sees their own data). It publishes `/.well-known/oauth-protected-resource` for MCP clients that can start the OAuth flow; the others use the `Authorization: Bearer` header.

```bash
docker compose up -d --build
# http://localhost:8081/mcp
```

**VS Code** (`.vscode/mcp.json`):

```json
{
  "servers": {
    "gymcoach": {
      "type": "http",
      "url": "http://localhost:8081/mcp",
      "headers": { "Authorization": "Bearer ${input:gymcoach-token}" }
    }
  },
  "inputs": [
    { "type": "promptString", "id": "gymcoach-token", "description": "GymCoach access token", "password": true }
  ]
}
```

**MCP Inspector:** `npx @modelcontextprotocol/inspector`, *Streamable HTTP* transport, the same URL and the token as *Bearer* authentication.

**stdio** (for clients that launch the server as a process; requires PostgreSQL running and migrations applied):

```bash
dotnet publish GymCoach.MCP -c Release -o publish/mcp
```

```json
{
  "mcpServers": {
    "gymcoach": {
      "command": "dotnet",
      "args": ["/path/to/GymCoach/publish/mcp/GymCoach.MCP.dll", "--stdio"],
      "env": {
        "ConnectionStrings__Postgres": "Host=localhost;Port=5433;Database=gymcoach;Username=gymcoach;Password=YOUR_PASSWORD",
        "GymFit__ApiKey": "YOUR_KEY",
        "GymCoach__UserId": "YOUR_KEYCLOAK_USER_ID"
      }
    }
  }
}
```

Over stdio there is no token: the server works as the user in `GymCoach__UserId` (Keycloak console → *Users* → *ID*).

## Running locally (API outside a container)

Requires the .NET 10 SDK. Start only the database and set the secrets:

```bash
docker compose up -d postgres redis keycloak

dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5433;Database=gymcoach;Username=gymcoach;Password=YOUR_PASSWORD" --project GymCoach.API
dotnet user-secrets set "Groq:ApiKey" "YOUR_KEY" --project GymCoach.API
dotnet user-secrets set "GymFit:ApiKey" "YOUR_KEY" --project GymCoach.API
# Optional: without this line the cache stays in memory only
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379,abortConnect=false" --project GymCoach.API

dotnet run --project GymCoach.API
```

The URL is printed in the console; append `/scalar` to see the documentation.

Migrations are applied automatically on startup in `Development`; in other environments set `Database:MigrateOnStartup=true` (the compose file already does).

## Languages

- **Errors** are returned in English or Spanish depending on the `Accept-Language` header. In Scalar, `?culture=es&ui-culture=es` also works.
- The **chat** reply and the routine and day names follow the request language. Exercise names stay in English, as in the catalog.
- Every error includes a stable `code` (for example `invalid_filter`), so a client can decide what to do without depending on the text.

## Tests

```bash
dotnet test
```

The tests do not call external services: they use fake catalogs and language models, and cover domain rules, use cases, the GymFit client (with a simulated HTTP handler), the filter aliases, isolation between users and the configuration (Keycloak realm, compose and the upper/lower case of paths, which Linux does tell apart).

**Continuous integration.** GitHub Actions builds and runs the tests on every push and pull request, and also brings up the whole stack with Docker Compose and runs `scripts/smoke-test.sh`: API and MCP health, rejection without a token, a Keycloak token accepted across containers, and data isolation between two users. You can run it locally with the stack up: `bash scripts/smoke-test.sh` (needs `curl` and `jq`).

## Repository structure

```
GymCoach.Domain/          business rules
GymCoach.Application/     use cases, agent tools and ports
GymCoach.Infrastructure/  GymFit, PostgreSQL and AI providers
GymCoach.API/             endpoints, localization and error handling
GymCoach.MCP/             MCP server
keycloak/                 realm imported at startup
GymCoach.Tests/           unit tests
scripts/                  stack smoke test (used by the CI)
.github/                  CI
docker-compose.yml        API, MCP, PostgreSQL, Redis, Keycloak and optional Ollama
```

## Screenshots

| Scalar — API documentation | Health Check |
|---|---|
| ![Scalar](docs/screenshots/scalar.png) | ![HealthCheck](docs/screenshots/healthcheck.png) |

| Coach - AI Chat | Routines |
|---|---|
| ![Coach](docs/screenshots/chat-AI.png) | ![Routines](docs/screenshots/routines.png) |

| MCP Inspector | MCP Tools |
|---|---|
| ![Inspector](docs/screenshots/mcp-inspector.png) | ![Tools](docs/screenshots/mcp-tools.png) |


## Roadmap

- [x] Own MCP server to query routines and log sessions from AI clients
- [x] GymFit caching with Redis
- [x] Authentication and users with Keycloak
- [ ] Web client

## Credits

Exercise data: [GymFit API](https://www.gymfit-api.com/).
