# GymCoach 🏋️

[Español](README.md) | **English**

![.NET](https://img.shields.io/badge/.NET-10-512BD4) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1) ![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)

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
- **AI as an infrastructure detail.** The application depends on the `IChatClient` abstraction (Microsoft.Extensions.AI), not on a specific provider.

## Tech stack

.NET 10 · ASP.NET Core Minimal APIs · Entity Framework Core + Npgsql · PostgreSQL (`jsonb`) · Redis + HybridCache · Microsoft.Extensions.AI · Groq / Ollama · Scalar (OpenAPI) · xUnit · Docker and Docker Compose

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

Open **http://localhost:8080/scalar**. The API and PostgreSQL start up, and migrations are applied on startup.

| Variable | Description |
|---|---|
| `POSTGRES_PASSWORD` | Database password (required) |
| `GROQ_API_KEY` | Groq key |
| `GYMFIT_API_KEY` | GymFit API key |
| `AI_PROVIDER` | `Groq` (default) or `Ollama` |

> The compose file sets `ASPNETCORE_ENVIRONMENT=Development` (automatic migrations and Scalar enabled). It is intended for local use and demos.

### Using a local model with Ollama

```bash
docker compose --profile ollama up -d
docker exec gymcoach-ollama ollama pull qwen3:4b-instruct-2507-q4_K_M
```

Set `AI_PROVIDER=Ollama` in `.env` and restart the API with `docker compose up -d api`.

> On CPU, models with mandatory reasoning are far too slow for an agent. The generic `qwen3:4b` tag points to a variant of that kind, which is why the *Instruct* variant is used.

## MCP server

`GymCoach.Mcp` exposes your routines and history to AI clients through the [Model Context Protocol](https://modelcontextprotocol.io/), reusing the application's use cases and repositories.

| Tool | What it does |
|---|---|
| `list_routines` · `get_routine` | Read the saved routines |
| `log_session` | Log a workout session |
| `get_exercise_history` | Set history for an exercise |
| `get_last_exercise_performance` | What you did last time on an exercise |
| `search_exercises` | Search real exercises in the catalog |

It has no authentication: compose only publishes it on your machine.

```bash
docker compose up -d --build
# http://localhost:8081/mcp
```

**VS Code** (`.vscode/mcp.json`):

```json
{
  "servers": {
    "gymcoach": { "type": "http", "url": "http://localhost:8081/mcp" }
  }
}
```

**MCP Inspector:** `npx @modelcontextprotocol/inspector`, *Streamable HTTP* transport and the same URL.

**stdio** (for clients that launch the server as a process; requires PostgreSQL running and migrations applied):

```bash
dotnet publish GymCoach.Mcp -c Release -o publish/mcp
```

```json
{
  "mcpServers": {
    "gymcoach": {
      "command": "dotnet",
      "args": ["/path/to/GymCoach/publish/mcp/GymCoach.Mcp.dll", "--stdio"],
      "env": {
        "ConnectionStrings__Postgres": "Host=localhost;Port=5433;Database=gymcoach;Username=gymcoach;Password=YOUR_PASSWORD",
        "GymFit__ApiKey": "YOUR_KEY"
      }
    }
  }
}
```

## Running locally (API outside a container)

Requires the .NET 10 SDK. Start only the database and set the secrets:

```bash
docker compose up -d postgres redis

dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5433;Database=gymcoach;Username=gymcoach;Password=YOUR_PASSWORD" --project GymCoach.API
dotnet user-secrets set "Groq:ApiKey" "YOUR_KEY" --project GymCoach.API
dotnet user-secrets set "GymFit:ApiKey" "YOUR_KEY" --project GymCoach.API
# Optional: without this line the cache stays in memory only
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379,abortConnect=false" --project GymCoach.API

dotnet run --project GymCoach.API
```

The URL is printed in the console; append `/scalar` to see the documentation.

## Languages

- **Errors** are returned in English or Spanish depending on the `Accept-Language` header. In Scalar, `?culture=es&ui-culture=es` also works.
- The **chat** reply and the routine and day names follow the request language. Exercise names stay in English, as in the catalog.
- Every error includes a stable `code` (for example `invalid_filter`), so a client can decide what to do without depending on the text.

## Tests

```bash
dotnet test
```

The tests do not call external services: they use fake catalogs and language models, and cover domain rules, use cases, the GymFit client (with a simulated HTTP handler) and the filter aliases.

## Repository structure

```
GymCoach.Domain/          business rules
GymCoach.Application/     use cases, agent tools and ports
GymCoach.Infrastructure/  GymFit, PostgreSQL and AI providers
GymCoach.API/             endpoints, localization and error handling
GymCoach.Mcp/             MCP server
GymCoach.Tests/           unit tests
docker-compose.yml        API, MCP, PostgreSQL, Redis and optional Ollama
```

## Roadmap

- [x] Own MCP server to query routines and log sessions from AI clients
- [x] GymFit caching with Redis
- [ ] Authentication and users with Keycloak
- [ ] Web client

## Credits

Exercise data: [GymFit API](https://www.gymfit-api.com/).
