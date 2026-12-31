# GymCoach 🏋️

**Español** | [English](README.en.md)

[![CI](https://github.com/iliana212/GymCoach/actions/workflows/ci.yml/badge.svg)](https://github.com/iliana212/GymCoach/actions/workflows/ci.yml) ![.NET](https://img.shields.io/badge/.NET-10-512BD4) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1) ![Docker](https://img.shields.io/badge/Docker-Compose-2496ED)

API en **.NET 10** con **Clean Architecture** que combina un catálogo real de ejercicios ([GymFit API](https://www.gymfit-api.com/)) con un **agente de IA**: conversa como entrenador personal, genera rutinas semanales validadas y registra tu historial de entrenamiento.

> Proyecto de portafolio en desarrollo. Los datos de ejercicios provienen de GymFit API (plan gratuito, solo uso no comercial).

## ¿Qué hace?

- **Agente entrenador (chat):** un modelo de lenguaje con herramientas para buscar ejercicios, consultar alternativas (más fáciles, más difíciles o equivalentes) y calcular el gasto calórico diario (TDEE).
- **Generador de rutinas:** crea una rutina semanal según objetivo, días por semana, nivel y equipo disponible. El modelo solo elige y organiza: **nunca inventa ejercicios**.
- **Sesiones e historial:** registra series reales (repeticiones o duración, y peso) y consulta el historial por ejercicio.
- **API bilingüe:** mensajes de error en español e inglés según la petición, y filtros que aceptan valores en español (`mancuernas`, `principiante`, `pecho`).
- **Proveedor de IA intercambiable:** Groq, Ollama (local) o cualquier servicio compatible con OpenAI, cambiando solo la configuración.

## Arquitectura

Clean Architecture, con carpetas organizadas por funcionalidad dentro de cada capa.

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

| Capa | Responsabilidad |
|---|---|
| `GymCoach.Domain` | Reglas de negocio puras: validación de rutinas y sesiones, cálculo de TDEE, vocabulario de filtros |
| `GymCoach.Application` | Casos de uso, herramientas y prompts del agente, y los puertos (`IExerciseCatalog`, `IRoutineRepository`, `ISessionRepository`, `IChatClient`) |
| `GymCoach.Infrastructure` | Adaptadores: cliente HTTP de GymFit con caché, EF Core con PostgreSQL y clientes de IA |
| `GymCoach.API` | Endpoints (Minimal APIs), localización y manejo global de errores |

### Decisiones de diseño

- **El modelo no inventa ejercicios.** El código reúne ejercicios reales del catálogo, el modelo elige y organiza, y el código valida el resultado (slugs permitidos y reglas de dominio) con un reintento si falla.
- **Errores con código, no con texto.** Las excepciones llevan un código estable; la API los traduce a `ProblemDetails` en el idioma de la petición mediante archivos `.resx`.
- **Contrato en inglés, mensajes localizados.** Los nombres y valores de parámetros son únicos; lo que lee una persona se traduce. Los prompts y descripciones de herramientas, que lee el modelo, están en inglés.
- **Persistencia a la medida.** Las rutinas se guardan como documento (`jsonb`); las sesiones y series usan tablas relacionales, porque el historial por ejercicio es una consulta relacional.
- **Caché en dos niveles.** Las respuestas de GymFit se guardan en memoria (30 min) y en Redis (6 h) con `HybridCache`: ahorra cuota, se comparte entre la API y el servidor MCP y sobrevive a reinicios. Si Redis no responde, la aplicación sigue funcionando.
- **Identidad delegada.** La API no guarda contraseñas ni emite tokens: valida el JWT de Keycloak y filtra los datos por el `sub`. Iniciar sesión con Google es configuración de Keycloak, no código.
- **Límite de peticiones por persona.** Cada usuario (el `sub` del token) tiene un contador propio: 120 peticiones por minuto en general y 10 por minuto en los endpoints que llaman al modelo (`/api/coach/chat`, `/api/routines/generate`), que protege la cuota de Groq y de GymFit. Al pasarse responde `429` con `Retry-After`; los valores se cambian en `RateLimiting`.
- **IA como detalle de infraestructura.** La aplicación depende de la abstracción `IChatClient` (Microsoft.Extensions.AI), no de un proveedor.

## Tecnologías

.NET 10 · ASP.NET Core Minimal APIs · Entity Framework Core + Npgsql · PostgreSQL (`jsonb`) · Redis + HybridCache · Keycloak (OpenID Connect / JWT) · Microsoft.Extensions.AI · Groq / Ollama · Scalar (OpenAPI) · xUnit · Docker y Docker Compose

## Endpoints principales

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/exercises/search` | Busca ejercicios (`query`, `equipment`, `difficulty`, `muscleGroup`, `limit`) |
| `GET` | `/api/exercises/{idOrSlug}` | Detalle de un ejercicio con alternativas y versiones más fáciles o difíciles |
| `POST` | `/api/coach/chat` | Conversa con el agente; devuelve la respuesta y las herramientas que usó |
| `POST` | `/api/routines/generate` | Genera y guarda una rutina semanal |
| `GET` | `/api/routines` · `/api/routines/{id}` | Lista o consulta rutinas guardadas |
| `POST` | `/api/sessions` | Registra una sesión de entrenamiento |
| `GET` | `/api/sessions` · `/api/sessions/{id}` | Lista o consulta sesiones |
| `GET` | `/api/exercises/history/{slug}` | Historial de series de un ejercicio |
| `GET` | `/health` · `/health/ready` | Estado del proceso y de la conexión a PostgreSQL (sin sesión) |

La documentación interactiva está en `/scalar`.

### Ejemplos

Generar una rutina:

```json
POST /api/routines/generate
{
  "goal": "Hypertrophy",
  "daysPerWeek": 3,
  "level": "Beginner",
  "equipment": ["Dumbbell", "Bodyweight"]
}
```

`goal` acepta `Strength`, `Hypertrophy`, `FatLoss` y `GeneralFitness`. Los filtros también aceptan español: `"level": "principiante"`, `"equipment": ["mancuernas", "peso corporal"]`.

Registrar una sesión:

```json
POST /api/sessions
{
  "routineId": "ID_DE_UNA_RUTINA",
  "dayNumber": 1,
  "notes": "Me sentí bien",
  "sets": [
    { "exerciseSlug": "goblet-squat-dumbbell", "setNumber": 1, "reps": 10, "weightKg": 12.5 },
    { "exerciseSlug": "plank", "setNumber": 1, "durationSeconds": 45 }
  ]
}
```

## Inicio rápido con Docker

Requisitos: [Docker](https://www.docker.com/) y claves de [GymFit API](https://www.gymfit-api.com/) y de [Groq](https://console.groq.com/) (ambas tienen plan gratuito sin tarjeta; revisa sus límites vigentes).

```bash
git clone https://github.com/iliana212/GymCoach.git
cd GymCoach
cp .env.example .env     # en Windows: copy .env.example .env
```

Edita `.env` con tus valores y arranca todo:

```bash
docker compose up -d --build
```

Abre **http://localhost:8080/scalar**. Se levantan la API, PostgreSQL, Redis y Keycloak, y las migraciones se aplican al iniciar.

| Variable | Descripción |
|---|---|
| `POSTGRES_PASSWORD` | Contraseña de la base de datos (obligatoria) |
| `GROQ_API_KEY` | Clave de Groq |
| `GYMFIT_API_KEY` | Clave de GymFit API |
| `AI_PROVIDER` | `Groq` (predeterminado) u `Ollama` |
| `KEYCLOAK_USER` · `KEYCLOAK_PASSWD` | Administrador de Keycloak (obligatorias) |

> El compose usa `ASPNETCORE_ENVIRONMENT=Development` (migraciones automáticas y Scalar activos). Está pensado para uso local y de demostración.

### Usar un modelo local con Ollama

```bash
docker compose --profile ollama up -d
docker exec gymcoach-ollama ollama pull qwen3:4b-instruct-2507-q4_K_M
```

Pon `AI_PROVIDER=Ollama` en `.env` y reinicia la API con `docker compose up -d api`.

> En CPU, los modelos con razonamiento obligatorio son muy lentos para un agente. La etiqueta genérica `qwen3:4b` apunta a una variante de este tipo; por eso se usa la variante *Instruct*.

## Autenticación (Keycloak)

Los tokens los emite **Keycloak** (realm `gymcoach`, importado de `keycloak/realm-gymcoach.json`); la API solo los valida. Todos los endpoints exigen sesión y **cada persona ve únicamente sus rutinas y sesiones** (se guardan con el `sub` del token como `UserId`; la rutina de otra persona responde `404`).

Usuarios de demostración, solo para desarrollo: `demo` y `demo2`, contraseña `Demo123!`. Administración de Keycloak: http://localhost:8180.

```bash
TOKEN=$(curl -s -X POST http://localhost:8180/realms/gymcoach/protocol/openid-connect/token \
  -d client_id=gymcoach-api -d grant_type=password -d username=demo -d 'password=Demo123!' | jq -r .access_token)

curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/routines
```

En Scalar agrega la cabecera `Authorization: Bearer <token>`. Sin token la API responde `401`. El token del realm de desarrollo dura una hora.

### Iniciar sesión con Google (opcional)

Keycloak actúa como intermediario: la API no cambia, solo ve tokens de Keycloak.

1. En [Google Cloud Console](https://console.cloud.google.com/) crea un *OAuth client ID* de tipo *Web application* con la URI de redirección `http://localhost:8180/realms/gymcoach/broker/google/endpoint` (mientras la pantalla de consentimiento esté en modo *Testing*, agrega tu cuenta como usuario de prueba).
2. En la consola de Keycloak: realm `gymcoach` → *Identity providers* → *Google*, y pega el *Client ID* y el *Client secret*.
3. La página de inicio de sesión mostrará el botón de Google. El `sub` del token sigue siendo el del usuario de Keycloak.

> El secreto de Google **no** va al repositorio: la exportación del realm lo enmascara, así que esta configuración se hace a mano en cada entorno.

### Datos creados antes de la autenticación

Las filas anteriores quedan con `UserId` vacío y nadie las ve. Para reclamarlas: `UPDATE routines SET "UserId" = '<tu sub>' WHERE "UserId" = '00000000-0000-0000-0000-000000000000';` (igual en `workout_sessions`), o reinicia la base con `docker compose down -v`.

## Servidor MCP

`GymCoach.MCP` expone tus rutinas y tu historial a clientes de IA mediante [Model Context Protocol](https://modelcontextprotocol.io/), reutilizando los casos de uso y repositorios de la aplicación.

| Herramienta | Qué hace |
|---|---|
| `list_routines` · `get_routine` | Consulta las rutinas guardadas |
| `log_session` | Registra una sesión de entrenamiento |
| `get_exercise_history` | Historial de series de un ejercicio |
| `get_last_exercise_performance` | Lo que hiciste la última vez en un ejercicio |
| `search_exercises` | Busca ejercicios reales del catálogo |

Por HTTP exige el mismo token de Keycloak que la API (y cada persona ve solo sus datos). Publica `/.well-known/oauth-protected-resource` para los clientes MCP que sepan iniciar el flujo OAuth; los demás usan la cabecera `Authorization: Bearer`.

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
    { "type": "promptString", "id": "gymcoach-token", "description": "Token de acceso de GymCoach", "password": true }
  ]
}
```

**MCP Inspector:** `npx @modelcontextprotocol/inspector`, transporte *Streamable HTTP*, la misma URL y el token en la autenticación (*Bearer*).

**stdio** (para clientes que lanzan el servidor como proceso; requiere PostgreSQL levantado y las migraciones aplicadas):

```bash
dotnet publish GymCoach.MCP -c Release -o publish/mcp
```

```json
{
  "mcpServers": {
    "gymcoach": {
      "command": "dotnet",
      "args": ["/ruta/a/GymCoach/publish/mcp/GymCoach.MCP.dll", "--stdio"],
      "env": {
        "ConnectionStrings__Postgres": "Host=localhost;Port=5433;Database=gymcoach;Username=gymcoach;Password=TU_PASSWORD",
        "GymFit__ApiKey": "TU_KEY",
        "GymCoach__UserId": "ID_DE_TU_USUARIO_EN_KEYCLOAK"
      }
    }
  }
}
```

En stdio no hay token: el servidor trabaja con el usuario de `GymCoach__UserId` (consola de Keycloak → *Users* → *ID*).

## Ejecución local (sin contenedor para la API)

Requiere el SDK de .NET 10. Levanta solo la base de datos y configura los secretos:

```bash
docker compose up -d postgres redis keycloak

dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5433;Database=gymcoach;Username=gymcoach;Password=TU_PASSWORD" --project GymCoach.API
dotnet user-secrets set "Groq:ApiKey" "TU_KEY" --project GymCoach.API
dotnet user-secrets set "GymFit:ApiKey" "TU_KEY" --project GymCoach.API
# Opcional: sin esta línea la caché queda solo en memoria
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379,abortConnect=false" --project GymCoach.API

dotnet run --project GymCoach.API
```

La URL aparece en la consola; agrega `/scalar` para ver la documentación.

Las migraciones se aplican solas al iniciar en `Development`; en otros entornos activa `Database:MigrateOnStartup=true` (el compose ya lo hace).

## Idiomas

- Los **errores** se devuelven en inglés o español según el encabezado `Accept-Language`. Para probar en Scalar también sirve `?culture=es&ui-culture=es`.
- La respuesta del **chat** y los nombres de rutinas y días siguen el idioma de la petición. Los nombres de ejercicios se mantienen en inglés, como en el catálogo.
- Todo error incluye un `code` estable (por ejemplo `invalid_filter`) para que un cliente decida qué hacer sin depender del texto.

## Pruebas

```bash
dotnet test
```

Las pruebas no llaman a servicios externos: usan catálogos y modelos de lenguaje falsos, y cubren reglas de dominio, casos de uso, el cliente de GymFit (con un manejador HTTP simulado), los alias de filtros, el aislamiento entre usuarios y la configuración (realm de Keycloak, compose y mayúsculas y minúsculas de las rutas, que Linux sí distingue).

**Integración continua.** GitHub Actions compila y ejecuta las pruebas en cada push y pull request, y además levanta todo el stack con Docker Compose y ejecuta `scripts/smoke-test.sh`: salud de la API y del MCP, rechazo sin token, token de Keycloak aceptado entre contenedores y aislamiento de datos entre dos usuarios. Puedes correrlo en local con el stack arriba: `bash scripts/smoke-test.sh` (requiere `curl` y `jq`).

## Estructura del repositorio

```
GymCoach.Domain/          reglas de negocio
GymCoach.Application/     casos de uso, herramientas del agente y puertos
GymCoach.Infrastructure/  GymFit, PostgreSQL y proveedores de IA
GymCoach.API/             endpoints, localización y manejo de errores
GymCoach.MCP/             servidor MCP
keycloak/                 realm que se importa al arrancar
GymCoach.Tests/           pruebas unitarias
scripts/                  prueba de humo del stack (la usa el CI)
.github/                  CI
docker-compose.yml        API, MCP, PostgreSQL, Redis, Keycloak y Ollama opcional
```

## Capturas

| Scalar — documentación de la API | Health Check |
|---|---|
| ![Scalar](docs/screenshots/scalar.png) | ![HealthCheck](docs/screenshots/healthcheck.png) |

| Coach - IA Chat | Creador de Rutinas |
|---|---|
| ![Coach](docs/screenshots/chat-AI.png) | ![Routines](docs/screenshots/routines.png) |

| MCP Inspector | MCP Tools |
|---|---|
| ![Inspector](docs/screenshots/mcp-inspector.png) | ![Tools](docs/screenshots/mcp-tools.png) |

## Hoja de ruta

- [x] Servidor MCP propio para consultar rutinas y registrar sesiones desde clientes de IA
- [x] Caché de GymFit con Redis
- [x] Autenticación y usuarios con Keycloak
- [ ] Cliente web

## Créditos

Datos de ejercicios: [GymFit API](https://www.gymfit-api.com/).
