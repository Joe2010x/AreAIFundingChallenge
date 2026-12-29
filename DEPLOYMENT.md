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

## Environment variables

See `.env.example`. The ones that matter in production:

| Variable | Purpose |
|---|---|
| `AI_API_KEY` | **Required for AI explanations/drafts.** Without it the API falls back to deterministic templates. |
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
