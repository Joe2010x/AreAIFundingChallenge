import { useEffect, useState } from 'react'
import { sek } from '../api'
import type { FundingType, Opportunity } from '../types'
import {
  Disclaimer,
  ErrorBox,
  Loading,
  SectionTitle,
  SourceLink,
  StatusBadge,
} from '../components/Badges'

const DISCLAIMER =
  'Guidance only — not an official funding decision. Always verify eligibility, deadlines and open/closed status with the funding provider.'

export function Opportunities() {
  const [items, setItems] = useState<Opportunity[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [type, setType] = useState<FundingType | 'All'>('All')
  const [onlyOpen, setOnlyOpen] = useState(true)

  useEffect(() => {
    fetch('/api/opportunities')
      .then((r) => r.json())
      .then((d: { opportunities: Opportunity[] }) => setItems(d.opportunities))
      .catch((e: Error) => setError(e.message))
  }, [])

  if (error) return <ErrorBox message={error} />
  if (!items) return <Loading label="Loading the funding catalogue" />

  const filtered = items
    .filter((o) => type === 'All' || o.fundingType === type)
    .filter((o) => !onlyOpen || o.status === 'Open' || o.status === 'ClosingSoon')

  return (
    <div className="page">
      <header className="page-head">
        <h1>Funding opportunities</h1>
        <p className="lede">
          Grants, loans and tax relief available to businesses in Åre and Jämtland.
        </p>
      </header>

      <div className="filters">
        {(['All', 'Grant', 'Loan', 'TaxRelief'] as const).map((t) => (
          <button
            key={t}
            className={type === t ? 'chip chip-active' : 'chip'}
            onClick={() => setType(t)}
          >
            {t === 'All' ? 'All types' : t === 'TaxRelief' ? 'Tax relief' : t + 's'}
          </button>
        ))}
        <label className="toggle">
          <input
            type="checkbox"
            checked={onlyOpen}
            onChange={(e) => setOnlyOpen(e.target.checked)}
          />
          Open only
        </label>
      </div>

      <section className="card">
        <SectionTitle>{filtered.length} opportunities</SectionTitle>
        <ul className="opp-cards">
          {filtered.map((o) => (
            <li key={o.id} className="opp-card">
              <div className="opp-card-head">
                <h3>{o.name}</h3>
                <StatusBadge value={o.status} />
              </div>
              <div className="tiny">{o.provider}</div>
              <p>{o.description}</p>
              <div className="opp-meta">
                <span className="pill">{o.fundingType === 'TaxRelief' ? 'Tax relief' : o.fundingType}</span>
                {o.amountMaxSek !== null && (
                  <span className="pill">up to {sek(o.amountMaxSek)}</span>
                )}
                <span className="pill">
                  {o.deadline ? `deadline ${o.deadline}` : 'continuous'}
                </span>
                {o.lastVerified && <span className="pill">verified {o.lastVerified}</span>}
              </div>
              <SourceLink url={o.officialUrl} />
            </li>
          ))}
        </ul>
      </section>

      <Disclaimer text={DISCLAIMER} />
    </div>
  )
}
