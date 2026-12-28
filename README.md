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

```bash
# 1. Copy the env template and paste your 2Hero key
cp .env.example .env        # then edit .env -> AI_API_KEY=...

# 2. Backend (needs .NET 9)
dotnet run --project src/FundingAssistant.Api

# 3. Frontend (needs Node 20+)
cd src/web && npm install && npm run dev

# 4. Tests
dotnet test
```

The API runs on `http://localhost:5080`, the web app on `http://localhost:5173`.

**No Docker? No database?** The API runs without Postgres in *seed mode* (`PERSISTENCE=memory`),
using the committed seed data in `data/seed/`. See `DEPLOYMENT.md`.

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
| `docker-compose.yml` | One file, any host — api + web + postgres |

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
