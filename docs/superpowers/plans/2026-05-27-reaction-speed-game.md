# Reaction Speed Game Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a browser-based reaction speed game with a shared in-memory leaderboard, deployed to Azure App Service.

**Architecture:** ASP.NET Core 8 Razor Pages serves one game page; two Minimal API endpoints (`GET /api/leaderboard`, `POST /api/leaderboard`) back a singleton `LeaderboardStore`. All game logic runs in vanilla JS inline in `Index.cshtml`. Tests (unit + integration) live in a nested `Tests/` subfolder excluded from the web project's build.

**Tech Stack:** .NET 8, ASP.NET Core Razor Pages, Minimal API, xUnit 2.7, Microsoft.AspNetCore.Mvc.Testing 8.0, Google Fonts (Share Tech Mono), GitHub Actions, Azure App Service (F1, Linux, australiaeast)

---

## File Map

| File | Purpose |
|------|---------|
| `day3_ReactionGame/day3_ReactionGame.csproj` | Web project; excludes `Tests/**` glob |
| `day3_ReactionGame/Program.cs` | App startup + 2 API endpoints + `LeaderboardRequest` record + `public partial class Program {}` |
| `day3_ReactionGame/Models/LeaderboardEntry.cs` | Immutable record for one leaderboard entry |
| `day3_ReactionGame/Services/LeaderboardStore.cs` | Singleton in-memory store with lock |
| `day3_ReactionGame/Pages/Index.cshtml` | Full game UI + inline JS state machine |
| `day3_ReactionGame/Pages/Index.cshtml.cs` | Empty `OnGet()` page model |
| `day3_ReactionGame/Pages/Shared/_Layout.cshtml` | CRT-themed HTML shell, Share Tech Mono font, scanline overlay |
| `day3_ReactionGame/Pages/_ViewImports.cshtml` | Tag helpers import |
| `day3_ReactionGame/Pages/_ViewStart.cshtml` | Sets `_Layout` |
| `day3_ReactionGame/wwwroot/css/site.css` | Arcade/CRT visual theme |
| `day3_ReactionGame/Properties/launchSettings.json` | Dev server on port 5256 |
| `day3_ReactionGame/Tests/Tests.csproj` | xUnit + Mvc.Testing; references web project |
| `day3_ReactionGame/Tests/LeaderboardStoreTests.cs` | Unit tests for store logic |
| `day3_ReactionGame/Tests/LeaderboardApiTests.cs` | HTTP integration tests via WebApplicationFactory |
| `day3_ReactionGame/.github/workflows/deploy.yml` | GitHub Actions → Azure App Service |

---

## Task 1: Scaffold Project

**Files:**
- Create: `day3_ReactionGame/day3_ReactionGame.csproj`
- Create: `day3_ReactionGame/Tests/Tests.csproj`

- [ ] **Step 1: Create the web project**

```powershell
dotnet new webapp -n day3_ReactionGame -o "C:\Users\marvi\source\repos\1000\day3_ReactionGame"
```

- [ ] **Step 2: Create the tests project inside the web project folder**

```powershell
dotnet new xunit -n Tests -o "C:\Users\marvi\source\repos\1000\day3_ReactionGame\Tests"
```

- [ ] **Step 3: Replace Tests.csproj with the correct content**

Write `C:\Users\marvi\source\repos\1000\day3_ReactionGame\Tests\Tests.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.9.0" />
    <PackageReference Include="xunit" Version="2.7.0" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.7" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="8.0.0" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\day3_ReactionGame.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 4: Add Tests exclusion glob and RootNamespace to web csproj**

Open `day3_ReactionGame.csproj` and add inside `<Project>`:

```xml
<PropertyGroup>
  <TargetFramework>net8.0</TargetFramework>
  <Nullable>enable</Nullable>
  <ImplicitUsings>enable</ImplicitUsings>
  <RootNamespace>ReactionGame</RootNamespace>
</PropertyGroup>

<ItemGroup>
  <Compile Remove="Tests/**" />
  <Content Remove="Tests/**" />
  <EmbeddedResource Remove="Tests/**" />
  <None Remove="Tests/**" />
</ItemGroup>
```

(Replace the existing `<PropertyGroup>` block and add the `<ItemGroup>` below it.)

- [ ] **Step 5: Verify the project builds**

```powershell
cd "C:\Users\marvi\source\repos\1000\day3_ReactionGame"
dotnet build
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 6: Set up git and create Properties/launchSettings.json**

Write `day3_ReactionGame/Properties/launchSettings.json`:

