import { useState } from 'react'
import { Dashboard } from './pages/Dashboard'
import { Opportunities } from './pages/Opportunities'
import { Roadmaps } from './pages/Roadmaps'
import { RoadmapDetail } from './pages/RoadmapDetail'
import { SourcesPanel } from './components/SourcesPanel'
import { SnapshotBanner } from './components/SnapshotBanner'

type View =
  | { name: 'dashboard' }
  | { name: 'roadmaps' }
  | { name: 'roadmap'; orgNumber: string }
  | { name: 'opportunities' }

export default function App() {
  const [view, setView] = useState<View>({ name: 'dashboard' })

  const isRoadmaps = view.name === 'roadmaps' || view.name === 'roadmap'

  return (
    <div className="app">
      <nav className="nav">
        <div className="brand">
          <span className="brand-mark">▲</span> Åre Funding Intelligence
        </div>
        <div className="nav-links">
          <button
            className={view.name === 'dashboard' ? 'nav-link active' : 'nav-link'}
            onClick={() => setView({ name: 'dashboard' })}
          >
            Overview
          </button>
          <button
            className={isRoadmaps ? 'nav-link active' : 'nav-link'}
            onClick={() => setView({ name: 'roadmaps' })}
          >
            Roadmaps
          </button>
          <button
            className={view.name === 'opportunities' ? 'nav-link active' : 'nav-link'}
            onClick={() => setView({ name: 'opportunities' })}
          >
            Opportunities
          </button>
        </div>
      </nav>

      <main>
        <SnapshotBanner />
        <SourcesPanel />
        {view.name === 'dashboard' && <Dashboard />}
        {view.name === 'roadmaps' && (
          <Roadmaps onOpen={(orgNumber) => setView({ name: 'roadmap', orgNumber })} />
        )}
        {view.name === 'roadmap' && (
          <RoadmapDetail
            orgNumber={view.orgNumber}
            onBack={() => setView({ name: 'roadmaps' })}
          />
        )}
        {view.name === 'opportunities' && <Opportunities />}
      </main>

      <footer className="footer">
        Åre Funding Intelligence · Smart Åre Hackathon · Guidance only, never an official funding
        decision.
      </footer>
    </div>
  )
}
