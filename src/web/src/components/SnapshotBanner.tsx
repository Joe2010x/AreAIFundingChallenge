import { useEffect, useState } from 'react'
import { isUsingSnapshot } from '../api'

/**
 * Shown when the app is running without a reachable API and is serving the
 * committed snapshot instead. A demo must never present a snapshot as live data.
 */
export function SnapshotBanner() {
  const [snapshot, setSnapshot] = useState(false)

  useEffect(() => {
    // The flag is set when a request falls back; poll briefly so the banner
    // appears as soon as that happens.
    const check = () => setSnapshot(isUsingSnapshot())
    check()
    const id = window.setInterval(check, 1000)
    return () => window.clearInterval(id)
  }, [])

  if (!snapshot) return null

  return (
    <div className="snapshot-banner" role="status">
      <strong>Static snapshot.</strong> No API is reachable, so these pages are showing the
      committed demo snapshot from <code>public/api-snapshot/</code>. The numbers are real
      (generated from the API) but they do not update — run the API for live data. The AI
      assistant (explanations and application drafts) is disabled in this build; it needs
      the full deployment (Docker Compose or Azure Container Apps).
    </div>
  )
}
