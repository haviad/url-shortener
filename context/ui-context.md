# UI Context

This file is the design direction (antislop R-37).

Design Read: One-screen tool for people who share links and watch clicks.

## Theme

The look follows sentry.io, because the owner asked for it. The values
come from the Sentry style sheets, fetched on 2026-12-11. Do not copy
Sentry logos, mascots, or the Sentry display font.

- Light mode: pale navy paper with dark product frames.
- Dark mode: the product palette on the whole page.
- Frames: 2px border, 12px radius, solid offset shadow.
- Buttons: solid lower edge. The button moves down when pressed.

The toggle saves the choice in `localStorage`. The first load follows
the system setting.

Screen job: "shorten an address, then see who clicks it".

Signature: a clicks-per-minute bar chart, like an event graph. One
series, one color, bars on a shared baseline.

## Colors

All colors are tokens in `tokens.css`. The `.frame` class applies the
dark palette in both modes.

| Role                 | Token             |
| -------------------- | ----------------- |
| Primary action       | `--color-accent`  |
| Active link          | `--color-lime`    |
| Simulator notice     | `--color-yellow`  |
| Frame shadow         | `--color-edge`    |

## Typography

| Role               | Font          | Variable         |
| ------------------ | ------------- | ---------------- |
| Headings and text  | Rubik         | `--font-body`    |
| Machine data       | IBM Plex Mono | `--font-mono`    |

The weights are 400, 600, and 800. The fonts load from `@fontsource`
packages.

## Files

- `tokens.css`: colors, fonts, spacing, radius.
- `base.css`: base rules, frames, buttons, inputs, tags.
- `styles.css`: rules for this screen only.

Ask My Docs, URL Shortener, and Uptime Pinger share `base.css` and
`tokens.css`. Change all three together. Only `--hue` in `tokens.css`
is different. It sets the surface colour of each app:

| App           | `--hue` | Surface |
| ------------- | ------- | ------- |
| Ask My Docs   | 296     | violet  |
| Uptime Pinger | 160     | green   |
| URL Shortener | 250     | navy    |

## Layout

- Dark top bar with the name, simulator notice, connection state, and
  theme toggle.
- A headline gives the number of clicks and links.
- Above 60rem: link list on the left, link detail on the right. The
  detail stays in view while the list scrolls.
- Newest links come first. Clicks do not reorder the list.

## States

- Empty list: "No links yet. Shorten an address above."
- No selection: "Pick a link to see who is clicking it."
- Loading: "Loading links…"
- Error: message with a Retry button.

## Icons

None. Text labels only.

## Motion

A new click fades the count in. It stops under `prefers-reduced-motion`.
