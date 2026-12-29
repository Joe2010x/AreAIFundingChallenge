# Deployment

The goal is simple: **a link your teammates and the demo audience can open.**

There are three ways to get there. They all use the same `docker-compose.yml`.

## Option A — a single VM (recommended once the hackathon is over)

Any small Linux VM with Docker (Evroc, Hetzner, a university box):

```bash
git clone https://github.com/Joe2010x/AreAIFundingChallenge.git
cd AreAIFundingChallenge

cp .env.example .env
# edit .env -> set AI_API_KEY

docker compose up -d --build
```

- Web: `http://<server-ip>:8080`
- API: `http://<server-ip>:5080`

Put Caddy or nginx in front for TLS (a 3-line `Caddyfile`: `reverse_proxy localhost:8080`).

## Option B — Railway / Render / Fly (fastest for the demo window)

1. Create a project from the GitHub repo.
2. Point it at `docker-compose.yml` (Railway and Render both read it).
3. Add the environment variables from `.env.example`, in particular `AI_API_KEY`.
4. Get a public URL, share it with the team.

This is the least-friction path while the hackathon is running: push → URL.

## Option D — GitHub Container Registry (CI-built images, no account needed)

`.github/workflows/deploy.yml` builds both images on every push to `main` and publishes
them to GHCR. **No extra secrets**: it uses the automatic `GITHUB_TOKEN`.

```bash
# on any machine with Docker
docker login ghcr.io                       # PAT with read:packages
docker run -d -p 5080:8080 \
  -e AI_API_KEY=<your key> \
  ghcr.io/joe2010x/areaifundingchallenge-api:latest
docker run -d -p 8080:80 \
  -e API_UPSTREAM=host.docker.internal:5080 \
  ghcr.io/joe2010x/areaifundingchallenge-web:latest
# -> http://localhost:8080
```

Images are tagged `latest` and `sha-<commit>`.

The web image proxies `/api` to `${API_SCHEME}://${API_UPSTREAM}` (defaults: `http` +
`api:8080`, the docker-compose service). `API_UPSTREAM` is a **host:port without a
scheme** and `API_SCHEME` is `http` or `https`. Set both when the containers are not on
one compose network — for Azure Container Apps that is `API_SCHEME=https` +
`API_UPSTREAM=<api-fqdn>:443` (see Option F).

## Option C — Vercel (web) + any API host

- Web: Vercel, root directory `src/web`, build `npm run build`, output `dist`.
  Set `VITE_API_BASE` to the API's public URL.
- API: any container host (Fly, Render, a VM).

Use this if you want the prettiest web link with the least effort.

## Option E — GitHub Pages (static read-only demo, zero cost)

`.github/workflows/pages.yml` publishes the React frontend to GitHub Pages:

```
https://joe2010x.github.io/AreAIFundingChallenge/
```

**Enable it once by hand:** Settings → Pages → **Source: "GitHub Actions"**.
The build job succeeds either way, but `deploy` fails with
`Failed to create deployment (status: 404) ... Ensure GitHub Pages has been enabled`
until that switch is on. (Public repo required on GitHub Free.)

### What the static build can and cannot do

| | |
|---|---|
| **Works** | Overview, Roadmaps, a Roadmap, Opportunities, and the sources banner — served from the committed snapshots in `src/web/public/api-snapshot/` (overview, businesses, opportunities, roadmaps + one file per business, sources). The numbers are the same ones the API returns. |
| **Does not work** | The AI assistant (`POST /api/assistant/explain` and `/draft`) needs a backend. The UI shows a labelled *"AI assistant unavailable"* note — it no longer surfaces a raw network error. |
| **Labelling** | A "Static snapshot" banner appears at the top, and the AI panel says the rule results are still the real ones computed by the engine. |

For a demo that needs the AI panel, use the container options (A–D) or Azure
Container Apps (Option F, below).

### Refreshing the snapshots

`src/web/public/api-snapshot/*.json` is committed. Regenerate a file by running the API
locally and saving its response, e.g. for `businesses.json`:

```bash
dotnet run --project src/FundingAssistant.Api --urls http://localhost:5080
curl http://localhost:5080/api/businesses > src/web/public/api-snapshot/businesses.json
```

