# Decision records

Short ADRs — the "why" behind the choices, so a teammate can challenge them.

## ADR-001 — Deterministic eligibility, LLM only explains

**Decision.** Eligibility (`PASS | FAIL | UNKNOWN`) and relevance scores are computed in
C#. The model writes prose.

**Why.** The challenge's ground rule is "guidance, not a decision". A model that says
"you are eligible" when the employee count is unknown breaks that rule. A struct that can
only hold `UNKNOWN` cannot lie.

**Consequence.** `eligibility_rules` must be machine-checkable JSON. Rules we cannot model
become `UNKNOWN` — which is the honest answer.

## ADR-002 — No vector database

**Decision.** SQL filters + full-text search on structured fields.

**Why.** Opportunities have region, industry, size, deadline, type. Those are filters, not
semantic search. Embeddings would also make the "why did this match" explanation weaker.

**Consequence.** Retrieval is explainable and free. Revisit when descriptions become the
primary signal.

## ADR-003 — MCP alongside REST, not instead of it

**Decision.** One shared `FundingTools` core, exposed through an ASP.NET REST API *and* an
MCP stdio server.

**Why.** The REST API is the product (dashboard needs speed, batching, auth later). MCP
makes the scanner a reusable integration: any MCP client can drive it, teammates can demo
without the web app. Both share one implementation — no duplicated logic.

**Consequence.** The MCP server is a thin JSON-RPC adapter. It must not grow business
logic of its own.

## ADR-004 — SCB live with CSV fallback, and say which one answered

**Decision.** `SCB_MODE=live|csv|auto`. `auto` tries live, falls back to CSV, and the
response reports `dataSource`.

**Why.** A demo must not die because the API is slow. But silently serving stale CSV would
be dishonest — so the source is visible.

## ADR-005 — Nothing is deleted, everything is labelled

**Decision.** `confirmed | reported | unverified | unknown` on every funding record.

**Why.** The Region Jämtland Härjedalen source says plainly that a case "may not have
resulted in a grant" and that approved sums are "not confirmed payments". We store that
distinction rather than flattening it.

**Consequence.** The UI cannot show the 16 "2026 to verify" case titles as awards.

## ADR-006 — No fake Bolagsverket integration

**Decision.** `BolagsverketClient` returns an explicit `unavailable` state.

**Why.** The brief itself warns some records need authorised access or payment. A fake
integration would be a lie in the demo, and lies get caught.

## ADR-007 — Seed data is committed, with sources

**Decision.** `data/seed/*.json` is version-controlled, each row tied to a `Source` row
with `official_url` and `last_verified`.

**Why.** Reproducible demos; reviewable provenance; tests can assert the official numbers
(e.g. `12,847,327`) so nobody accidentally alters data.

## ADR-008 — `.env` never committed

**Decision.** `.env` is gitignored; `.env.example` documents the variables.

**Why.** The 2Hero key must not end up in the repo. The API reads env vars; Docker injects
them.
