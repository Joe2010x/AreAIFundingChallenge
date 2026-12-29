# Åre Funding Intelligence

> *"No business in Åre should miss funding it could have had."*

An AI-powered funding discovery system for small businesses in **Åre (municipality 2321)**.
It reads the existing business register, the region's published funding decisions, and a
curated catalogue of funding programmes — then generates a **funding roadmap** for every
business: past grants, possibly-missed funding, what is open now, deadlines, and draft
applications.

Built for the **Smart Åre Hackathon — Challenge: Find the right support**.

## What it does

```
SCB Business Register (2321) ──► business profiles (no user input required)
Region Jämtland Härjedalen    ──► funding history (confirmed + unverified, labelled)
Funding programme catalogue    ──► open calls, deadlines, eligibility rules
            │
            ▼
   FundingTools (shared core)  ──► REST API  ──► React dashboard
            │                  ──► MCP server (stdio) ──► any MCP client
            ▼
   2Hero / DeepSeek v4.1 Flash  ──► explanations + application drafts (never decisions)
```

**Ground rules we enforce in code, not just in copy:**

- Open, shareable information only. No personal data, internal systems or trade secrets.
- **Guidance, never a decision** — every result links to its official source.
- **Never present a closed call as open.**
- Missing data is shown as **Unknown**, never silently treated as eligible.
- Match scores are **relevance scores**, not funding probabilities.

## Quick start

Prerequisites: **.NET 9 SDK**, **Node 20+**. No database, no Docker, no API key required.

```bash
# 1. Environment (optional — paste your 2Hero key here to enable AI prose)
cp .env.example .env        # then edit .env -> AI_API_KEY=...

# 2. Backend  →  http://localhost:5080
dotnet run --project src/FundingAssistant.Api --urls http://localhost:5080

# 3. Frontend →  http://localhost:5173   (in a second terminal)
cd src/web
npm install
npm run dev

# 4. Tests
dotnet test
```

Then open **http://localhost:5173**.

**Open the app and you get:**

| Page | What you see |
|---|---|
| **Overview** | SEK 12,847,327 confirmed 2025 support, where it went, the source's own caveat |
| **Roadmaps** | all 19 Åre businesses with a funding roadmap built from the SCB register |
| **a Roadmap** | available now, deadlines, past grants, possibly missed, plus **autosaved** profile notes |
| **Opportunities** | the funding catalogue — filters for grants / loans / tax relief |

### Without an API key

Everything works. `AI_API_KEY` only controls whether explanations and application drafts are
written by DeepSeek or by deterministic templates — same facts and rule results either way.
Check what is live:

```bash
curl http://localhost:5080/api/status/sources
```

The UI shows the same thing as a banner: *"N of M sources are not live"*.

### MCP server (optional)

```bash
dotnet run --project src/FundingAssistant.Mcp     # stdio, JSON-RPC 2.0
```

Exposes the same tools as the REST API (9 of them) to any MCP client — see `DEPLOYMENT.md`
for a client config example.

**No Docker? No database?** Right — none is needed. The API runs on the committed seed data
in `data/seed/`. See `DEPLOYMENT.md` for Docker / hosting.

### Try it online

| | |
|---|---|
| **Full demo** (Azure Container Apps, AI explanations + drafts) | https://are-funding-web.kindbay-5178e1df.swedencentral.azurecontainerapps.io/ |
| **Static demo** (GitHub Pages, read-only snapshot) | https://joe2010x.github.io/AreAIFundingChallenge/ |

Both run the same data. The full demo scales to zero, so the first request after an idle
period takes 10–20 seconds to wake up. The Pages build has no backend: the AI panel says
"AI assistant unavailable" instead of failing.

### Deploying

- `.github/workflows/deploy.yml` publishes both images to GHCR on every push to `main`
  (no extra secrets) — pull and run them anywhere.
- `.github/workflows/azure-container-apps.yml` deploys to Azure Container Apps (manual
  trigger; needs an `AZURE_CREDENTIALS` repo secret, optionally `AZURE_AI_API_KEY`).
- `.github/workflows/pages.yml` publishes the static frontend to GitHub Pages.

See `DEPLOYMENT.md` for all options.

## Repository layout

| Path | What |
|---|---|
| `docs/` | Challenge card, data sources, architecture, decision records |
| `data/seed/` | Committed seed data with sources (funding records, opportunities, SCB fallback) |
| `src/FundingAssistant.Core` | Domain, eligibility evaluator, matching, shared tools |
| `src/FundingAssistant.Api` | ASP.NET Core 9 REST API + SCB / DeepSeek integrations |
| `src/FundingAssistant.Mcp` | MCP stdio server exposing the same tools |
| `src/FundingAssistant.Tests` | xUnit tests (engine, seed invariants, MCP contracts) |
| `src/web` | React + TypeScript + Vite dashboard |
| `docker-compose.yml` | One file, any host — api + web (no database needed) |

## Data provenance

Every record carries a `source_id`, an `official_url` and a `last_verified` date.
The 2025 figure **SEK 12,847,327** (15 award decisions) comes from Region Jämtland
Härjedalen's 2025 follow-up report and is reproduced exactly as the source states it —
including its caveat that the figure covers more than investment grants and that the
published individual decisions are a verified but incomplete sample.

The 2026 rows are marked **Unverified**: they are case titles from published agenda
extracts. *"A case may not have resulted in a grant."* We never render them as awards.

## Disclaimer

This tool provides **guidance only**. It is not an official funding decision. Always
verify eligibility, deadlines and open/closed status with the funding provider.
