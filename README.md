# day1_new — Daily Affirmation

Open the page, get a hand-picked line to start the day.

A tiny ASP.NET site where day one of the challenge began. One endpoint, one job: serve a random motivational quote (with its author) from a curated set, and swap it into a dark-themed card without a page reload.

## What it does

- Dark-themed quote card at `/`
- `GET /api/quote` returns a random `{ quote, author }` from a seeded list of 24 quotes
- "New Quote" fetches a fresh one and updates the card in place

## Stack

- ASP.NET Core 8 (Razor Pages + minimal API)
- Plain CSS, vanilla JS — no framework, no npm
- Deployed to Azure App Service (Linux, free tier)

## Running it

```
dotnet run
```

Then open `http://localhost:5110` (or `https://localhost:7147`).

**Live:** http://day001-daily-affirmation.azurewebsites.net

---

Day 1 of building a small thing every day.
