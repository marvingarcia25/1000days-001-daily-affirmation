# Day 001 — Daily Affirmation App

> Part of the [1000 Days Challenge](https://github.com/marvingarcia25) — one app per day, every day.

A simple web app that displays a random motivational quote. Click the button to get a new one — no page reload required.

**Live:** http://day001-daily-affirmation.azurewebsites.net

## What it does

- Serves a dark-themed UI with a quote card at `/`
- Exposes a JSON API at `GET /api/quote` that returns a random quote from a seeded list of 24 quotes
- The "New Quote" button fetches from the API via JavaScript `fetch` and updates the card in place

## Tech

- ASP.NET Core 8 (Razor Pages + Minimal API)
- Plain CSS — no JavaScript framework, no npm
- Deployed to Azure App Service (Linux, F1 free tier)

## Run locally

```bash
dotnet run
```

Then open http://localhost:5110 or https://localhost:7147.

## API

```
GET /api/quote
```

```json
{
  "quote": "Life is either a daring adventure or nothing at all.",
  "author": "Helen Keller"
}
```
