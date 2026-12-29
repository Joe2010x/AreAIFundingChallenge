import type { AutosaveState } from '../autosave'

/**
 * The visible side of autosave: tells the user their typing is being kept.
 * No Save button anywhere — this is the only feedback needed.
 */
export function SaveIndicator({
  state,
  savedAt,
}: {
  state: AutosaveState
  savedAt: Date | null
}) {
  if (state === 'error') {
    return (
      <span className="save-ind save-error" role="status">
        Not saved — browser storage is unavailable
      </span>
    )
  }

  if (state === 'saving') {
    return (
      <span className="save-ind save-saving" role="status">
        Saving…
      </span>
    )
  }

  if (state === 'saved' && savedAt) {
    return (
      <span className="save-ind save-saved" role="status">
        Saved {savedAt.toLocaleTimeString('sv-SE', { hour: '2-digit', minute: '2-digit' })}
      </span>
    )
  }

  return null
}
