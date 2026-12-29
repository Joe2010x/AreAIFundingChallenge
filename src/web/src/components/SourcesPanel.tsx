import { useEffect, useState } from 'react'
import { api } from '../api'
import type { SourceStatus, SourceStatusResponse } from '../types'
import { Tooltip } from './Tooltip'

const STATE_LABEL: Record<SourceStatus['state'], string> = {
  Live: 'Live',
  Fallback: 'Fallback in use',
  Degraded: 'Degraded — fallback in use',
  Unavailable: 'Not available',
}

/**
 * Short, plain-language explanation of why a source is not live — derived from the
 * source's own state/message so it can never drift from the API's report.
 */
function whyNotLive(s: SourceStatus): string {
  switch (s.state) {
    case 'Fallback':
      return s.requiredEnvVar
        ? `Not configured yet (no ${s.requiredEnvVar}). The dataset it would fetch is being served from a bundled fallback instead.`
        : 'No public API is available for this source, so a bundled fallback is being served instead.'
    case 'Degraded':
      return 'The live API was configured but did not answer (network or query error), so the bundled fallback is being served.'
    case 'Unavailable':
      return 'This source cannot be integrated: it needs authorised access or payment, so nothing is substituted — the app shows it as unavailable rather than guessing.'
    default:
      return ''
  }
}

/** The fallback line for the tooltip, or a plain "nothing substituted" when there is none. */
function fallbackLine(s: SourceStatus): string {
  if (s.fallback) return `Fallback in use: ${s.fallback}`
  return 'No fallback — the value is shown as absent, never invented.'
}

/**
 * "What is missing" report. Every data source is listed with its state, the
 * environment variable that would enable it, and what is being used instead.
 *
 * This is deliberately visible: a demo must never present fallback data as live.
 *
 * Each non-live source carries a tooltip explaining *why* it is not live and *what*
 * fallback supplies its data, so the reason is one hover away in the summary banner.
 */
export function SourcesPanel() {
  const [sources, setSources] = useState<SourceStatus[] | null>(null)
  const [open, setOpen] = useState(false)

  useEffect(() => {
    api
      .sourceStatus()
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
      <div className="sources-summary-wrap">
        <button className="sources-summary" onClick={() => setOpen(!open)}>
          <span className="dot dot-fallback" />
          <strong>{notLive.length} of {sources.length} sources are not live</strong>
          <span className="sources-hint">
            {notLive.map((s) => s.key).join(', ')} — click for details
          </span>
          <span className="sources-chevron">{open ? '▲' : '▼'}</span>
        </button>

        {/* Summary tooltip: explains the concept and names the fallback for each source. */}
        <Tooltip
          label={
            <>
              <strong>What does "not live" mean?</strong>
              <span>
                A source is live only when its API is configured and actually answers. The
                others are listed below with the fallback supplying their data — nothing is
                shown as live unless it is.
              </span>
              <ul className="tooltip-list">
                {notLive.map((s) => (
                  <li key={s.key}>
                    <strong>{s.key}</strong> — {fallbackLine(s)}
                  </li>
                ))}
              </ul>
            </>
          }
        >
          <span className="source-help" aria-hidden="true">?</span>
        </Tooltip>
      </div>

      {open && (
        <ul className="sources-list">
          {sources.map((s) => (
            <li key={s.key} className={`source-row source-${s.state.toLowerCase()}`}>
              <div className="source-head">
                {s.isLive ? (
                  <span className="badge badge-source-live">{STATE_LABEL[s.state]}</span>
                ) : (
                  <Tooltip label={<NonLiveTooltip source={s} />}>
                    <span className={`badge badge-source-${s.state.toLowerCase()}`}>
                      {STATE_LABEL[s.state]}
                    </span>
                  </Tooltip>
                )}
                <strong>{s.name}</strong>
              </div>
              <p className="source-message">{s.message}</p>
              <div className="source-meta">
                {s.requiredEnvVar && (
                  <span className="pill mono">{s.requiredEnvVar}</span>
                )}
                {s.fallback && (
                  <Tooltip
                    label={
                      <>
                        <strong>Fallback supplying this source</strong>
                        <span>{s.fallback}</span>
                        <span>Used because: {s.message}</span>
                      </>
                    }
                  >
                    <span className="pill pill-with-help">using: {s.fallback}</span>
                  </Tooltip>
                )}
                {!s.fallback && !s.isLive && (
                  <Tooltip
                    label={
                      <>
                        <strong>No fallback</strong>
                        <span>
                          Nothing is substituted for this source — the app shows it as
                          unavailable rather than inventing data.
                        </span>
                      </>
                    }
                  >
                    <span className="pill pill-with-help">no fallback</span>
                  </Tooltip>
                )}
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

/** Tooltip body for a non-live source: why it is not live + what fallback is in use. */
function NonLiveTooltip({ source }: { source: SourceStatus }) {
  return (
    <>
      <strong>{source.name}</strong>
      <span>{whyNotLive(source)}</span>
      <span>{fallbackLine(source)}</span>
      {source.requiredEnvVar && (
        <span>
          Enable it with <code>{source.requiredEnvVar}</code>.
        </span>
      )}
    </>
  )
}
