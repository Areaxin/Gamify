import { useEffect, useRef, useState } from 'react'
import { Search } from 'lucide-react'
import { api, errorMessage } from './api'
import { GameCover } from './PlaylistGames'
import GameRating from './GameRating'

const modes = {
  'local': 'Prie vienos konsolės',
  'online': 'Internetu',
  'local and online': 'Prie vienos konsolės arba internetu',
}
const dates = new Intl.DateTimeFormat('lt-LT', { dateStyle: 'medium' })

function playTime(minutes) {
  return minutes >= 60
    ? `${Math.floor(minutes / 60)} val. ${minutes % 60} min.`
    : `${minutes} min.`
}

export default function PsnRecommendations({ token, onUnauthorized }) {
  const [onlineId, setOnlineId] = useState('')
  const [history, setHistory] = useState(null)
  const [consoleType, setConsoleType] = useState('')
  const [recommendations, setRecommendations] = useState(null)
  const [pending, setPending] = useState('')
  const [error, setError] = useState('')
  const request = useRef(null)

  useEffect(() => () => request.current?.abort(), [])

  async function recommend(event) {
    event.preventDefault()
    setHistory(null)
    setRecommendations(null)
    const controller = new AbortController()
    request.current = controller
    setError('')
    setPending('history')
    try {
      const options = { token, signal: controller.signal }
      const id = onlineId.trim()
      const params = new URLSearchParams({ onlineId: id })
      const recent = await api(`/api/psn/history?${params}`, options)
      setHistory(recent)
      if (recent.games.length === 0) return

      setPending('recommendations')
      const result = await api('/api/psn/recommendations', {
        ...options,
        method: 'POST',
        body: { onlineId: id, console: consoleType || null },
      })
      setRecommendations(result)
    } catch (failure) {
      if (controller.signal.aborted) return
      if (failure.status === 401) onUnauthorized()
      else setError(errorMessage(failure))
    } finally {
      if (!controller.signal.aborted) setPending('')
    }
  }

  return (
    <div className="psn-page">
      <header className="page-heading">
        <h1>PSN rekomendacijos</h1>
        <p>Raskite ką žaisti toliau pagal savo „PlayStation“ žaidimų istoriją.</p>
      </header>

      <section className="panel" aria-labelledby="psn-profile">
        <h2 id="psn-profile">„PlayStation“ profilis</h2>
        <form onSubmit={recommend}>
          <div className="psn-controls">
            <label>
              PSN Online ID
              <input value={onlineId} onChange={event => setOnlineId(event.target.value)} placeholder="Jūsų PSN slapyvardis"
                autoCapitalize="none" autoComplete="off" spellCheck={false} minLength={3} maxLength={16}
                pattern="[A-Za-z][A-Za-z0-9_\-]{2,15}" required disabled={!!pending} />
            </label>
            <label>
              Konsolė
              <select value={consoleType} onChange={event => setConsoleType(event.target.value)} disabled={!!pending}>
                <option value="">Pagal istoriją</option>
                <option value="PS5">PS5</option>
                <option value="PS4">PS4</option>
              </select>
            </label>
            <button type="submit" className="icon-button" disabled={!!pending}>
              <Search size={17} aria-hidden="true" /> Gauti rekomendacijas
            </button>
          </div>
        </form>
        {pending === 'history' && <p role="status">Įkeliama žaidimų istorija…</p>}
      </section>

      {history && (
        <section className="panel" aria-labelledby="psn-history">
          <div className="psn-section-heading">
            <h2 id="psn-history">Paskutiniai žaisti žaidimai</h2>
            <span className="field-note">{history.onlineId}</span>
          </div>
          {history.games.length === 0 ? <p>Šio profilio istorijoje žaidimų nerasta.</p> : (
            <ul className="psn-history">
              {history.games.map(game => (
                <li key={game.title}>
                  <strong>{game.title}</strong>
                  <span className="field-note">
                    {[game.platform, game.minutesPlayed != null && playTime(game.minutesPlayed),
                      game.lastPlayed && dates.format(new Date(game.lastPlayed))].filter(Boolean).join(' · ')}
                  </span>
                </li>
              ))}
            </ul>
          )}
        </section>
      )}

      {(pending === 'recommendations' || recommendations) && (
        <section className="panel" aria-labelledby="psn-recommendations">
          <h2 id="psn-recommendations">Panašūs žaidimai</h2>
          {pending === 'recommendations' && <p role="status">Vietinis Qwen modelis ieško panašių žaidimų…</p>}
          {recommendations && (
            <div className="psn-results" aria-live="polite">
              {recommendations.games.length === 0 ? (
                <p>Pagal šį pasirinkimą kataloge naujų žaidimų nerasta.</p>
              ) : (
                <ol className="psn-result-list">
                  {recommendations.games.map(game => (
                    <li key={game.title}>
                      <GameCover game={game} />
                      <div className="game-details">
                        <h3>{game.title}</h3>
                        <div className="game-tags">
                          {game.platforms.map(platform => <span key={platform}>{platform}</span>)}
                          {game.coOpMode && <span>{modes[game.coOpMode]}</span>}
                        </div>
                        <p>{game.description}</p>
                        <p className="psn-based-on">Pagal žaistą žaidimą <strong>{game.basedOn}</strong></p>
                        <GameRating key={recommendations.ratings[game.title].ticket} title={game.title}
                          initial={recommendations.ratings[game.title]} token={token} onUnauthorized={onUnauthorized} />
                      </div>
                    </li>
                  ))}
                </ol>
              )}
            </div>
          )}
        </section>
      )}
      {error && <p className="error" role="alert">{error}</p>}
    </div>
  )
}
