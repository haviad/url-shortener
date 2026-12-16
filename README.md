# URL Shortener

Shorten a web address, share the short link, and watch the clicks arrive.
The server saves each click and pushes it to all open browsers with
SignalR. The page updates with no refresh.

The backend is ASP.NET Core 10 (minimal API), EF Core, and Postgres. The
frontend is React and TypeScript.

## The problem

Long addresses are hard to share, and you cannot see who follows them. A
page that polls for new clicks is slow and wastes requests. The server
knows each click when it saves it, so it tells the browsers at that moment.

## Architecture

```text
visitor ── GET /r/{code} ─────────────▶ minimal API endpoints
React ──── POST /api/links ───────────▶          │
  ▲                                              ▼
  │                                         LinkService
  │                               1. domain rule (ShortLink, Click)
  │                               2. SaveChanges ──▶ Postgres
  │                               3. only then: ILinkNotifier
  │                                              │
  └──── SignalR hub /hubs/links ◀── SignalRLinkNotifier
        LinkCreated, LinkChanged, LinkClicked
```

| Folder (`backend/src/UrlShortener.Api`) | Job                                              |
| --------------------------------------- | ------------------------------------------------ |
| `Domain/`                               | `ShortLink`, `Click`, validation. No framework.  |
| `Data/`                                 | `AppDbContext`, migrations.                      |
| `Services/`                             | `LinkService`, `ILinkNotifier`.                  |
| `Dtos/`                                 | Records for requests, responses, hub messages.   |
| `Endpoints/`                            | Routes and the error-to-ProblemDetails handler.  |
| `Hubs/`                                 | Typed hub (`ILinkClient`) and the notifier.      |
| `Simulator/`                            | Optional demo data generator.                    |

Design rules:

- A target must start with `http://` or `https://`. This blocks
  `javascript:` addresses.
- Each click is one row. The click count is a count of rows, so two visits
  at the same time cannot overwrite each other.
- The redirect is `302` with `Cache-Control: no-store`. A browser cannot
  cache it and hide later clicks.
- A unique index protects the alias. A second request for the same alias
  gets `409`.
- A click keeps the time and the host of the referrer. It keeps no IP
  address and no user agent.
- The notifier runs after the save. A test checks this order.
- The API sends DTO records, never entities. The hub is typed.
- The browser loads the list over HTTP, then listens to the hub. After
  each reconnect it loads the list again.

## Run it

With Docker (needs Docker with Compose):

```bash
docker compose up --build
```

Open <http://localhost:8080>. The stack has three containers: Postgres,
the API, and nginx. nginx serves the React build and sends `/api`, `/r`,
and `/hubs` to the API.

By default Compose starts the simulator, so the page has live data at once.
The page shows a "Simulator on" notice. To start empty:

```bash
SIMULATOR=false docker compose up --build
```

The database password in `docker-compose.yml` is for local demos. Change it
before any real use.

Without Docker (.NET 10 SDK, Node 24, pnpm, a Postgres server):

```bash
createdb urlshortener
cd backend/src/UrlShortener.Api
ConnectionStrings__Default="Host=localhost;Database=urlshortener;Username=$USER" \
  Simulator__Enabled=true dotnet run --urls http://localhost:5080
# in another terminal
cd frontend && pnpm install && pnpm dev
```

Open <http://localhost:5173>. Vite sends `/api`, `/r`, and `/hubs` to port
5080.

### Settings

| Setting                      | Default | Meaning                                  |
| ---------------------------- | ------- | ---------------------------------------- |
| `ConnectionStrings__Default` | local   | Postgres connection string.              |
| `Database__MigrateOnStart`   | `true`  | Apply EF migrations when the API starts. |
| `Simulator__Enabled`         | `false` | Create demo links and click them.        |

### API

| Method and path                | Result                                         |
| ------------------------------ | ---------------------------------------------- |
| `GET /r/{code}`                | `302` to the target. `410` if the link is off. |
| `GET /api/links`               | Newest 200 links with click counts.            |
| `GET /api/links/{id}`          | Link, clicks per minute, last 20 clicks.       |
| `POST /api/links`              | Body `{"url":"…","alias":null}`. `201`.        |
| `POST /api/links/{id}/enabled` | Body `{"enabled":false}`. `200`.               |
| `GET /api/info`                | `{"simulator":false}`.                         |
| `/hubs/links`                  | SignalR events.                                |

Errors are `application/problem+json`: `400` for bad input, `404` for an
unknown link, `409` for a taken alias, `410` for a link that is off.

## Tests

```bash
cd backend && dotnet test
```

37 xUnit tests:

- Domain: aliases, random codes, target validation, referrer host.
- Service (EF Core in-memory): save then notify order, nothing saved on a
  rejected request, clicks per minute, list counts.
- API (the real app through `WebApplicationFactory`): redirect, status
  codes, problem documents, and a real SignalR client.

The tests use the EF Core in-memory provider, not Postgres. It does not
check SQL, migrations, or the unique index. Starting the app on Postgres
covers that.

## Limits

- No login and no rate limit. Anyone who can reach it can create links.
  Run it on a trusted network.
- No edit, delete, or expiry for links.
- The list shows the newest 200 links.
- On a fresh database the API logs one failed query. EF Core probes the
  migration history table before it creates it. The log line is harmless.
