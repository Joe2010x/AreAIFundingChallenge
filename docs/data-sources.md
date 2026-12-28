# Data sources

## 1. SCB Företagsregistret (business register)

- **What we use**: companies and workplaces with a **workplace** in municipality
  **2321 (Åre)**, legal form **AB (limited company)**.
- **Important**: registered address ≠ workplace address. We filter on **workplace**
  location, per the brief.
- **Access**: live API, with a committed CSV fallback so the demo survives a network
  failure. `SCB_MODE=auto` = try live, fall back to CSV, and record which was used in the
  response (`dataSource: "scb-live" | "scb-csv"`).

> The exact SCB API query path/fields are read from SCB's own API documentation before the
> client is finalised. We do not assume filter combinations that the documented API does
> not support — if a filter cannot be expressed, the client falls back to the CSV path.

**Fallback file**: `data/seed/scb_are_workplaces.csv`

Columns: `org_number, company_name, legal_form, municipality_code, workplace_id, sni_code, address, employees`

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

---

## Confidence vocabulary (used everywhere)

| Value | Meaning |
|---|---|
| `confirmed` | Official decision document exists (linked) |
| `reported` | Reported by media / agenda, decision not retrieved |
| `unverified` | Case title only — outcome unknown |
| `unknown` | Data missing |

**Absence of a record does not mean the business never received funding.**
