# Day 3 — Reaction Speed Game: Design Spec

**Date:** 2026-05-27  
**Stack:** ASP.NET Core 8 · Razor Pages · Minimal API  
**Visual:** Arcade / CRT (phosphor green on near-black, scanlines, monospace)

---

## Overview

A single-page reaction speed game. A target button appears at a random position after a random delay; the player clicks it as fast as possible. Rounds: 3, 5, or 10 (player picks before starting). False starts trigger a +500ms penalty. A shared server-side leaderboard tracks the best average times across all visitors.

---

## Architecture

**Stack:** ASP.NET Core 8, Razor Pages (one page), Minimal API (2 endpoints), `LeaderboardStore` singleton in-memory service.

**File structure:**

```
day3_ReactionGame/
├── day3_ReactionGame.csproj
├── Program.cs                    # startup + 2 API endpoints + LeaderboardRequest record
├── Models/LeaderboardEntry.cs
├── Services/LeaderboardStore.cs  # singleton store with lock
├── Pages/
│   ├── Index.cshtml              # all UI + inline JS state machine
│   ├── Index.cshtml.cs           # empty OnGet()
│   ├── Shared/_Layout.cshtml     # CRT-themed layout, Share Tech Mono font
│   ├── _ViewImports.cshtml
│   └── _ViewStart.cshtml
├── wwwroot/css/site.css          # CRT aesthetic
└── Tests/
    ├── Tests.csproj
    ├── LeaderboardStoreTests.cs
    └── LeaderboardApiTests.cs
```

The web `.csproj` excludes `Tests/**` via glob to prevent test file compilation in the web project (same pattern as Day 2).

---

## Data Model

```csharp
// Models/LeaderboardEntry.cs
public record LeaderboardEntry(
    string Name,
    double AverageMs,
    int Rounds,
    DateTime PlayedAt
);
```

---

## LeaderboardStore

Singleton. Backed by `List<LeaderboardEntry>` with a private `object _lock`.

**Public API:**
- `GetTop10()` → top 10 entries sorted by `AverageMs` ascending
- `Add(string name, double averageMs, int rounds)` → validates: name non-empty/trimmed/≤30 chars, `averageMs > 0`, `rounds` is 3/5/10; throws `ArgumentException` if any fail. Caps list at 1000 entries by dropping the entry with the highest `AverageMs` when full.

---

## API Contract

| Method | Route | Request Body | Success | Error |
|--------|-------|-------------|---------|-------|
| GET | `/api/leaderboard` | — | `200` array of `{name, averageMs, rounds, playedAt}` | — |
| POST | `/api/leaderboard` | `{name, averageMs, rounds}` | `201` with same shape | `400` if name invalid, averageMs ≤ 0, or rounds not in {3,5,10} |

`averageMs` is computed client-side from round times (including penalties) before POST.

---

## Game Flow (JS State Machine)

States: **idle → countdown → active → roundResult → finished → submitted**

### `idle`
- Displays title, round picker (3 / 5 / 10 toggle buttons), START button, leaderboard table.
- Rule displayed prominently: *"Clicking before the target appears counts as a FALSE START — +500ms added to that round."*

### `countdown`
- Shows "GET READY..." in large type.
- Random delay: 1,000–4,000ms (uniform random, set via `setTimeout`).
- If player clicks during countdown → **false start**: `penaltyApplied = true`, flash `"FALSE START! +500ms PENALTY"` banner in hot pink. Continue to `active` immediately (target still appears).

### `active`
- Target button (glowing green circle, 60px) blinks onto screen at a random safe position:
  - `top`: 15%–75% of viewport height
  - `left`: 10%–80% of viewport width
- `startTime = performance.now()` captured when target appears.
- Player clicks target → `rawMs = performance.now() - startTime`; if `penaltyApplied`, `roundMs = rawMs + 500`, else `roundMs = rawMs`. Store `roundMs`. Transition to `roundResult`.

### `roundResult`
- Shows "ROUND N — Xms" (plus `"+500ms PENALTY APPLIED"` if false start occurred).
- Auto-advance after 1,500ms to next countdown (or `finished` if all rounds done).

### `finished`
- Shows all round times in a table, overall average (displayed as `XXX.Xms`).
- Text input (placeholder: `"ENTER CALLSIGN"`) + `"SUBMIT TO LEADERBOARD"` button.
- Validation: non-empty, ≤30 chars (client-side; server also validates).

### `submitted`
- Leaderboard reloads; new entry highlighted with hot-pink glow for 3 seconds.
- `"PLAY AGAIN"` button returns to `idle`.

---

## Visual Design

| Token | Value | Usage |
|-------|-------|-------|
| `--bg` | `#080808` | Page background |
| `--green` | `#00ff46` | Primary text, borders, target, glow |
| `--pink` | `#ff0090` | False start flash, penalty badge |
| `--dim` | `rgba(0,255,70,0.4)` | Secondary/dim text |
| `--border` | `rgba(0,255,70,0.25)` | Card borders |

**Font:** `Share Tech Mono` (Google Fonts) — used everywhere.

**Scanlines:** Full-page `::before` pseudo-element on `<body>` using `repeating-linear-gradient(0deg, transparent 0px, transparent 2px, rgba(0,0,0,0.15) 2px, rgba(0,0,0,0.15) 4px)`, `pointer-events: none`, z-index above background but below content.

**Container:** Centered terminal window, max-width 620px, `1px solid var(--border)`, `box-shadow: 0 0 40px rgba(0,255,70,0.08)`.

**Glow effect:** `text-shadow: 0 0 10px var(--green)` on key readouts; `box-shadow: 0 0 16px var(--green)` on target button.

**Target button:** Absolutely positioned within a relative game arena div. CSS `@keyframes pulse` scales it 1→1.05→1 on repeat to draw the eye.

**False start banner:** Hot-pink full-width bar (`background: var(--pink)`, black text), slides in from top, auto-dismisses after 1.5s.

---

## Testing Plan

### Unit — `LeaderboardStoreTests.cs`
- `Add_ValidEntry_AppearsInTop10`
- `Add_EmptyName_ThrowsArgumentException`
- `Add_NameTooLong_ThrowsArgumentException`
- `Add_NegativeAverageMs_ThrowsArgumentException`
- `GetTop10_SortedByAverageMsAscending`
- `GetTop10_ReturnsAtMostTen`
- `Add_Over1000Entries_DropsHighestAverageMs`
- `TwoEntries_IndependentSortOrder`

### Integration — `LeaderboardApiTests.cs`
- `GetLeaderboard_EmptyStore_Returns200EmptyArray`
- `PostLeaderboard_ValidPayload_Returns201`
- `PostLeaderboard_EmptyName_Returns400`
- `PostLeaderboard_NullName_Returns400`
- `PostLeaderboard_NegativeAverageMs_Returns400`
- `PostLeaderboard_InvalidRounds_Returns400` (e.g., rounds = 7)
- `PostLeaderboard_ValidPayload_AppearsInGet`
- `PostLeaderboard_NameTooLong_Returns400`

### E2E — Playwright
- Page loads with CRT heading
- Round picker visible (3/5/10)
- Can start game and see countdown
- Target appears after countdown
- Click target advances to round result
- After all rounds, submit form visible
- Submit adds to leaderboard

---

## Deployment

Same CI/CD pattern as Day 2: GitHub Actions → `azure/login@v2` (AZURE_CREDENTIALS) → `azure/webapps-deploy@v3`. App Service name: `day003-reaction-game` (F1, Linux, australiaeast, DOTNETCORE:8.0).
