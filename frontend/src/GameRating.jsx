import { useState } from 'react'
import { Star } from 'lucide-react'
import { api, errorMessage } from './api'

export default function GameRating({ title, initial, token, onUnauthorized }) {
  const [saved, setSaved] = useState(initial)
  const [score, setScore] = useState(initial.score)
  const [comment, setComment] = useState(initial.comment ?? '')
  const [editing, setEditing] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')

  async function save(event) {
    event.preventDefault()
    setSaving(true)
    setError('')
    try {
      const data = await api('/api/game-ratings', {
        method: 'PUT', token, body: { ticket: saved.ticket, score, comment },
      })
      setSaved(data)
      setComment(data.comment ?? '')
      setEditing(false)
    } catch (err) {
      if (err.status === 401) onUnauthorized()
      else setError(errorMessage(err))
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="game-rating" role="group" aria-label={`Žaidimo „${title}“ vertinimas`}>
      <span className="field-note" role="status">
        {saved.score ? `Jūsų vertinimas · ${saved.score}/5` : 'Ar rekomendacija tiko?'}
      </span>
      <div className="rating-stars">
        {[1, 2, 3, 4, 5].map(value => (
          <button key={value} type="button" disabled={saving} aria-label={`${value} iš 5`}
            aria-pressed={score === value} onClick={() => { setScore(value); setEditing(true) }}>
            <Star size={21} fill={value <= score ? 'currentColor' : 'none'} aria-hidden="true" />
          </button>
        ))}
      </div>
      {editing ? (
        <form onSubmit={save}>
          <label>Komentaras (nebūtinas)
            <textarea rows={3} value={comment} disabled={saving}
              onChange={event => setComment(Array.from(event.target.value).slice(0, 300).join(''))} />
          </label>
          <small className="field-note">{Array.from(comment).length} / 300</small>
          {error && <p role="alert" className="error">{error}</p>}
          <div className="playlist-actions">
            <button type="submit" disabled={saving}>{saving ? 'Saugoma…' : 'Išsaugoti'}</button>
            <button type="button" className="secondary" disabled={saving} onClick={() => {
              setScore(saved.score)
              setComment(saved.comment ?? '')
              setError('')
              setEditing(false)
            }}>Atšaukti</button>
          </div>
        </form>
      ) : saved.comment && <p>{saved.comment}</p>}
    </div>
  )
}