---

## Option F — Azure Container Apps (full demo, scales to zero)

Two container apps in one environment, both pulling the public GHCR images:

```
aca web (nginx :80)  ──/api/*──►  aca api (dotnet :8080)
```

The browser only talks to the web app; its nginx proxies `/api/` to
`${API_SCHEME}://${API_UPSTREAM}`, which the workflow sets to `https` + the API's ACA
FQDN with an explicit `:443` (nginx requires a port; `https://host` alone fails with
`invalid port in upstream`). That differs from the compose default (`http` +
`api:8080`) — see `src/web/nginx.conf`.

### Run it

1. Create a service principal and save its JSON as the `AZURE_CREDENTIALS` repository
   secret (Contributor on the subscription or on the target resource group):

   ```bash
   az ad sp create-for-rbac --name are-funding-github \
     --role contributor --scopes /subscriptions/<subscription-id> \
     --sdk-auth
   ```

   (`--sdk-auth` still works with `azure/login@v2`; if your tenant prefers OIDC,
   use `azure/login@v2` with `client-id` / `tenant-id` / `subscription-id` instead and
   drop the `creds:` input.)

2. Optionally add `AZURE_AI_API_KEY` (2Hero key) as a repository secret — or pass it as
   the `api_key` input on a run. Without it the API answers with deterministic templates.

3. **Push to `main` → it deploys automatically.** The `Azure Container Apps` workflow is
   triggered by the `Deploy` workflow finishing (`workflow_run`), so every push that
   publishes new images also redeploys ACA with the immutable `sha-<commit>` tag. You can
   still run it by hand: Actions → **Azure Container Apps** → Run workflow. Inputs:
   `resource_group` (default `rg-are-funding-demo`), `location` (default
   `swedencentral`), `image_tag` (default `latest`), `api_key`, `delete_env`.

The run creates the resource group (if missing), the environment, the API app (with
`SCB_MODE=auto`, `KOLADA_MODE=auto` and `KOLADA_API_BASE=https://api.kolada.se/v3`), then
the web app, and prints both URLs in the step summary.

### Azure Container Apps — cost guardrails

- **Scale to zero is the default here**: both apps use `--min-replicas 0
  --max-replicas 1`. Idle time costs nothing; the monthly free grant (180,000 vCPU-s,
  360,000 GiB-s, 2,000,000 requests) covers a demo.
- **No Azure Container Registry** — the images are pulled from public GHCR, so the
  ~5 USD/month Basic registry fee is avoided. (`az containerapp` accepts a public image
  reference without registry credentials.)
- **The ACA *environment* has a small base charge** even with zero replicas. Stopping
  an app is not enough to stop all cost — **delete the resource group** when the demo
  is over:

  ```bash
  az group delete -n rg-are-funding-demo --yes --no-wait
  ```

  (or re-run the workflow with `delete_env` ticked).
- **Put a budget on it**: Portal → Cost Management → Budgets → add a budget (e.g.
  5 USD) with an email alert. It is free and is the reliable backstop.
- **`AI_API_KEY` billing is on the 2Hero side**, not on the Azure bill.
- App Service has a known trap: a **stopped** app on a paid plan is still billed.
  That is one reason this option uses Container Apps (delete = stop) rather than App
  Service.

---

## What the containers do

| Service | Port | Notes |
|---|---|---|
| `api` | 8080 → 5080 | ASP.NET Core 9. Reads `data/seed` from the image. |
| `web` | 80 → 8080 | nginx serving the Vite build, proxying `/api` to `api`. |

The web container proxies `/api/*` to `api:8080`, so the browser only ever talks to one
origin — no CORS surprises in production.

## API keys and credentials — the complete inventory

**Nothing here is required to run the demo.** The app starts with no keys at all and
reports what it is substituting. This table is the shopping list, not a prerequisite.

