import type {
  AreContext,
  BusinessesResponse,
  Opportunity,
  Overview,
  Roadmap,
  RoadmapsResponse,
  SourceStatusResponse,
} from './types'

const base = import.meta.env.VITE_API_BASE ?? ''

/** True once any request has fallen back to the committed snapshot. */
let usingSnapshot = false
export function isUsingSnapshot(): boolean {
  return usingSnapshot
}

/**
 * True when the app is talking to a static snapshot (GitHub Pages) rather than a
 * live API. Read-only demo mode: there is no backend for the AI assistant.
 */
export function isStaticMode(): boolean {
  return base === '' && usingSnapshot
}

/**
 * Paths that have a committed static snapshot (public/api-snapshot/*.json).
 * GitHub Pages has no backend, so these keep the demo pages populated with the
 * same numbers the API returns — clearly labelled as a snapshot in the UI.
 */
const SNAPSHOTS: Record<string, string> = {
  '/api/dashboard/overview': 'overview',
  '/api/dashboard/context': 'context',
  '/api/businesses': 'businesses',
  '/api/opportunities': 'opportunities',
  '/api/roadmaps': 'roadmaps',
  '/api/status/sources': 'sources',
}

async function fetchSnapshot(key: string): Promise<unknown> {
  const url = `${import.meta.env.BASE_URL}api-snapshot/${key}.json`
  const res = await fetch(url)
  if (!res.ok) throw new Error(`snapshot ${key} -> ${res.status}`)
  return res.json()
}

/** Maps an API path to a snapshot key, including per-business roadmap files. */
function snapshotKeyFor(path: string): string | null {
  if (SNAPSHOTS[path]) return SNAPSHOTS[path]

  const roadmap = /^\/api\/roadmap\/(.+)$/.exec(path)
  if (roadmap) {
    // `556000-0001` -> `roadmap-556000-0001` (matches the generated file name)
    const safe = decodeURIComponent(roadmap[1]).replace(/[^0-9A-Za-z-]/g, '_')
    return `roadmap-${safe}`
  }

  return null
}

async function get<T>(path: string): Promise<T> {
  try {
    const res = await fetch(base + path)
    if (!res.ok) throw new Error(`${path} -> ${res.status}`)
    return (await res.json()) as T
  } catch (err) {
    const key = snapshotKeyFor(path)
    if (!key) throw err

    // No API reachable — serve the committed snapshot instead of an error page.
    usingSnapshot = true
    return (await fetchSnapshot(key)) as T
  }
}

/** Response shape for the AI assistant endpoints (explain / draft). */
export interface AssistantReply {
  opportunityId?: string
  text: string
  source: string
  model: string | null
  disclaimer?: string
  /** Set when the static build has no backend to answer this call. */
  note?: string
}

async function post<T>(path: string, body: unknown): Promise<T> {
  try {
    const res = await fetch(base + path, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json; charset=utf-8' },
      body: JSON.stringify(body),
    })
    if (!res.ok) throw new Error(`${path} -> ${res.status}`)
    return (await res.json()) as T
  } catch (err) {
    // GitHub Pages has no backend, so the AI assistant cannot answer. Rather than
    // surfacing "Failed to fetch" we return a labelled note: a demo must never
    // pretend an explanation came from somewhere.
    usingSnapshot = true
    return {
      text: '',
      source: 'unavailable',
      model: null,
      note:
        'This is the static GitHub Pages build — there is no API behind it. ' +
        'AI explanations and application drafts need the full deployment ' +
        '(Docker Compose or Azure Container Apps). The rule results above are ' +
        'still the real ones computed by the engine.',
    } as T
  }
}

export const api = {
  overview: () => get<Overview>('/api/dashboard/overview'),
  context: () => get<AreContext>('/api/dashboard/context'),
  businesses: () => get<BusinessesResponse>('/api/businesses'),
  roadmaps: () => get<RoadmapsResponse>('/api/roadmaps'),
  roadmap: (orgNumber: string) => get<Roadmap>(`/api/roadmap/${encodeURIComponent(orgNumber)}`),
  opportunities: () => get<{ opportunities: Opportunity[] }>('/api/opportunities'),
  sourceStatus: () => get<SourceStatusResponse>('/api/status/sources'),
  explain: (profile: unknown, opportunityId: string) =>
    post<AssistantReply>('/api/assistant/explain', {
      profile,
      opportunityId,
    }),
  draft: (profile: unknown, opportunityId: string) =>
    post<AssistantReply>('/api/assistant/draft', {
      profile,
      opportunityId,
    }),
}

export function sek(value: number | null | undefined): string {
  if (value === null || value === undefined) return '—'
  return value.toLocaleString('sv-SE') + ' SEK'
}
