# AI Workflow Rules

## Approach

Build in small units. Each unit works end to end before the next
one starts. Use the context files as the spec. Do not invent behavior
that the files do not define.

## Scoping Rules

- Work on one unit at a time.
- Prefer small, verifiable changes.
- Do not mix backend and frontend work in one step.

## Units, in order

1. Domain (entities, validation) and tests.
2. Data (`AppDbContext`, first migration).
3. `LinkService`, DTOs, notifier interface, and tests.
4. Endpoints, hub, and API tests.
5. Simulator.
6. Frontend.
7. Dockerfiles, Compose, README.

## Handling Missing Requirements

- Do not invent product behavior.
- Add an open question to `progress-tracker.md` before continuing.

## Protected Files

- `Migrations/*` — generated. Change them only by a new migration.

## Keeping Docs in Sync

Update the context files when architecture, scope, or standards
change.

## Before Moving to the Next Unit

1. The unit works end to end.
2. No invariant in `architecture.md` is broken.
3. `dotnet build` and `dotnet test` pass.
4. `progress-tracker.md` is current.
5. For UI units: the antislop Delivery Gate passes.
6. Never commit or push. Write the commit message only.
