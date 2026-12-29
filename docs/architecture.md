# Architecture

## Why tools (and why MCP)

The funding domain is naturally a set of **tools**: search workplaces, look up a decision,
list opportunities, evaluate eligibility, build a roadmap, draft an application. Making
those tools the unit of reuse gives us three delivery surfaces from one implementation:

```
                      ┌──────────────────────────────────────────┐
  React dashboard ───►│  FundingAssistant.Api   (/api/*)         │
                      │        │                                 │
  MCP client      ───►│        │   in-process calls              │
  (Claude Desktop,    │        ▼                                 │
   scripts, cron)     │  FundingAssistant.Core                   │
                      │   FundingTools · EligibilityEvaluator     │
                      │   RoadmapBuilder · Matching               │
                      │        │                                 │
                      │        ▼                                 │
                      │  Integrations                            │
                      │   ScbClient (live → CSV fallback)        │
                      │   AiClient (2Hero · DeepSeek v4.1 Flash) │
                      │   SourceStatusRegistry (what is live?)   │
                      └──────────────────────────────────────────┘
```

- **`FundingAssistant.Core`** holds every tool as a plain C# method. No HTTP, no DI magic
  inside, so the same code is testable in isolation and callable from both hosts.
- **`FundingAssistant.Api`** is the REST surface for the React app.
- **`FundingAssistant.Mcp`** is a stdio MCP server (JSON-RPC 2.0, `initialize`,
  `tools/list`, `tools/call`) that exposes the *same* `FundingTools`. This is what makes the
  architecture interesting: the scanner is not locked inside a web app — any MCP client
  can drive it.

Why not hand-roll everything around MCP only? Because the hackathon demo needs a UI, and
the UI needs fast, reliable, batched calls. MCP is the **integration bus**, the REST API
is the **product**. Both share one core.

## Request flow: a roadmap for one business

1. `GET /api/businesses` — list from the SCB register (municipality 2321 is fixed).
2. `GET /api/roadmap/{orgNumber}` →
   - `FundingRecord`s for the org number (history)
   - `FundingOpportunity` candidates filtered by industry / location / size
   - `EligibilityEvaluator` runs each opportunity's `eligibility_rules` → `PASS | FAIL | UNKNOWN`
   - `Matching` produces a **relevance score** with a breakdown
   - `RoadmapBuilder` assembles: `pastGrants`, `possiblyMissed`, `availableNow`,
     `deadlines`, `suggestedApplications`
   - `AiClient` writes explanations (grounded; never adds facts)
3. The response always carries `official_url` + `last_verified` per item and the
   `disclaimer` string.

## Deterministic core, LLM at the edges

The single most important design rule: **the LLM never decides eligibility and never
computes a score.**

| Concern | Owner |
|---|---|
| Eligibility per rule | `EligibilityEvaluator` (C#) |
| Relevance score | `Matching` (C#) |
| Open / closed status | `OpportunityStatus` (C#, from `deadline` + `last_verified`) |
| Prose explanation | DeepSeek (given the structured result) |
| Application draft | DeepSeek (given the structured result) |
| Profile extraction from free text | DeepSeek + JSON schema validation, user confirms |

That is why the demo cannot hallucinate a deadline or claim "you are eligible" when a
requirement is unknown: the API response literally cannot represent it.

## Storage

No database. `FundingStore` is an in-process store over the committed seed JSON in
`data/seed/` (`Source`, `Business`, `Workplace`, `FundingRecord`, `FundingOpportunity`) —
see `docs/data-sources.md` and the entities in `FundingAssistant.Core/Domain`. It is
loaded once at startup (`FundingStore.FromSeed()`, `FUNDING_SEED_DIR` overrides the
path), which is why the demo needs no Postgres and no container.

That is a deliberate demo-scope choice, not a permanent one: the class doc comment notes
the same shape would be implemented by an EF Core repository when persistence is switched
on. `PG_CONNECTION` in `.env.example` is documented for that future, but no code reads it
yet.

## Data sources

| Source | Use | Access |
|---|---|---|
| SCB Företagsregistret | Businesses + workplaces in 2321 | `ScbClient`: live open data API (FDB table + BAS employment), CSV fallback (`SCB_MODE=auto`) |
| Kolada (RKA) | Åre (2321) context statistics | `KoladaClient`: live, no key (`KOLADA_MODE=auto`) |
| Region Jämtland Härjedalen | Funding decisions (history) | Seed JSON; complete list via Nyps export |
| Bolagsverket | Annual reports | Not integrated — reported `Unavailable` by `SourceStatusRegistry` |
| Tillväxtverket / Almi / EU / Skatteverket / Jordbruksverket | Opportunity catalogue | Curated, each with `official_url` + `last_verified` |
| 2Hero DeepSeek v4.1 Flash | Explanations, drafts | `AiClient`, OpenAI-compatible HTTP |

## What we deliberately did NOT build (and why)

- **Vector database / RAG** — opportunities are structured (region, industry, size,
  deadline, funding type). SQL filters are explainable and cheap; embeddings would add
  opacity to a use case whose core promise is "we can show you why".
- **Multi-agent orchestration** — a workflow with one model, schema-validated, is more
  stable and debuggable in two days than an agent graph.
- **Live scraping of government sites** — too brittle for a demo and a bad look on the
  ground rule "guidance, not a decision". Curated with sources, verified by date.
