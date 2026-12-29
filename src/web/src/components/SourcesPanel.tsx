import { useEffect, useState } from 'react'
import type { SourceStatus, SourceStatusResponse } from '../types'

const STATE_LABEL: Record<SourceStatus['state'], string> = {
  Live: 'Live',
  Fallback: 'Fallback in use',
  Degraded: 'Degraded — fallback in use',
  Unavailable: 'Not available',
}

/**
 * "What is missing" report. Every data source is listed with its state, the
 * environment variable that would enable it, and what is being used instead.
 *
 * This is deliberately visible: a demo must never present fallback data as live.
 */
export function SourcesPanel() {
  const [sources, setSources] = useState<SourceStatus[] | null>(null)
  const [open, setOpen] = useState(false)

  useEffect(() => {
    fetch('/api/status/sources')
      .then((r) => r.json())
      .then((d: SourceStatusResponse) => setSources(d.sources))
      .catch(() => setSources(null))
  }, [])

  if (!sources) return null

  const notLive = sources.filter((s) => !s.isLive)
  if (notLive.length === 0) {
    return (
      <div className="sources-ok">
        <span className="dot dot-live" /> All data sources are live.
      </div>
    )
  }

  return (
    <div className="sources">
      <button className="sources-summary" onClick={() => setOpen(!open)}>
        <span className="dot dot-fallback" />
        <strong>{notLive.length} of {sources.length} sources are not live</strong>
        <span className="sources-hint">
          {notLive.map((s) => s.key).join(', ')} — click for details
        </span>
        <span className="sources-chevron">{open ? '▲' : '▼'}</span>
      </button>

      {open && (
        <ul className="sources-list">
          {sources.map((s) => (
            <li key={s.key} className={`source-row source-${s.state.toLowerCase()}`}>
              <div className="source-head">
                <span className={`badge badge-source-${s.state.toLowerCase()}`}>
                  {STATE_LABEL[s.state]}
                </span>
                <strong>{s.name}</strong>
              </div>
              <p className="source-message">{s.message}</p>
              <div className="source-meta">
                {s.requiredEnvVar && (
                  <span className="pill mono">{s.requiredEnvVar}</span>
                )}
                {s.fallback && <span className="pill">using: {s.fallback}</span>}
                {s.credentialUrl && (
                  <a
                    className="source-link"
                    href={s.credentialUrl}
                    target="_blank"
                    rel="noreferrer noopener"
                  >
                    where to get it ↗
                  </a>
                )}
              </div>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
