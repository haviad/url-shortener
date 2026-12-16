# Code Standards

## General

- Keep each class small and single-purpose.
- Fix root causes. Do not add workarounds.
- Use the framework first. Add a package only when needed.

## C# language

- Nullable reference types and implicit usings are on.
- Use `record` for DTOs.
- Use `async` all the way. Pass `CancellationToken` to I/O calls.
- Do not return EF entities from endpoints or hubs.
- Name tests `Method_Condition_Result`.

## TypeScript

- Strict mode is on.
- Do not use `any`. Use explicit interfaces.
- Check the shape of data from the network before use.

## Styling

- Use CSS custom properties from `ui-context.md`. No hex values in
  component rules.
- Plain CSS in `src/styles.css`.

## API

- Validate input before any logic.
- Return `ProblemDetails` for errors (`400`, `404`, `409`, `410`).
- Return the DTO after a change, so the client needs no second call.

## Data and Storage

- Schema changes go through EF migrations (local tool `dotnet-ef`).
- The API applies migrations at start when `Database__MigrateOnStart`
  is `true`.

## File Organization

- `backend/src/UrlShortener.Api/` — API project, folders by role.
- `backend/tests/UrlShortener.Tests/` — tests.
- `frontend/src/` — React source. One component per file.
