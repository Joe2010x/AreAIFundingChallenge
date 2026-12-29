# Data sources

## 1. SCB Företagsregistret (business register)

- **What we use**: companies and workplaces with a **workplace** in municipality
  **2321 (Åre)**, legal form **AB (limited company)**.
- **Important**: registered address ≠ workplace address. We filter on **workplace**
  location, per the brief.
- **Access**: live API, with a committed CSV fallback so the demo survives a network
  failure. `SCB_MODE=auto` = try live, fall back to CSV, and record which was used in the
  response (`dataSource: "scb-live" | "scb-csv"`).

### The live API (verified)

SCB's open data API (`https://api.scb.se/OV0104/v1/doris/...`, CC0, **no key**) is queried
by **POSTing a JSON query to a table path** — a GET to a folder only returns metadata.
`SCB_API_BASE` defaults to the Statistical Business Register folder
`.../START/NV/NV0101`; the client calls two tables:

| Table | Path | What it gives |
|---|---|---|
| `FDBR07N` | `NV/NV0101/FDBR07N` | enterprises (FDB) by SNI 2007 and size class, 2008–2025 |
| `NTAM0210A` | `AM/AM0210/AM0210N/NTAM0210A` | BAS employment by region and month (Åre 2321) |

**Important limit**: the open FDB statistics are **aggregates by industry and size class**.
They carry no org numbers and no workplace addresses, so they cannot replace the CSV of
individual Åre workplaces — the CSV remains the source for company rows, and the API is
the live register signal. The response says so explicitly: `dataSource: "scb-live"` with a
warning that individual rows come from the CSV.

**Fallback file**: `data/seed/scb_are_workplaces.csv`

Columns: `org_number, company_name, legal_form, municipality_code, workplace_id, sni_code, address, employees`

### Kolada — Åre context statistics (verified)

