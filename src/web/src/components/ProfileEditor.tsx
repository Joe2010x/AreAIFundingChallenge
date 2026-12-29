import { useEffect, useState } from 'react'
import type { Roadmap } from '../types'
import { useAutosave } from '../autosave'
import { SaveIndicator } from './SaveIndicator'
import { SectionTitle } from './Badges'

interface ProfileNotes {
  fundingPurpose: string
  projectDescription: string
}

/**
 * Per-business profile notes, autosaved as you type.
 *
 * The register gives us the company name, industry and employee count. The one
 * thing it cannot tell us is what the business wants to do — so that is the only
 * thing we ask, and we never make them press a button to keep it.
 */
export function ProfileEditor({ profile }: { profile: Roadmap['profile'] }) {
  const key = `profile-notes:${profile.orgNumber ?? profile.id}`

  const { value, setValue, state, savedAt, clear } = useAutosave<ProfileNotes>(key, {
    fundingPurpose: '',
    projectDescription: '',
  })

  // When the profile changes (different business), reset the local view.
  const [shownKey, setShownKey] = useState(key)
  useEffect(() => {
    if (shownKey !== key) setShownKey(key)
  }, [key, shownKey])

  const hasContent =
    value.fundingPurpose.trim().length > 0 || value.projectDescription.trim().length > 0

  return (
    <section className="card">
      <div className="card-head">
        <SectionTitle>Tell us what you want to do</SectionTitle>
        <SaveIndicator state={state} savedAt={savedAt} />
      </div>

      <p className="tiny">
        Optional — everything else is already filled in from the SCB register. This is saved
        automatically in your browser as you type.
      </p>

      <label className="field">
        <span className="field-label">Funding purpose</span>
        <input
          type="text"
          value={value.fundingPurpose}
          placeholder="e.g. energy-efficient heating"
          onChange={(e) =>
            setValue((prev) => ({ ...prev, fundingPurpose: e.target.value }))
          }
        />
      </label>

      <label className="field">
        <span className="field-label">Project description</span>
        <textarea
          rows={3}
          value={value.projectDescription}
          placeholder="What you want to invest in, and why."
          onChange={(e) =>
            setValue((prev) => ({ ...prev, projectDescription: e.target.value }))
          }
        />
      </label>

      {hasContent && (
        <button className="btn-ghost" onClick={clear}>
          Discard notes
        </button>
      )}
    </section>
  )
}
