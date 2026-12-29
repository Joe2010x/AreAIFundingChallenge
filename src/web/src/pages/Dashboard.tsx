import { useEffect, useState } from 'react'
import { api, sek } from '../api'
import type { AreContext, Overview } from '../types'
import { Disclaimer, ErrorBox, Loading, SectionTitle } from '../components/Badges'

export function Dashboard() {
  const [overview, setOverview] = useState<Overview | null>(null)
  const [context, setContext] = useState<AreContext | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    api.overview().then(setOverview).catch((e: Error) => setError(e.message))
    // Context is optional: if it does not answer the section is simply omitted.
    api
      .context()
      .then(setContext)
      .catch(() => setContext(null))
  }, [])

  if (error) return <ErrorBox message={error} />
  if (!overview) return <Loading label="Loading the Åre funding overview" />

  const maxTotal = Math.max(...overview.supportBreakdown.map((s) => s.totalSek), 1)

  return (
    <div className="page">
      <header className="page-head">
        <h1>Åre Business Funding Overview</h1>
        <p className="lede">
          The local funding landscape, read from existing public data — no questionnaire required.
        </p>
      </header>

      <div className="stat-grid">
        <StatCard
          label="Confirmed regional business support, 2025"
          value={sek(overview.confirmedSupport2025Sek)}
          note={`${overview.confirmedSupport2025AwardDecisions} award decisions, not unique businesses`}
          accent
        />
        <StatCard
          label="Businesses with a workplace in Åre"
          value={overview.businessCount.toLocaleString('sv-SE')}
          note={`${overview.workplaceCount} workplaces · municipality ${overview.municipalityCode}`}
        />
        <StatCard
          label="Open opportunities in the catalogue"
          value={overview.opportunitiesOpen.toLocaleString('sv-SE')}
          note={`${overview.unverifiedCases} historical cases still unverified`}
        />
        <StatCard
          label="Published individual decisions (2025)"
          value={overview.publishedIndividualDecisions.toLocaleString('sv-SE')}
          note="A verified but incomplete sample"
        />
      </div>

      <section className="card">
        <SectionTitle>Where the 2025 support went</SectionTitle>
        <div className="bars">
          {overview.supportBreakdown.map((s) => (
            <div className="bar-row" key={s.supportType}>
              <div className="bar-label">{s.supportType}</div>
              <div className="bar-track">
                <div className="bar-fill" style={{ width: `${(s.totalSek / maxTotal) * 100}%` }} />
              </div>
              <div className="bar-value">{sek(s.totalSek)}</div>
            </div>
          ))}
        </div>
        <div className="note-box">
          <strong>Read the caveat.</strong> {overview.sourceNote}
        </div>
      </section>

      {(context?.employment || context?.unemployment) && (
        <section className="card">
          <SectionTitle>Åre context — live municipal statistics</SectionTitle>
          <p className="muted">
            Open-data figures fetched live from SCB / Kolada. Every value is labelled with its
            period and source; a figure that did not answer is left out rather than guessed.
          </p>
          <div className="stat-grid">
            {context?.employment && (
              <StatCard
                label="Employed in Åre (BAS)"
                value={context.employment.value.toLocaleString('sv-SE')}
                note={`${context.employment.period} · ${context.employment.source}`}
              />
            )}
            {context?.unemployment && context.unemployment.value !== null && (
              <StatCard
                label="Unemployment, share (%)"
                value={context.unemployment.value.toLocaleString('sv-SE')}
                note={`${context.unemployment.period} · ${context.unemployment.source}`}
              />
            )}
          </div>
          {context?.unemployment?.title && (
            <div className="note-box">
              <strong>Unemployment definition.</strong> {context.unemployment.title}
            </div>
          )}
        </section>
      )}

      <Disclaimer text={overview.disclaimer} />
    </div>
  )
}

function StatCard(props: {
  label: string
  value: string
  note: string
  accent?: boolean
}) {
  return (
    <div className={`stat-card ${props.accent ? 'stat-accent' : ''}`}>
      <div className="stat-label">{props.label}</div>
      <div className="stat-value">{props.value}</div>
      <div className="stat-note">{props.note}</div>
    </div>
  )
}