[Kolada](https://api.kolada.se/v3) is RKA's open municipal statistics API — **free, no key**.
It provides Åre (2321) context numbers next to the funding overview:

- `GET /v3/municipality/2321` → `Åre`
- `GET /v3/data/kpi/N00708/municipality/2321` → unemployment, share (%) by year

`GET /api/dashboard/context` returns the latest SCB BAS employment (e.g. `2026M10`: 7,259
employed) and the Kolada unemployment KPI. Every field is nullable: when an API does not
answer it is `null`, never invented. `KOLADA_MODE=off` disables the live probe.

---

## 2. Region Jämtland Härjedalen — funding decisions

### The official aggregate

**SEK 12,847,327** — regional business support in **2025**, excluding broadband.
**15 award decisions** — not unique businesses.
Source: *2025 regional follow-up report* (`analysportalnorr.se`).

The source itself states:

> "The figures include more than investment grants. The individual awards below are a
> verified but incomplete sample; approved sums are not confirmed payments."

We reproduce the number with that caveat attached — it is **not** "investment grants only".


### 2025 published individual award decisions (confirmed, but incomplete sample)

| Company | Org. number | Support type | SEK |
|---|---|---|---|
| Åre Produktion Fastighet AB | 556973-5953 | Larger investments | 3,480,000 |
| Lundstams Återvinning AB | 556493-0211 | Larger investments | 3,301,371 |
| Webinova AB | 559009-2804 | Digitalisation | 1,500,000 |
| HIGS AB | 559377-9613 | Innovative startups | 975,000 |
| FOS i Åre AB* | 559329-6170 | Business development | 731,500 |
| Hjørtshopen AB | 559086-6538 | Business development | 601,000 |
| Bydalsfjällens Liftaktiebolag* | 556600-0815 | SME investments | 297,776 |
| Välådalens Fjällstation AB | 556667-9329 | SME investments | 192,500 |
| Virtuell Design i Skåne AB | 556583-5211 | Business development | 100,000 |
| Olofsdotter Industri Design | — (sole prop.) | Micro-investment grant | 30,000 |

Decision documents: `forum.regionjh.se` — the exact per-company links are stored in
`data/seed/funding_records_2025_confirmed.json` (field `source_url`).

`*` Registered seat in Åre, but the local workplace needs verification — the source says
their inclusion in the official municipal totals was not confirmed.

### 2026 — reported award, decision not retrieved

- **Storlien Högfjällshotell AB** `556837-4614` — **SEK 3,000,000** — new snowmaking
  system. Reported by SVT, individual decision not retrieved. Separate from investment
  grants.

### 2025 — special operating support (NOT an investment grant)

- **Kallbygdens Handel AB** `556693-9046` — **SEK 134,119** — special operating support
  for commercial services. Stored as `confidence = reported`, support type distinct from
  investment grants.

### 2026 — "cases to verify" (16 companies, outcome UNVERIFIED)

These appear in published committee **agenda titles**, not decisions. The source:
*"A case may not have resulted in a grant. Individual decision documents must be obtained
to establish the outcome."*

ÅreFire AB · Åre Skidfabrik AB · Åre Produktion AB · Avanti Alpin i Åre AB* · Camp Ånn AB ·
Fjällfararnas Vita & Gröna Band AB · Hjørtshopen AB · Kallbygdens Handel AB ·
Kang Sverige AB · M & M Studios AB · NOIRA Impact AB · Päron Family AB · Respin AB ·
Sarah Erikas Grejer AB · Storlien Elservice AB · Taktältarna Åre AB

**Stored as `confidence = unverified`; never rendered as awarded amounts.**

### Getting the complete list

Request a **Nyps export** from Region Jämtland Härjedalen: municipality **2321**,
1 January 2025 – 28 December 2026, status **Beviljat** (approved), fields: company name,
org number, workplace municipality, support type, decision date, approved cost, approved
amount, paid amount, description, decision justification.

- Email: `region@regionjh.se`
- Public records portal: https://diariet.regionjh.se/
- Regional public records may be subject to confidentiality review.

---

## 3. Opportunity catalogue (curated)

Curated programmes from: **Tillväxtverket, Region Jämtland Härjedalen, Almi,
Jordbruksverket, EU Funding & Tenders, Skatteverket**.

Each record: `name`, `provider`, `funding_type`, `description`, `target_industries`,
`eligible_locations`, `eligible_business_sizes`, `deadline`, `status`, `official_url`,
`last_verified`, `eligibility_rules`.

**One example modelled from the challenge card** (a real rule, not invented):

- **Regional employer contributions relief (Skatteverket)** — employers in Åre can deduct
  **10 % of the base for employer contributions, up to SEK 7,100 per month**.
  Eligible location: Åre. Continuous rule (no deadline). `official_url` → Skatteverket.

---

## 4. Bolagsverket — annual reports

Nina's brief: *"Some company records may require authorised access or payment."*

We do **not** fake this integration. `BolagsverketClient` returns `unavailable` with a
reason; the UI shows "annual report not available — confirm manually".

**Checked**: Bolagsverket has no public open API for company/annual-report data — the site
is bot-protected and the register/reports need authorised access or payment. This is a
real limit, not a missing configuration, so the status stays `Unavailable`.

## 5. Region Jämtland Härjedalen — no public API

Also checked: the region's decision portal (`diariet.regionjh.se`) and meeting system
(`forum.regionjh.se`) are reachable but expose **no public JSON API** for decisions. The
complete recipient list genuinely needs a Nyps export request (`region@regionjh.se`).
The committed seed JSON with source links is the honest, best-available answer — status
`Fallback`, not a fake `Live`.

---

## Confidence vocabulary (used everywhere)

| Value | Meaning |
|---|---|
| `confirmed` | Official decision document exists (linked) |
| `reported` | Reported by media / agenda, decision not retrieved |
| `unverified` | Case title only — outcome unknown |
| `unknown` | Data missing |

**Absence of a record does not mean the business never received funding.**
