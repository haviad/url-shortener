# Architecture Context

## Stack

| Layer    | Technology                        | Role                       |
| -------- | --------------------------------- | -------------------------- |
| API      | ASP.NET Core 10 minimal API       | HTTP endpoints, redirect   |
| Realtime | SignalR (typed hub)               | Push links and clicks      |
| Data     | EF Core 10 + Npgsql + Postgres 17 | Links and clicks           |
| Tests    | xUnit, EF InMemory                | Unit tests, API tests      |
| Frontend | React 19 + TypeScript + Vite      | Live page                  |
| Delivery | Docker Compose, nginx             | db, api, web               |

## System Boundaries

- `backend/src/UrlShortener.Api/Domain`: `ShortLink`, `Click`, and their
  validation. No EF or ASP.NET types.
- `.../Data`: `AppDbContext`, migrations.
- `.../Dtos`: records for requests, responses, and hub messages.
- `.../Services`: `LinkService`, `ILinkNotifier`.
- `.../Hubs`: `LinkHub`, `ILinkClient`, `SignalRLinkNotifier`.
- `.../Endpoints`: minimal API route mapping.
- `.../Simulator`: optional background service for demo data.
- `backend/tests/UrlShortener.Tests`: xUnit tests.
- `frontend/`: React app.

## Data Flow

1. An endpoint calls `LinkService`.
2. `LinkService` applies the domain rule and saves.
3. After the save succeeds, `LinkService` calls `ILinkNotifier`.
4. `SignalRLinkNotifier` sends the event to all clients.
5. The browser merges the event into its link list.

## Storage Model

- **Postgres**: `links` and `clicks` (one-to-many). `links.Code` has a
  unique index. `clicks` is append-only.

## Auth and Access Model

- No auth. One trusted network. nginx (and the Vite proxy) serve the page
  and the API from one origin, so no CORS is needed.

## Invariants

1. A target is always an `http` or `https` address.
2. A click count is the number of click rows. No counter column exists.
3. The notifier runs after a successful save, never before.
4. A link that is off records no clicks.
5. `Domain` has no reference to EF Core, ASP.NET, or SignalR.
6. Hub and API send DTOs, never entities.
