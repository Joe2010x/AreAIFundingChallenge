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

The web image proxies `/api` to `API_UPSTREAM` (default `api:8080`, the docker-compose
service name). Set it when the containers are not on one compose network.

## Option C — Vercel (web) + any API host

- Web: Vercel, root directory `src/web`, build `npm run build`, output `dist`.
  Set `VITE_API_BASE` to the API's public URL.
- API: any container host (Fly, Render, a VM).

Use this if you want the prettiest web link with the least effort.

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
| **SCB Företagsregistret** | `SCB_API_BASE` (+ `SCB_MODE`) | Optional — SCB open data needs **no key** | Calls the SCB API instead of the committed CSV | https://www.scb.se/vara-tjanster/bestall-data-och-statistik/foretagsregistret/ |
| **Bolagsverket** (annual reports) | `BOLAGSVERKET_API_KEY` | **Not available** — requires authorised access or payment | Would enrich company profiles with annual-report data | https://bolagsverket.se/ |
| **Region Jämtland Härjedalen** (full recipient list) | `REGIONJH_NYPS_KEY` | Not available online | Complete Beviljat export for 2321 | Request via `region@regionjh.se` |
| **Database** | `PG_CONNECTION` | Optional | Persistence instead of the in-memory seed store | any Postgres |

### What happens without each key

| If this is missing | The app… | Reported as |
|---|---|---|
| `AI_API_KEY` | returns deterministic templates for explanations and drafts — same facts and rule results, plainer wording | `Fallback` |
| SCB live not configured | reads `data/seed/scb_are_workplaces.csv` | `Fallback` |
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