| Source | Env var | Needed? | What it unlocks | Where to get it |
|---|---|---|---|---|
| **AI explanations + drafts** (2Hero / DeepSeek) | `AI_API_KEY` | **Optional — the one worth getting** | Natural-language "why this matches" and application drafts | https://models.2hero.dev |
| **SCB Företagsregistret** | `SCB_API_BASE` (+ `SCB_MODE`) | Optional — SCB open data needs **no key** | Calls the SCB open data API (FDB table + BAS employment) instead of the committed CSV | https://www.scb.se/vara-tjanster/oppna-data/ |
| **Kolada** (RKA municipal statistics) | `KOLADA_API_BASE` (+ `KOLADA_MODE`) | Optional — **no key** | Åre (2321) context: unemployment KPI etc. | https://www.kolada.se/ |
| **Bolagsverket** (annual reports) | `BOLAGSVERKET_API_KEY` | **Not available** — requires authorised access or payment | Would enrich company profiles with annual-report data | https://bolagsverket.se/ |
| **Region Jämtland Härjedalen** (full recipient list) | `REGIONJH_NYPS_KEY` | Not available online | Complete Beviljat export for 2321 | Request via `region@regionjh.se` |
| **Database** | `PG_CONNECTION` | Optional | Persistence instead of the in-memory seed store | any Postgres |

### What happens without each key

| If this is missing | The app… | Reported as |
|---|---|---|
| `AI_API_KEY` | returns deterministic templates for explanations and drafts — same facts and rule results, plainer wording | `Fallback` |
| SCB live not configured | reads `data/seed/scb_are_workplaces.csv` | `Fallback` |
| SCB API unreachable | reports it and serves the CSV export | `Degraded` |
| Kolada off/unreachable | omits the Åre context numbers rather than guessing | `Fallback` |
| Bolagsverket | shows "annual report not available — confirm manually" | `Unavailable` |
| Region JH Nyps | uses the committed decision seed data with source links | `Fallback` |

### See it for yourself

```bash
curl http://localhost:5080/api/status/sources
```

Returns every source with `state` (`Live` / `Fallback` / `Degraded` / `Unavailable`),
the `requiredEnvVar`, a sentence explaining the substitution, and the fallback in use.

**The UI shows the same thing**: a banner at the top of every page —
*"N of M sources are not live"* — which expands into the per-source detail. That is
deliberate: a demo must never present fallback data as live.

After pasting a key into `.env`, restart the API and the state flips to `Live`.

## Environment variables

See `.env.example` for the full annotated list. The essentials:

| Variable | Purpose |
|---|---|
| `AI_API_KEY` | Enables AI explanations/drafts. Without it: deterministic templates. |
| `AI_BASE_URL` | Defaults to `https://models.2hero.dev/v1` |
| `AI_MODEL` | Defaults to `deepseek-ai/DeepSeek-V4.1-Flash-1214` |
| `SCB_MODE` | `auto` (try live, fall back to CSV), `live`, or `csv` |
| `SCB_API_BASE` | SCB open data folder (POST to `{base}/FDBR07N`), default `.../NV/NV0101` |
| `KOLADA_MODE` | `auto` (default) or `off` — disable the Kolada live probe |
| `KOLADA_API_BASE` | Defaults to `https://api.kolada.se/v3` |
| `FUNDING_SEED_DIR` | Set by the API Dockerfile to `/app/data/seed` |

## No Docker locally?

Docker is **not installed on the development machine**, so the compose file was authored
and is validated by CI (`docker compose config` + both image builds run on GitHub
Actions). To run locally without Docker:

```bash
# API
dotnet run --project src/FundingAssistant.Api --urls http://localhost:5080

# Web
cd src/web
npm install
npm run dev        # http://localhost:5173, proxies /api to 5080
```

## MCP server

The MCP server is a stdio process — no container needed. Run it directly:

```bash
dotnet run --project src/FundingAssistant.Mcp
```

Point any MCP client at that command. Example client config:

```json
{
  "mcpServers": {
    "are-funding-intelligence": {
      "command": "dotnet",
      "args": ["run", "--project", "src/FundingAssistant.Mcp"]
    }
  }
}
```

## Health check

```bash
curl http://localhost:5080/api/health
```

Returns counts plus `scbMode` and `aiConfigured` — the fastest way to see whether a
deployment is wired up.
