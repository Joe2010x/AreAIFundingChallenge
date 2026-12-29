import { useEffect, useState } from 'react'
import { api } from '../api'
import type { RoadmapsResponse } from '../types'
import { Disclaimer, ErrorBox, Loading, SectionTitle } from '../components/Badges'

export function Roadmaps({ onOpen }: { onOpen: (orgNumber: string) => void }) {
  const [data, setData] = useState<RoadmapsResponse | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    api.roadmaps().then(setData).catch((e: Error) => setError(e.message))
  }, [])

  if (error) return <ErrorBox message={error} />
  if (!data) return <Loading label="Building a funding roadmap for every business in Åre" />

  return (
    <div className="page">
      <header className="page-head">
        <h1>Funding roadmaps</h1>
        <p className="lede">
          Every business with a workplace in Åre, scanned automatically. Pick one to see its roadmap.
        </p>
        <p className="meta">
          Source: {data.dataSource === 'scb-live' ? 'SCB live API' : 'SCB CSV fallback'} ·{' '}
          {data.count} businesses
          {data.warning ? ` · ${data.warning}` : ''}
        </p>
      </header>

      <section className="card">
        <SectionTitle>The register</SectionTitle>
        <div className="table-wrap">
          <table className="table">
            <thead>
              <tr>
                <th>Business</th>
                <th>Org. number</th>
                <th>Industry</th>
                <th className="num">Employees</th>
                <th className="num">Available now</th>
                <th>Top match</th>
              </tr>
            </thead>
            <tbody>
              {data.roadmaps.map((r) => (
                <tr key={r.orgNumber} onClick={() => onOpen(r.orgNumber)} className="clickable">
                  <td className="strong">{r.companyName}</td>
                  <td className="mono">{r.orgNumber}</td>
                  <td>{r.industry || '—'}</td>
                  <td className="num">{r.employees ?? '—'}</td>
                  <td className="num">{r.availableNow}</td>
                  <td>
                    {r.topMatch ? (
                      <span>
                        {r.topMatch.name}{' '}
                        <span className="pill">
                          {r.topMatch.score}% · {r.topMatch.eligibility}
                        </span>
                      </span>
                    ) : (
                      '—'
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <Disclaimer text={data.disclaimer} />
    </div>
  )
}