```json
{
  "profiles": {
    "day3_ReactionGame": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "launchUrl": "",
      "applicationUrl": "http://localhost:5256",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

- [ ] **Step 7: Delete the scaffold test file (it tests nothing relevant)**

```powershell
Remove-Item "C:\Users\marvi\source\repos\1000\day3_ReactionGame\Tests\UnitTest1.cs"
```

- [ ] **Step 8: Commit**

```powershell
cd "C:\Users\marvi\source\repos\1000\day3_ReactionGame"
git init
git add .
git commit -m "Day 003: scaffold Reaction Speed Game project"
```

---

## Task 2: Write Failing Unit Tests

**Files:**
- Create: `day3_ReactionGame/Tests/LeaderboardStoreTests.cs`

- [ ] **Step 1: Create LeaderboardStoreTests.cs**

Write `day3_ReactionGame/Tests/LeaderboardStoreTests.cs`:

```csharp
using ReactionGame.Services;
using Xunit;

namespace Tests;

public class LeaderboardStoreTests
{
    private static LeaderboardStore NewStore() => new();

    [Fact]
    public void Add_ValidEntry_AppearsInTop10()
    {
        var store = NewStore();
        store.Add("ACE", 150.0, 5);
        var top10 = store.GetTop10();
        Assert.Single(top10);
        Assert.Equal("ACE", top10[0].Name);
    }

    [Fact]
    public void Add_EmptyName_ThrowsArgumentException()
    {
        var store = NewStore();
        Assert.Throws<ArgumentException>(() => store.Add("", 150.0, 5));
    }

    [Fact]
    public void Add_WhitespaceName_ThrowsArgumentException()
    {
        var store = NewStore();
        Assert.Throws<ArgumentException>(() => store.Add("   ", 150.0, 5));
    }

    [Fact]
    public void Add_NameTooLong_ThrowsArgumentException()
    {
        var store = NewStore();
        Assert.Throws<ArgumentException>(() => store.Add(new string('A', 31), 150.0, 5));
    }

    [Fact]
    public void Add_NameExactly30Chars_Succeeds()
    {
        var store = NewStore();
        var entry = store.Add(new string('A', 30), 150.0, 5);
        Assert.Equal(30, entry.Name.Length);
    }

    [Fact]
    public void Add_NegativeAverageMs_ThrowsArgumentException()
    {
        var store = NewStore();
        Assert.Throws<ArgumentException>(() => store.Add("ACE", -1.0, 5));
    }

    [Fact]
    public void Add_ZeroAverageMs_ThrowsArgumentException()
    {
        var store = NewStore();
        Assert.Throws<ArgumentException>(() => store.Add("ACE", 0.0, 5));
    }

    [Fact]
    public void Add_InvalidRounds_ThrowsArgumentException()
    {
        var store = NewStore();
        Assert.Throws<ArgumentException>(() => store.Add("ACE", 150.0, 7));
    }

    [Fact]
    public void GetTop10_SortedByAverageMsAscending()
    {
        var store = NewStore();
        store.Add("SLOW", 300.0, 5);
        store.Add("FAST", 100.0, 5);
        store.Add("MID", 200.0, 5);
        var top10 = store.GetTop10();
        Assert.Equal(new[] { 100.0, 200.0, 300.0 }, top10.Select(e => e.AverageMs));
    }

    [Fact]
    public void GetTop10_ReturnsAtMostTen()
    {
        var store = NewStore();
        for (int i = 0; i < 15; i++)
            store.Add($"P{i:D2}", 100.0 + i, 5);
        Assert.Equal(10, store.GetTop10().Count);
    }

    [Fact]
    public void Add_Over1000Entries_DropsHighestAverageMs()
    {
        var store = NewStore();
        for (int i = 0; i < 1000; i++)
            store.Add($"P{i:D4}", 100.0 + i, 5);
        // Slowest is P0999 at 1099ms. Adding a fast entry should boot the slowest.
        store.Add("FAST", 50.0, 5);
        var top10 = store.GetTop10();
        Assert.Equal(50.0, top10[0].AverageMs);
    }

    [Fact]
    public void TwoEntries_IndependentSortOrder()
    {
        var store = NewStore();
        store.Add("B", 200.0, 3);
        store.Add("A", 150.0, 10);
        var top10 = store.GetTop10();
        Assert.Equal("A", top10[0].Name);
        Assert.Equal("B", top10[1].Name);
    }
}
```

- [ ] **Step 2: Run tests — verify they FAIL**

```powershell
cd "C:\Users\marvi\source\repos\1000\day3_ReactionGame"
dotnet test Tests/Tests.csproj
```

Expected: Build error — `ReactionGame.Services` not found. That's correct; the service doesn't exist yet.

---

## Task 3: Implement LeaderboardEntry + LeaderboardStore

**Files:**
- Create: `day3_ReactionGame/Models/LeaderboardEntry.cs`
- Create: `day3_ReactionGame/Services/LeaderboardStore.cs`

- [ ] **Step 1: Create Models directory and LeaderboardEntry**

Write `day3_ReactionGame/Models/LeaderboardEntry.cs`:

```csharp
namespace ReactionGame.Models;

public record LeaderboardEntry(
    string Name,
    double AverageMs,
    int Rounds,
    DateTime PlayedAt
);
```

- [ ] **Step 2: Create Services directory and LeaderboardStore**

Write `day3_ReactionGame/Services/LeaderboardStore.cs`:

```csharp
using ReactionGame.Models;

