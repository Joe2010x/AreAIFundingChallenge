# Challenge brief (verbatim)

**SMART ÅRE HACKATHON · CHALLENGE — Find the right support: grants, loans and tax relief**

> How might we make sure no business in Åre misses funding it could have had?

## The problem

Grants, loans and tax relief for rural businesses are spread across Skatteverket,
Tillväxtverket, the region, Almi, Leader, Jordbruksverket and the municipality. Each has
its own website, vocabulary and deadlines.

One example: employers in Åre can **deduct 10 % of the base for employer contributions,
up to SEK 7,100 a month**. You have to know the rule exists to use it.

The money is there, but nobody has time to look for it.

## Who it is for

Small businesses and start-ups without administrative staff, and the associations and
village groups that apply for local funds.

## Where this could go

- **Support that finds you.** A business describes itself once and is told the moment
  something fits.
- **Applying together.** Businesses and organisations that never met discover they could
  win a project as a team.
- **Every rural region.** The same engine reads the funding landscape of any municipality
  in Europe.

## To get you started — open data examples

- Tillväxtverket's open and planned calls
- Skatteverket's regional support
- Region Jämtland Härjedalen's business support
- The EU Funding and Tenders portal
- Almi, Leader and Jordbruksverket

## Ground rules

1. **Open, shareable information only**: no personal data, internal systems or trade secrets.
2. **Guidance, not a decision**: always point to the official source.
3. **Never present a closed call as open.**

**Challenge owner**: Åre kommun — contact during the hack: Christian Engene,
christian.engene@are.se

---

## Nina's challenge brief — AI Hackathon Challenge: Funding for Åre

> How might we ensure that no business in Åre misses funding it could be eligible for,
> **without requiring any input from the businesses themselves**?

Build an AI tool that automatically scans existing company data and funding records to
identify relevant opportunities.

### How it works

1. **Identify businesses.** Find companies and workplaces operating in Åre using the SCB
   Business Register API.
2. **Understand each business.** Analyse company information and available annual reports
   from Bolagsverket.
3. **Check previous grants.** Look up funding decisions in regional public records.
4. **Find potentially missed funding.** Use historical company data to assess which past
   grants each business might have qualified for.
5. **Match available funding.** Compare company profiles with grant criteria from Region
   Jämtland Härjedalen, Tillväxtverket and Verksamt.
6. **Map deadlines.** Create a calendar of application periods, deadlines and upcoming
   opportunities.
7. **Suggest applications.** Draft relevant applications and flag missing information.

### Why AI?

AI can read annual reports, interpret complex funding criteria and match businesses with
opportunities at scale, reducing extensive manual research.

**No questionnaires. No onboarding. No manual data entry from businesses.**

The initial scan uses existing, accessible data. Businesses only need to get involved
when a relevant opportunity requires confirmation or an application.

### Expected outcome

An automatically generated **funding roadmap for every business in Åre**: previous grants,
potentially missed opportunities, available funding, deadlines and suggested applications.

**Potential eligibility is not a funding decision.** Some company records may require
authorised access or payment, and missing information must be confirmed.

---

## How this plan answers the brief

| Brief requirement | Where it lives |
|---|---|
| No questionnaires | Roadmaps are generated from the SCB register; the profile form is optional |
| Identify businesses in Åre | `ScbClient` (live API, CSV fallback) → `Workplace` rows, municipality 2321 |
| Check previous grants | `FundingRecord` seed (confirmed 2025 decisions + unverified 2026 cases) |
| Potentially missed funding | `RoadmapBuilder` — past records vs. current criteria |
| Match available funding | `FundingOpportunity` + `EligibilityEvaluator` |
| Map deadlines | Deadline calendar from `FundingOpportunity.deadline` |
| Suggest applications | `ApplicationDraft` via DeepSeek, flagging missing info |
| Guidance, not a decision | Every result: `official_url`, `last_verified`, disclaimer |
| Never show closed as open | `status` computed in the engine, tested |
