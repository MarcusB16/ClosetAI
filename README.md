# ClosetAI
AI Wardrobe helper

- `mobile/` — Expo / React Native app
- `backend/` — ASP.NET Core API (`Closet.slnx`); `src/` is one project with `Application`, `Domain` and `Infrastructure` folders
- `docs/api-contract.md` — the API contract the backend implements

## Running the backend

### Locally with SQLite (no Docker)

```
cd backend/src
ASPNETCORE_ENVIRONMENT=Development dotnet run --urls http://localhost:5080
```

In Development the database (`closet.db`) is created and seeded from `Infrastructure/Seed/demo-closet.json` on first run. Swagger UI is at http://localhost:5080/swagger and the OpenAPI document at `/openapi/v1.json`. `POST /api/demo/reset` reloads the demo data.

### With Docker (SQL Server)

```
cp .env.example .env
```

Open `.env` and set `MSSQL_SA_PASSWORD` to your own local password. It is blank in the example, and `docker compose` won't start without it. Use at least 8 characters with an uppercase letter, a lowercase letter, a digit and a symbol, and no `;`. Never commit `.env`. Then start the stack:

```
docker compose up --build
```

The API is on http://localhost:5080 (`API_PORT` in `.env`). SQL Server runs as `linux/amd64`, so it is emulated on Apple Silicon.

Any password previously committed to this repo stays in its git history. Treat it as public and don't reuse it anywhere.

#### SQL Server design-time connection string

`dotnet ef` commands that use `SqlServerClosetDbContext` need a connection string. It is read from the `ConnectionStrings__Closet` environment variable first, then from user-secrets. From the repo root, use one of:

```
export ConnectionStrings__Closet="<your local connection string>"
dotnet user-secrets set "ConnectionStrings:Closet" "<your local connection string>" --project backend/src
```

The API reads the same setting when it runs in Development, so while it is set, running locally with SQLite will fail. Before going back to SQLite, `unset ConnectionStrings__Closet` or run `dotnet user-secrets remove "ConnectionStrings:Closet" --project backend/src`.

### On a home server (production)

`docker-compose.prod.yml` runs the API with SQLite for devices on the home network. See [docs/home-server.md](docs/home-server.md).

### Claude

Without an API key the backend uses a deterministic rules stylist and a fake photo tagger. To use Claude (`claude-sonnet-5-5`), provide a key through user-secrets or the environment, never `appsettings.json`:

```
cd backend/src
dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-..."
```

or set `Anthropic__ApiKey` (Docker: `ANTHROPIC_API_KEY` in `.env`).

### Tests

```
cd backend
dotnet test tests/Closet.Tests --settings tests/Closet.Tests/coverage.runsettings --collect:"XPlat Code Coverage"
```
