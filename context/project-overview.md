# URL Shortener

## Overview

URL Shortener turns a long web address into a short link. A visitor who
follows the short link goes to the long address. The server stores each
click and pushes it to every open browser over SignalR. The page updates
with no refresh. The project is a C# portfolio piece.

## Goals

1. Store links and each click in Postgres.
2. Show a new click in the browser in under one second.
3. Reject targets that are not web addresses.

## Core User Flow

1. User opens the page and pastes a long address. The alias is optional.
2. The page shows the short link. The user copies it.
3. A visitor follows the short link and goes to the target.
4. Every open browser shows the new click at once.
5. User selects a link to read the clicks per minute and the referrers.
6. User turns a link off. The short link then returns `410`.

## Features

### Links

- Create a link with a random code or an alias.
- List links with click counts. Filter by All, Active, or Off.
- Turn a link off and on.

### Clicks

- Redirect at `/r/{code}`.
- Store the time and the referrer host.
- Show clicks per minute for the last 30 minutes and the last 20 clicks.

### Live updates

- SignalR hub at `/hubs/links`.
- Events: `LinkCreated`, `LinkChanged`, `LinkClicked`.

### Demo mode

- Optional simulator (`Simulator__Enabled=true`). It creates four links
  and clicks them. The page says "Simulator on" when it runs.

## Scope

### In Scope

- ASP.NET Core minimal API, EF Core, Postgres.
- Typed DTOs, typed SignalR hub.
- React + TypeScript page.
- xUnit tests, Docker Compose, README.

### Out of Scope

- Login and rate limits.
- Edit, delete, and expiry of links.
- IP address, location, or device data.

## Success Criteria

1. `dotnet test` passes.
2. `docker compose up` starts the database, API, and web page.
3. A visit to a short link shows in an open browser with no refresh.
4. A target such as `javascript:alert(1)` returns `400`.
