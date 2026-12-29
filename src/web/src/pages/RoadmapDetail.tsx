import { useEffect, useState } from 'react'
import { api, sek } from '../api'
import type { Roadmap, RoadmapItemView } from '../types'
import {
  Disclaimer,
  EligibilityBadge,
  ErrorBox,
  Loading,
  ScoreBadge,
  SectionTitle,
  SourceLink,
  StatusBadge,
} from '../components/Badges'
import { ExplainPanel } from '../components/ExplainPanel'
import { ProfileEditor } from '../components/ProfileEditor'

export function RoadmapDetail({ orgNumber, onBack }: { orgNumber: string; onBack: () => void }) {
  const [roadmap, setRoadmap] = useState<Roadmap | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<RoadmapItemView | null>(null)

  useEffect(() => {
    setRoadmap(null)
    setError(null)
    api.roadmap(orgNumber).then(setRoadmap).catch((e: Error) => setError(e.message))
  }, [orgNumber])

  if (error) return <ErrorBox message={error} />
  if (!roadmap) return <Loading label="Building the roadmap" />

  const { profile } = roadmap

  return (
    <div className="page">
      <button className="back" onClick={onBack}>
        ← All roadmaps
      </button>

      <header className="page-head">
        <h1>{profile.companyName}</h1>
        <p className="lede">
          {profile.location} · {profile.industry || 'industry unknown'} ·{' '}
          {profile.employees !== null ? `${profile.employees} employees` : 'employees unknown'}
        </p>
        <p className="meta mono">{profile.orgNumber}</p>
      </header>

      <ProfileEditor profile={profile} />

      <div className="two-col">
        <section className="card">
          <SectionTitle>Available now ({roadmap.availableNow.length})</SectionTitle>

          {roadmap.availableNow.length === 0 && (
            <p className="empty">
              Nothing is currently open for this profile. Check the deadlines section next month.
            </p>
          )}

          <ul className="opp-list">
            {roadmap.availableNow.map((item) => (
              <li key={item.opportunity.id}>
                <button className="opp-row" onClick={() => setSelected(item)}>
                  <span className="opp-name">{item.opportunity.name}</span>
                  <span className="opp-provider">{item.opportunity.provider}</span>
                  <ScoreBadge score={item.match.score} />
                  <EligibilityBadge value={item.match.eligibility} />
                  <StatusBadge value={item.match.status} />
                </button>
              </li>
            ))}
          </ul>
        </section>

        <div className="side">
          <section className="card">
            <SectionTitle>Deadlines</SectionTitle>
            {roadmap.deadlines.length === 0 ? (
              <p className="empty">No deadline falls within the next 30 days.</p>
            ) : (
              <ul className="deadline-list">
                {roadmap.deadlines.map((d) => (
                  <li key={d.opportunityId}>
                    <span className="deadline-date">{d.deadline}</span>
                    <span>{d.name}</span>
                    <SourceLink url={d.officialUrl} label="Source" />
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="card">
            <SectionTitle>Past grants</SectionTitle>
            {roadmap.pastGrants.length === 0 ? (
              <p className="empty">
                No confirmed record found.{' '}
                <em>Absence does not mean the business never received funding.</em>
              </p>
            ) : (
              <ul className="grant-list">
                {roadmap.pastGrants.map((g) => (
                  <li key={g.id}>
                    <div>
                      <strong>{g.year}</strong> · {g.supportType} · {sek(g.amountSek)}
                    </div>
                    <div className="tiny">
                      <span className={`badge badge-elig-${g.confidence.toLowerCase()}`}>
                        {g.confidence}
                      </span>{' '}
                      <SourceLink url={g.sourceUrl} label="Decision" />
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="card">
            <SectionTitle>Possibly missed</SectionTitle>
            {roadmap.possiblyMissed.length === 0 ? (
              <p className="empty">Nothing flagged.</p>
            ) : (
              <ul className="grant-list">
                {roadmap.possiblyMissed.map((m) => (
                  <li key={m.opportunityId}>
                    <strong>{m.name}</strong>
                    <div className="tiny">{m.provider}</div>
                    <div className="tiny">{m.reason}</div>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      </div>

      {selected && (
        <ExplainPanel profile={profile} item={selected} onClose={() => setSelected(null)} />
      )}

      <Disclaimer text={roadmap.disclaimer} />
    </div>
  )
}
