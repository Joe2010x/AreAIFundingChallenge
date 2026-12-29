import type { Eligibility, OpportunityStatus } from '../types'

/**
 * Eligibility badge. The whole point: UNKNOWN must never look like "eligible".
 */
export function EligibilityBadge({ value }: { value: Eligibility }) {
  const label =
    value === 'Pass' ? 'Conditions met' : value === 'Fail' ? 'Not eligible' : 'Needs confirmation'

  return (
    <span className={`badge badge-elig-${value.toLowerCase()}`} title={detailFor(value)}>
      {label}
    </span>
  )
}

function detailFor(value: Eligibility): string {
  switch (value) {
    case 'Pass':
      return 'Every recorded requirement is met by the data we have.'
    case 'Fail':
      return 'At least one requirement is not met.'
    default:
      return 'Some data is missing — this must be confirmed with the funding provider.'
  }
}

export function StatusBadge({ value }: { value: OpportunityStatus }) {
  const label =
    value === 'Open'
      ? 'Open'
      : value === 'ClosingSoon'
        ? 'Closing soon'
        : value === 'Closed'
          ? 'Closed'
          : 'Needs verification'

  return <span className={`badge badge-status-${value.toLowerCase()}`}>{label}</span>
}

export function ScoreBadge({ score }: { score: number }) {
  return (
    <span className="score" title="Relevance score — not a probability of being awarded funding.">
      <strong>{score}</strong>
      <span className="score-unit">% match</span>
    </span>
  )
}

export function Loading({ label = 'Loading' }: { label?: string }) {
  return <div className="loading">{label}…</div>
}

export function ErrorBox({ message }: { message: string }) {
  return (
    <div className="error">
      <strong>Could not load.</strong> {message}
      <div className="hint">Is the API running on port 5080?</div>
    </div>
  )
}

export function SectionTitle({ children }: { children: React.ReactNode }) {
  return <h2 className="section-title">{children}</h2>
}

export function SourceLink({ url, label }: { url: string; label?: string }) {
  return (
    <a className="source-link" href={url} target="_blank" rel="noreferrer noopener">
      {label ?? 'Official source'} ↗
    </a>
  )
}

export function Disclaimer({ text }: { text: string }) {
  return <p className="disclaimer">{text}</p>
}