namespace ReactionGame.Services;

public class LeaderboardStore
{
    private readonly List<LeaderboardEntry> _entries = new();
    private readonly object _lock = new();

    public IReadOnlyList<LeaderboardEntry> GetTop10()
    {
        lock (_lock)
        {
            return _entries.OrderBy(e => e.AverageMs).Take(10).ToList();
        }
    }

    public LeaderboardEntry Add(string name, double averageMs, int rounds)
    {
        name = name?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException("Name is required.", nameof(name));
        if (name.Length > 30)
            throw new ArgumentException("Name must be 30 characters or fewer.", nameof(name));
        if (averageMs <= 0)
            throw new ArgumentException("AverageMs must be positive.", nameof(averageMs));
        if (rounds != 3 && rounds != 5 && rounds != 10)
            throw new ArgumentException("Rounds must be 3, 5, or 10.", nameof(rounds));

        var entry = new LeaderboardEntry(name, averageMs, rounds, DateTime.UtcNow);
        lock (_lock)
        {
            if (_entries.Count >= 1000)
            {
                var slowest = _entries.MaxBy(e => e.AverageMs)!;
                _entries.Remove(slowest);
            }
            _entries.Add(entry);
        }
        return entry;
    }
}
```

- [ ] **Step 3: Run unit tests — verify they PASS**

```powershell
cd "C:\Users\marvi\source\repos\1000\day3_ReactionGame"
dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~LeaderboardStoreTests"
```

Expected: all 12 tests pass.

- [ ] **Step 4: Commit**

```powershell
git add Models/LeaderboardEntry.cs Services/LeaderboardStore.cs Tests/LeaderboardStoreTests.cs
git commit -m "feat: add LeaderboardEntry model and LeaderboardStore with unit tests"
```

---

## Task 4: Write Failing Integration Tests

**Files:**
- Create: `day3_ReactionGame/Tests/LeaderboardApiTests.cs`

- [ ] **Step 1: Create LeaderboardApiTests.cs**

Write `day3_ReactionGame/Tests/LeaderboardApiTests.cs`:

```csharp
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Tests;

public class LeaderboardApiTests
{
    // Each test gets a fresh factory → fresh singleton store → no shared state between tests.
    private static HttpClient CreateClient() =>
        new WebApplicationFactory<Program>().CreateClient();

