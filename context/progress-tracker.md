# Progress Tracker

## Current Phase

Complete. Waiting for the human to commit and push.

## Current Goal

None.

## Completed

- 2026-12-12: the project changed from a lab run monitor to a URL
  shortener. The stack and the engineering rules stayed.
- Domain, data (EF migration `Initial`), `LinkService`, endpoints, typed
  hub, simulator. 37 xUnit tests pass.
- Frontend: link list with filters, detail panel with a clicks-per-minute
  chart, new-link form, theme toggle, loading/empty/error states.
- Dockerfiles, `docker-compose.yml`, nginx route for `/r/`.

## In Progress

- None.

## Next Up

- Run the Docker Compose stack. It did not run after the change.
- Optional: rate limit on link creation, link expiry and delete.

## Open Questions

- The GitHub repository name is still `live-run-monitor`.

## Architecture Decisions

- Clicks are rows and the count is a query, so concurrent visits are safe.
- `302` with `no-store`, so each visit reaches the server.
- Short links use the `/r/` prefix, so they cannot collide with page routes.
- Only the referrer host is stored.

## Session Notes

- Never commit or push. Write the message for the human.
- Suggested commit message: `feat: URL shortener with ASP.NET Core, SignalR, EF Core, and React`
