import { useEffect, useState } from 'react'
import { Activity, AlertCircle, BrainCircuit, Clock3, Database, RefreshCw, Star } from 'lucide-react'
import { api, errorMessage } from './api'

const date = new Intl.DateTimeFormat('lt-LT', { dateStyle: 'medium', timeStyle: 'medium' })
const number = new Intl.NumberFormat('lt-LT', { maximumFractionDigits: 2 })
const percent = new Intl.NumberFormat('lt-LT', { style: 'percent', maximumFractionDigits: 2 })
const rate = (errors, total) => total ? percent.format(errors / total) : '—'

export default function AdminStatistics({ token }) {
  const [minutes, setMinutes] = useState(60)
  const [refresh, setRefresh] = useState(0)
  const [report, setReport] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const request = new AbortController()
    const timer = setInterval(() => setRefresh(n => n + 1), 60000)
    api(`/api/admin/statistics?minutes=${minutes}`, { token, signal: request.signal })
      .then(data => {
        if (request.signal.aborted) return
        setReport(data)
        setError('')
      })
      .catch(err => {
        if (request.signal.aborted) return
        if (err.status === 403) setReport(null)
        setError(err.status === 403 ? '403 · Statistiką gali peržiūrėti tik administratorius.' : errorMessage(err))
      })
      .finally(() => {
        if (!request.signal.aborted) setLoading(false)
      })
    return () => {
      clearInterval(timer)
      request.abort()
    }
  }, [minutes, refresh, token])

  return (
    <section className="statistics">
      <header className="page-heading">
        <h1>Sistemos statistika</h1>
        <p>Serverio apkrova ir DI užklausos</p>
      </header>
      <div className="stats-controls">
        <select aria-label="Laikotarpis" value={minutes} onChange={event => {
          setMinutes(Number(event.target.value))
          setReport(null)
          setLoading(true)
        }}>
          <option value="15">Paskutinės 15 min.</option>
          <option value="60">Paskutinė valanda</option>
          <option value="1440">Paskutinės 24 val.</option>
          <option value="10080">Paskutinės 7 dienos</option>
        </select>
        <button type="button" disabled={loading} onClick={() => {
          setLoading(true)
          setRefresh(n => n + 1)
        }}><RefreshCw size={16} aria-hidden="true" /> Atnaujinti</button>
      </div>
      {error && <p className="error" role="alert">{error}</p>}
      {loading && !report && <p role="status">Įkeliama statistika…</p>}
      {report && <>
        <div className="stats-grid">
          <article>
            <h2><Activity size={18} /> Serverio užklausos</h2>
            <strong>{number.format(report.requests)}</strong>
            <p>HTTP klaidos (4xx ir 5xx) · {rate(report.errors, report.requests)} ({report.errors})</p>
          </article>
          <article>
            <h2><BrainCircuit size={18} /> DI užklausos</h2>
            <strong>{number.format(report.aiRequests)}</strong>
            <p>„Ollama“ · {report.ollamaRequests} / „OpenAI“ · {report.aiRequests - report.ollamaRequests}</p>
          </article>
          <article>
            <h2><Clock3 size={18} /> Vidutinis DI atsako laikas</h2>
            <strong>{report.averageAiMs == null ? '—' : report.averageAiMs < 1000
              ? `${number.format(report.averageAiMs)} ms` : `${number.format(report.averageAiMs / 1000)} s`}</strong>
            <p>{report.aiRequests ? 'Visų DI užklausų vidurkis' : 'Šiuo laikotarpiu DI užklausų nebuvo'}</p>
          </article>
          <article>
            <h2><AlertCircle size={18} /> DI klaidų dalis</h2>
            <strong className={report.aiErrors ? 'stats-warning' : ''}>{rate(report.aiErrors, report.aiRequests)}</strong>
            <p>Nepavyko {report.aiErrors} iš {report.aiRequests} užklausų</p>
          </article>
        </div>
        <article className="stats-sync">
          <h2><Star size={18} /> Rekomendacijų vertinimai</h2>
          {report.ratings.count === 0 ? <p>Šiuo laikotarpiu vertinimų nėra.</p> : <>
            <strong>Vidurkis {number.format(report.ratings.average)} / 5 · Iš viso {report.ratings.count}</strong>
            {report.ratings.count > 20 && <p>Rodoma 20 naujausių vertinimų.</p>}
            <ul className="recent-ratings">
              {report.ratings.latest.map((rating, index) => (
                <li key={index}>
                  <strong>{rating.title}</strong> <b>{rating.score} / 5 ★</b>
                  <time>{date.format(new Date(rating.updatedAt * 1000))}</time>
                  {rating.comment && <p>{rating.comment}</p>}
                </li>
              ))}
            </ul>
          </>}
        </article>
        <article className="stats-sync">
          <h2><Database size={18} /> Vietinio PSN katalogo sinchronizavimas</h2>
          <b className={report.catalog.success ? 'stats-ok' : 'stats-warning'}>
            {report.catalog.success ? `Pavyko · žaidimų skaičius – ${report.catalog.games}` : 'Nepavyko'}
          </b>
          <p>Paskutinis bandymas · {date.format(new Date(report.catalog.completedAt))}</p>
        </article>
        <p className="field-note">Atnaujinta {date.format(new Date(report.updatedAt))} · Automatiškai atnaujinama kas 60 s</p>
      </>}
    </section>
  )
}