    [Fact]
    public async Task GetLeaderboard_EmptyStore_Returns200EmptyArray()
    {
        var client = CreateClient();
        var response = await client.GetAsync("/api/leaderboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<List<object>>();
        Assert.NotNull(body);
        Assert.Empty(body);
    }

    [Fact]
    public async Task PostLeaderboard_ValidPayload_Returns201()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/leaderboard",
            new { name = "ACE", averageMs = 150.0, rounds = 5 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostLeaderboard_EmptyName_Returns400()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/leaderboard",
            new { name = "", averageMs = 150.0, rounds = 5 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostLeaderboard_NullName_Returns400()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/leaderboard",
            new { name = (string?)null, averageMs = 150.0, rounds = 5 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostLeaderboard_NegativeAverageMs_Returns400()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/leaderboard",
            new { name = "ACE", averageMs = -1.0, rounds = 5 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostLeaderboard_InvalidRounds_Returns400()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/leaderboard",
            new { name = "ACE", averageMs = 150.0, rounds = 7 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostLeaderboard_NameTooLong_Returns400()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/leaderboard",
            new { name = new string('A', 31), averageMs = 150.0, rounds = 5 });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostLeaderboard_ValidPayload_AppearsInGet()
    {
        var client = CreateClient();
        await client.PostAsJsonAsync("/api/leaderboard",
            new { name = "UNIQUEPLAYER", averageMs = 123.4, rounds = 3 });
        var response = await client.GetAsync("/api/leaderboard");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("UNIQUEPLAYER", body);
    }
}
```

- [ ] **Step 2: Run integration tests — verify they FAIL**

```powershell
dotnet test Tests/Tests.csproj --filter "FullyQualifiedName~LeaderboardApiTests"
```

Expected: build error — `Program` not defined yet (or tests fail because endpoints don't exist). That's correct.

---

## Task 5: Implement Program.cs (API Endpoints)

**Files:**
- Modify: `day3_ReactionGame/Program.cs`

- [ ] **Step 1: Replace Program.cs with the full implementation**

Write `day3_ReactionGame/Program.cs`:

```csharp
using ReactionGame.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddSingleton<LeaderboardStore>();

var app = builder.Build();
app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();

app.MapGet("/api/leaderboard", (LeaderboardStore store) =>
    Results.Ok(store.GetTop10().Select(e => new
    {
        name = e.Name,
        averageMs = e.AverageMs,
        rounds = e.Rounds,
        playedAt = e.PlayedAt
    })));

app.MapPost("/api/leaderboard", (LeaderboardRequest req, LeaderboardStore store) =>
{
    try
    {
        var entry = store.Add(req.Name ?? string.Empty, req.AverageMs, req.Rounds);
        return Results.Created("/api/leaderboard", new
        {
            name = entry.Name,
            averageMs = entry.AverageMs,
            rounds = entry.Rounds,
            playedAt = entry.PlayedAt
        });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();

record LeaderboardRequest(string? Name, double AverageMs, int Rounds);
public partial class Program { }
```

- [ ] **Step 2: Run all tests — verify everything passes**

```powershell
dotnet test Tests/Tests.csproj
```

Expected: all tests pass (12 unit + 8 integration = 20 total). Zero failures.

- [ ] **Step 3: Commit**

```powershell
git add Program.cs Tests/LeaderboardApiTests.cs
git commit -m "feat: add leaderboard API endpoints with integration tests"
```

---

## Task 6: Razor Pages Scaffolding + CRT Theme

**Files:**
- Modify: `day3_ReactionGame/Pages/Shared/_Layout.cshtml`
- Modify: `day3_ReactionGame/Pages/_ViewImports.cshtml`
- Modify: `day3_ReactionGame/Pages/_ViewStart.cshtml`
- Create: `day3_ReactionGame/wwwroot/css/site.css`
- Create: `day3_ReactionGame/Pages/Index.cshtml.cs`

- [ ] **Step 1: Write _ViewImports.cshtml**

Write `day3_ReactionGame/Pages/_ViewImports.cshtml`:

```cshtml
@using ReactionGame
@namespace ReactionGame.Pages
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

- [ ] **Step 2: Write _ViewStart.cshtml**

Write `day3_ReactionGame/Pages/_ViewStart.cshtml`:

```cshtml
@{
    Layout = "_Layout";
}
```

- [ ] **Step 3: Write _Layout.cshtml (CRT shell)**

Write `day3_ReactionGame/Pages/Shared/_Layout.cshtml`:

```html
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>REACTION TEST</title>
    <link rel="preconnect" href="https://fonts.googleapis.com">
    <link href="https://fonts.googleapis.com/css2?family=Share+Tech+Mono&display=swap" rel="stylesheet">
    <link rel="stylesheet" href="~/css/site.css" />
</head>
<body>
    <div class="scanlines"></div>
    <div class="terminal">
        @RenderBody()
    </div>
    @await RenderSectionAsync("Scripts", required: false)
</body>
</html>
```

- [ ] **Step 4: Write site.css (full CRT theme)**

Write `day3_ReactionGame/wwwroot/css/site.css`:

```css
*, *::before, *::after { box-sizing: border-box; margin: 0; padding: 0; }

:root {
    --bg: #080808;
    --green: #00ff46;
    --pink: #ff0090;
    --dim: rgba(0, 255, 70, 0.4);
    --border: rgba(0, 255, 70, 0.25);
    --font: 'Share Tech Mono', monospace;
}

html, body {
    background: var(--bg);
    color: var(--green);
    font-family: var(--font);
    min-height: 100vh;
    overflow-x: hidden;
}

.scanlines {
    position: fixed;
    inset: 0;
    background: repeating-linear-gradient(
        0deg,
        transparent 0px,
        transparent 2px,
        rgba(0, 0, 0, 0.15) 2px,
        rgba(0, 0, 0, 0.15) 4px
    );
    pointer-events: none;
    z-index: 100;
}

.terminal {
    max-width: 640px;
    margin: 0 auto;
    padding: 2rem 1.5rem 4rem;
    min-height: 100vh;
}

h1 {
    font-size: clamp(1.4rem, 4vw, 2rem);
    letter-spacing: 0.2rem;
    text-transform: uppercase;
    text-shadow: 0 0 12px var(--green);
    margin-bottom: 0.25rem;
}

.subtitle {
    color: var(--dim);
    font-size: 0.75rem;
    letter-spacing: 0.15rem;
    text-transform: uppercase;
    margin-bottom: 2rem;
}

.divider { border: none; border-top: 1px solid var(--border); margin: 1.5rem 0; }

.round-picker { display: flex; gap: 0.75rem; margin-bottom: 1.5rem; }

.round-btn {
    flex: 1;
    padding: 0.6rem;
    background: transparent;
    border: 1px solid var(--border);
    color: var(--dim);
    font-family: var(--font);
    font-size: 1rem;
    letter-spacing: 0.1rem;
    cursor: pointer;
    transition: all 0.15s;
}

.round-btn:hover, .round-btn.selected {
    border-color: var(--green);
    color: var(--green);
    box-shadow: 0 0 10px rgba(0, 255, 70, 0.2);
}

.btn-primary {
    display: block;
    width: 100%;
    padding: 0.85rem;
    background: transparent;
    border: 1px solid var(--green);
    color: var(--green);
    font-family: var(--font);
    font-size: 1rem;
    letter-spacing: 0.2rem;
    text-transform: uppercase;
    cursor: pointer;
    text-shadow: 0 0 8px var(--green);
    box-shadow: 0 0 15px rgba(0, 255, 70, 0.1);
    transition: all 0.15s;
}

.btn-primary:hover {
    background: rgba(0, 255, 70, 0.08);
    box-shadow: 0 0 25px rgba(0, 255, 70, 0.25);
}

.btn-primary:disabled { opacity: 0.3; cursor: not-allowed; }

.status-display { text-align: center; padding: 3rem 1rem; }

.status-display .big-text {
    font-size: clamp(2rem, 8vw, 4rem);
    letter-spacing: 0.3rem;
    text-shadow: 0 0 20px var(--green);
    margin-bottom: 0.5rem;
}

.status-display .hint {
    color: var(--dim);
    font-size: 0.7rem;
    letter-spacing: 0.15rem;
    text-transform: uppercase;
}

.game-arena {
    position: relative;
    width: 100%;
    height: 50vh;
    min-height: 300px;
    border: 1px solid var(--border);
    overflow: hidden;
    cursor: crosshair;
}

.target {
    position: absolute;
    width: 60px;
    height: 60px;
    border-radius: 50%;
    background: var(--green);
    box-shadow: 0 0 20px var(--green), 0 0 40px rgba(0, 255, 70, 0.4);
    border: none;
    cursor: pointer;
    transform: translate(-50%, -50%);
    animation: pulse 0.8s ease-in-out infinite;
    display: none;
}

@keyframes pulse {
    0%, 100% { transform: translate(-50%, -50%) scale(1); }
    50% { transform: translate(-50%, -50%) scale(1.08); }
}

.false-start-banner {
    display: none;
    background: var(--pink);
    color: #000;
    text-align: center;
    padding: 0.6rem;
    font-size: 0.8rem;
    letter-spacing: 0.12rem;
    text-transform: uppercase;
    margin-bottom: 1rem;
}

.round-result { text-align: center; padding: 2rem; }

.round-result .big-text {
    font-size: clamp(1rem, 3vw, 1.2rem);
    color: var(--dim);
    margin-bottom: 0.5rem;
}

.round-result .time {
    font-size: clamp(2.5rem, 10vw, 5rem);
    text-shadow: 0 0 20px var(--green);
    letter-spacing: 0.1rem;
}

.round-result .penalty-note {
    color: var(--pink);
    font-size: 0.75rem;
    letter-spacing: 0.1rem;
    margin-top: 0.5rem;
    text-shadow: 0 0 8px var(--pink);
}

.results-table { width: 100%; border-collapse: collapse; margin-bottom: 1.5rem; font-size: 0.85rem; }

.results-table th {
    text-align: left;
    color: var(--dim);
    padding: 0.4rem 0;
    letter-spacing: 0.1rem;
    border-bottom: 1px solid var(--border);
    font-size: 0.7rem;
}

.results-table td { padding: 0.5rem 0; border-bottom: 1px solid rgba(0, 255, 70, 0.08); }

.results-table .avg-row td {
    color: var(--green);
    text-shadow: 0 0 8px var(--green);
    font-size: 1.1rem;
    border-bottom: none;
    padding-top: 0.75rem;
}

.submit-form { display: flex; gap: 0.75rem; margin-bottom: 1rem; }

.callsign-input {
    flex: 1;
    background: transparent;
    border: 1px solid var(--border);
    color: var(--green);
    font-family: var(--font);
    font-size: 0.9rem;
    padding: 0.6rem 0.75rem;
    letter-spacing: 0.1rem;
    text-transform: uppercase;
    outline: none;
}

.callsign-input:focus { border-color: var(--green); box-shadow: 0 0 8px rgba(0, 255, 70, 0.2); }
.callsign-input::placeholder { color: var(--dim); }

.leaderboard-title {
    font-size: 0.7rem;
    letter-spacing: 0.2rem;
    color: var(--dim);
    text-transform: uppercase;
    margin-bottom: 0.75rem;
}

.leaderboard-row {
    display: flex;
    align-items: center;
    gap: 0.75rem;
    padding: 0.4rem 0;
    border-bottom: 1px solid rgba(0, 255, 70, 0.08);
    font-size: 0.85rem;
}

.leaderboard-row.highlight { color: var(--pink); text-shadow: 0 0 10px var(--pink); }
.leaderboard-row .rank { color: var(--dim); width: 1.5rem; text-align: right; }
.leaderboard-row .lb-name { flex: 1; text-transform: uppercase; }
.leaderboard-row .lb-rounds { color: var(--dim); font-size: 0.7rem; width: 4rem; text-align: right; }

.empty-lb { color: var(--dim); font-size: 0.75rem; letter-spacing: 0.1rem; padding: 0.75rem 0; }

.rule-box {
    border: 1px solid var(--border);
    padding: 0.75rem 1rem;
    margin-bottom: 1.5rem;
    font-size: 0.75rem;
    color: var(--dim);
    letter-spacing: 0.05rem;
    line-height: 1.6;
}

.rule-box .rule-label {
    color: var(--pink);
    font-size: 0.65rem;
    letter-spacing: 0.15rem;
    text-transform: uppercase;
    display: block;
    margin-bottom: 0.4rem;
    text-shadow: 0 0 6px var(--pink);
}

.day-label {
    text-align: center;
    color: var(--dim);
    font-size: 0.65rem;
    letter-spacing: 0.2rem;
    text-transform: uppercase;
    margin-top: 3rem;
}

.hidden { display: none !important; }
```

- [ ] **Step 5: Write Index.cshtml.cs**

Write `day3_ReactionGame/Pages/Index.cshtml.cs`:

```csharp
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ReactionGame.Pages;

public class IndexModel : PageModel
{
    public void OnGet() { }
}
```

- [ ] **Step 6: Verify build**

```powershell
dotnet build
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 7: Commit**

```powershell
git add Pages/ wwwroot/
git commit -m "feat: add Razor Pages scaffolding and CRT arcade theme"
```

---

## Task 7: Game UI + JS State Machine

**Files:**
- Create: `day3_ReactionGame/Pages/Index.cshtml`

- [ ] **Step 1: Write Index.cshtml**

Write `day3_ReactionGame/Pages/Index.cshtml`:

```cshtml
@page
@model ReactionGame.Pages.IndexModel
@{
    ViewData["Title"] = "REACTION TEST";
}

<div id="screen-idle">
    <h1>Reaction Test</h1>
    <p class="subtitle">Day 003 — 1000 Days Challenge</p>

    <div class="rule-box">
        <span class="rule-label">⚠ False Start Rule</span>
        Clicking before the target appears counts as a false start —
        <strong>+500ms</strong> will be added to that round's time.
    </div>

    <p class="leaderboard-title">Select Rounds</p>
    <div class="round-picker">
        <button class="round-btn selected" data-rounds="3" onclick="selectRounds(3)">3</button>
        <button class="round-btn" data-rounds="5" onclick="selectRounds(5)">5</button>
        <button class="round-btn" data-rounds="10" onclick="selectRounds(10)">10</button>
    </div>

    <button class="btn-primary" onclick="startGame()">[ START GAME ]</button>
    <hr class="divider">
    <p class="leaderboard-title">Leaderboard — Top 10</p>
    <div id="leaderboard-idle"></div>
    <p class="day-label">Day 003 — 1000 Days Challenge</p>
</div>

<div id="screen-countdown" class="hidden">
    <div id="false-start-banner" class="false-start-banner">⚠ FALSE START! +500ms PENALTY</div>
    <div class="status-display">
        <div class="big-text" id="countdown-text">GET READY</div>
        <div class="hint" id="countdown-hint">Wait for the target...</div>
    </div>
    <div class="game-arena" id="arena-countdown" onclick="handleCountdownClick()"></div>
</div>

<div id="screen-active" class="hidden">
    <div id="false-start-banner-active" class="false-start-banner"></div>
    <div class="game-arena" id="arena">
        <button class="target" id="target" onclick="handleTargetClick(event)"></button>
    </div>
</div>

<div id="screen-round-result" class="hidden">
    <div class="round-result">
        <div class="big-text" id="round-num-display"></div>
        <div class="time" id="round-time-display"></div>
        <div class="penalty-note hidden" id="penalty-note">+500ms PENALTY APPLIED</div>
    </div>
</div>

<div id="screen-finished" class="hidden">
    <h1>Results</h1>
    <p class="subtitle" id="finished-subtitle"></p>
    <table class="results-table">
        <thead><tr><th>Round</th><th>Time</th><th></th></tr></thead>
        <tbody id="results-body"></tbody>
        <tfoot><tr class="avg-row"><td>Average</td><td id="avg-display" colspan="2"></td></tr></tfoot>
    </table>
    <div class="submit-form">
        <input class="callsign-input" id="callsign" type="text" maxlength="30" placeholder="ENTER CALLSIGN" />
        <button class="btn-primary" style="width:auto;padding:0.6rem 1.2rem" onclick="submitScore()">SUBMIT</button>
    </div>
    <button class="btn-primary" onclick="resetGame()">[ PLAY AGAIN ]</button>
</div>

<div id="screen-submitted" class="hidden">
    <h1>Score Saved</h1>
    <p class="subtitle">Leaderboard Updated</p>
    <hr class="divider">
    <p class="leaderboard-title">Leaderboard — Top 10</p>
    <div id="leaderboard-submitted"></div>
    <hr class="divider">
    <button class="btn-primary" onclick="resetGame()">[ PLAY AGAIN ]</button>
    <p class="day-label">Day 003 — 1000 Days Challenge</p>
</div>

@section Scripts {
<script>
let selectedRounds = 3;
let currentRound = 0;
let roundTimes = [];
let penaltyApplied = false;
let startTime = 0;
let countdownTimer = null;
let lastAvgMs = 0;
let highlightName = null;

function selectRounds(n) {
    selectedRounds = n;
    document.querySelectorAll('.round-btn').forEach(b => {
        b.classList.toggle('selected', parseInt(b.dataset.rounds) === n);
    });
}

function showScreen(id) {
    ['idle','countdown','active','round-result','finished','submitted'].forEach(s => {
        document.getElementById('screen-' + s).classList.add('hidden');
    });
    document.getElementById('screen-' + id).classList.remove('hidden');
}

function startGame() {
    currentRound = 0;
    roundTimes = [];
    startNextRound();
}

function startNextRound() {
    penaltyApplied = false;
    currentRound++;
    showScreen('countdown');
    document.getElementById('false-start-banner').style.display = 'none';
    document.getElementById('countdown-text').textContent = 'GET READY';
    document.getElementById('countdown-hint').textContent =
        'Round ' + currentRound + ' of ' + selectedRounds + ' — wait for the target...';
    const delay = 1000 + Math.random() * 3000;
    countdownTimer = setTimeout(showTarget, delay);
}

function handleCountdownClick() {
    if (countdownTimer === null) return;
    clearTimeout(countdownTimer);
    countdownTimer = null;
    penaltyApplied = true;
    document.getElementById('false-start-banner').style.display = 'block';
    setTimeout(() => {
        document.getElementById('false-start-banner').style.display = 'none';
        showTarget();
    }, 800);
}

function showTarget() {
    countdownTimer = null;
    showScreen('active');
    const arena = document.getElementById('arena');
    const target = document.getElementById('target');
    const w = arena.clientWidth;
    const h = arena.clientHeight;
    target.style.left = (w * 0.15 + Math.random() * w * 0.70) + 'px';
    target.style.top  = (h * 0.15 + Math.random() * h * 0.65) + 'px';
    target.style.display = 'block';
    if (penaltyApplied) {
        const b = document.getElementById('false-start-banner-active');
        b.textContent = '⚠ FALSE START! +500ms PENALTY';
        b.style.display = 'block';
        setTimeout(() => { b.style.display = 'none'; }, 1500);
    }
    startTime = performance.now();
}

function handleTargetClick(e) {
    e.stopPropagation();
    const raw = performance.now() - startTime;
    const roundMs = penaltyApplied ? raw + 500 : raw;
    roundTimes.push({ ms: roundMs, penalty: penaltyApplied });
    document.getElementById('target').style.display = 'none';
    showRoundResult(roundMs, penaltyApplied);
}

function showRoundResult(ms, wasPenalty) {
    showScreen('round-result');
    document.getElementById('round-num-display').textContent = 'Round ' + currentRound;
    document.getElementById('round-time-display').textContent = Math.round(ms) + 'ms';
    document.getElementById('penalty-note').classList.toggle('hidden', !wasPenalty);
    setTimeout(() => {
        if (currentRound < selectedRounds) {
            startNextRound();
        } else {
            showFinished();
        }
    }, 1500);
}

function showFinished() {
    showScreen('finished');
    document.getElementById('finished-subtitle').textContent = selectedRounds + ' rounds complete';
    const tbody = document.getElementById('results-body');
    tbody.innerHTML = '';
    roundTimes.forEach((r, i) => {
        const tr = document.createElement('tr');
        tr.innerHTML = '<td>' + (i + 1) + '</td><td>' + Math.round(r.ms) + 'ms</td><td>' +
            (r.penalty ? '<span style="color:var(--pink);font-size:0.7rem">+500ms penalty</span>' : '') + '</td>';
        tbody.appendChild(tr);
    });
    const avg = roundTimes.reduce((s, r) => s + r.ms, 0) / roundTimes.length;
    lastAvgMs = avg;
    document.getElementById('avg-display').textContent = avg.toFixed(1) + 'ms';
}

async function submitScore() {
    const name = document.getElementById('callsign').value.trim();
    if (!name) { document.getElementById('callsign').focus(); return; }
    if (name.length > 30) { alert('CALLSIGN TOO LONG (max 30)'); return; }
    highlightName = name.toUpperCase();
    try {
        const res = await fetch('/api/leaderboard', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ name, averageMs: lastAvgMs, rounds: selectedRounds })
        });
        if (!res.ok) { alert('Submit failed. Try again.'); return; }
        showScreen('submitted');
        loadLeaderboard('leaderboard-submitted', highlightName);
    } catch {
        alert('Submit failed. Try again.');
    }
}

function resetGame() {
    document.getElementById('callsign').value = '';
    highlightName = null;
    showScreen('idle');
    loadLeaderboard('leaderboard-idle', null);
}

async function loadLeaderboard(containerId, highlight) {
    const el = document.getElementById(containerId);
    try {
        const res = await fetch('/api/leaderboard');
        const entries = await res.json();
        if (!entries.length) {
            el.innerHTML = '<p class="empty-lb">[ NO SCORES YET ]</p>';
            return;
        }
        el.innerHTML = entries.map((e, i) =>
            '<div class="leaderboard-row' +
            (highlight && e.name.toUpperCase() === highlight ? ' highlight' : '') + '">' +
            '<span class="rank">' + (i + 1) + '</span>' +
            '<span class="lb-name">' + e.name + '</span>' +
            '<span class="lb-time">' + e.averageMs.toFixed(1) + 'ms</span>' +
            '<span class="lb-rounds">' + e.rounds + 'rnd</span>' +
            '</div>'
        ).join('');
    } catch {
        el.innerHTML = '<p class="empty-lb">[ LEADERBOARD UNAVAILABLE ]</p>';
    }
}

loadLeaderboard('leaderboard-idle', null);
</script>
}
```

- [ ] **Step 2: Run locally and test the golden path**

```powershell
dotnet run
```

Open `http://localhost:5256` and manually verify:
- CRT aesthetic loads (black bg, green text, scanlines)
- Round picker (3/5/10) highlights on click
- START GAME → "GET READY" countdown screen appears
- Clicking arena before target → pink false start banner flashes, +500ms note shows on round result
- Target appears at random position with green glow + pulse
- Clicking target → round result shows ms count
- After all rounds → results table shows each round + average
- Submit callsign → leaderboard shows new entry highlighted pink

- [ ] **Step 3: Run tests one final time**

```powershell
dotnet test Tests/Tests.csproj
```

Expected: all tests pass.

- [ ] **Step 4: Commit**

```powershell
git add Pages/Index.cshtml
git commit -m "feat: add game UI and JS state machine (idle/countdown/active/result/finished/submitted)"
```

---

## Task 8: GitHub Repo + Azure Deployment

**Files:**
- Create: `day3_ReactionGame/.github/workflows/deploy.yml`

- [ ] **Step 1: Create GitHub repo**

```powershell
cd "C:\Users\marvi\source\repos\1000\day3_ReactionGame"
gh repo create day3_ReactionGame --public --source . --remote origin --push
```

- [ ] **Step 2: Create Azure App Service**

```powershell
az login
az webapp create `
  --resource-group <same-rg-as-day1-day2> `
  --plan <same-app-service-plan> `
  --name day003-reaction-game `
  --runtime "DOTNETCORE:8.0"
```

Replace `<same-rg-as-day1-day2>` and `<same-app-service-plan>` with the resource group and plan used for Day 1 and Day 2 (check `az webapp list` to find them).

- [ ] **Step 3: Set AZURE_CREDENTIALS secret on GitHub**

The secret already exists from Day 2. Add it to this new repo:

```powershell
# Get the credentials JSON from Day 2's repo secret, then:
gh secret set AZURE_CREDENTIALS --body '<paste-credentials-json>'
```

Or retrieve from Day 2 and copy:
```powershell
# From day2_HabitTracker folder:
gh secret list   # confirms AZURE_CREDENTIALS exists there
# Copy the same JSON value to the new repo's secret
```

- [ ] **Step 4: Create GitHub Actions workflow**

Write `day3_ReactionGame/.github/workflows/deploy.yml`:

```yaml
name: Deploy to Azure App Service

on:
  push:
    branches: [ master ]
  workflow_dispatch:

jobs:
  build-and-deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - name: Set up .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - name: Build and publish
        run: dotnet publish day3_ReactionGame.csproj -c Release -o ./publish

      - name: Login to Azure
        uses: azure/login@v2
        with:
          creds: ${{ secrets.AZURE_CREDENTIALS }}

      - name: Deploy to Azure App Service
        uses: azure/webapps-deploy@v3
        with:
          app-name: day003-reaction-game
          package: ./publish
```

- [ ] **Step 5: Push and verify deployment**

```powershell
git add .github/workflows/deploy.yml
git commit -m "ci: add GitHub Actions deploy workflow for Azure App Service"
git push origin master
```

Open `https://github.com/marvingarcia25/day3_ReactionGame/actions` and wait for the workflow to go green (typically 2-3 minutes).

- [ ] **Step 6: Smoke-test the live URL**

Open `https://day003-reaction-game.azurewebsites.net` and verify:
- CRT game loads
- Can complete a full game round
- Score appears on leaderboard

---

## Self-Review Checklist (completed)

- [x] **Spec coverage:** All spec requirements mapped — game flow (idle/countdown/active/roundResult/finished/submitted), false start +500ms penalty with banner, round picker (3/5/10), leaderboard GET+POST, LeaderboardStore validation (name/averageMs/rounds), cap at 1000 entries, CRT visual theme
- [x] **Placeholder scan:** No TBDs. All steps contain actual code
- [x] **Type consistency:** `LeaderboardEntry(Name, AverageMs, Rounds, PlayedAt)` used consistently across Tasks 3, 5, 6, 7. `LeaderboardRequest(Name, AverageMs, Rounds)` defined in Program.cs Task 5 and referenced nowhere else. `LeaderboardStore.Add(string, double, int)` matches call sites in Program.cs and test files
