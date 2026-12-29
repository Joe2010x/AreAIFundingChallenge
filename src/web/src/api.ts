import type {
  BusinessesResponse,
  Overview,
  Roadmap,
  RoadmapsResponse,
} from './types'

// Note: the source-status report is fetched directly by the SourcesPanel component.

const base = import.meta.env.VITE_API_BASE ?? ''

async function get<T>(path: string): Promise<T> {
  const res = await fetch(base + path)
  if (!res.ok) throw new Error(`${path} -> ${res.status}`)
  return (await res.json()) as T
}

async function post<T>(path: string, body: unknown): Promise<T> {
  const res = await fetch(base + path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json; charset=utf-8' },
    body: JSON.stringify(body),
  })
  if (!res.ok) throw new Error(`${path} -> ${res.status}`)
  return (await res.json()) as T
}

export const api = {
  overview: () => get<Overview>('/api/dashboard/overview'),
  businesses: () => get<BusinessesResponse>('/api/businesses'),
  roadmaps: () => get<RoadmapsResponse>('/api/roadmaps'),
  roadmap: (orgNumber: string) => get<Roadmap>(`/api/roadmap/${encodeURIComponent(orgNumber)}`),
  explain: (profile: unknown, opportunityId: string) =>
    post<{ text: string; source: string; model: string | null }>('/api/assistant/explain', {
      profile,
      opportunityId,
    }),
  draft: (profile: unknown, opportunityId: string) =>
    post<{ text: string; source: string; model: string | null }>('/api/assistant/draft', {
      profile,
      opportunityId,
    }),
}

export function sek(value: number | null | undefined): string {
  if (value === null || value === undefined) return '—'
  return value.toLocaleString('sv-SE') + ' SEK'
}
