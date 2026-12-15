import { startTransition, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Download, Trash2 } from 'lucide-react'
import { api, errorMessage } from './api'

export default function AccountData({ token, onSignOut }) {
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState('')
  const [error, setError] = useState('')
  const navigate = useNavigate()

  async function run(action, password) {
    setError('')
    setBusy(action)
    try {
      if (action === 'download') {
        const file = await api('/api/account/export', { token, download: true })
        const link = document.createElement('a')
        link.href = URL.createObjectURL(file)
        link.download = 'gamify.json'
        link.click()
        setTimeout(() => URL.revokeObjectURL(link.href), 1000)
      } else {
        await api('/api/account', { method: 'DELETE', token, body: { password } })
        startTransition(() => {
          onSignOut()
          navigate('/login', { replace: true, state: { deleted: true } })
        })
      }
    } catch (err) {
      if (err.status === 401) onSignOut()
      else setError(errorMessage(err))
    } finally {
      setBusy('')
    }
  }

  return (
    <section className="account-data" aria-labelledby="account-data-heading">
      <h2 id="account-data-heading">Mano duomenys</h2>
      <p>Atsisiųskite profilio, paieškų, grojaraščių, vertinimų, grupių ir parduotuvių paspaudimų kopiją.</p>
      <div className="playlist-actions">
        <button type="button" className="icon-button" disabled={!!busy} onClick={() => run('download')}>
          <Download size={17} aria-hidden="true" /> {busy === 'download' ? 'Ruošiama…' : 'Atsisiųsti JSON'}
        </button>
        {!confirming && <button type="button" className="danger-button icon-button" disabled={!!busy}
          onClick={() => { setError(''); setConfirming(true) }}>
          <Trash2 size={17} aria-hidden="true" /> Ištrinti paskyrą
        </button>}
      </div>
      {confirming && (
        <form onSubmit={event => {
          event.preventDefault()
          const password = new FormData(event.currentTarget).get('password')
          event.currentTarget.reset()
          run('delete', password)
        }}>
          <strong>Šio veiksmo atšaukti negalėsite.</strong>
          <p>Bus ištrinta paskyra, jos duomenys ir jūsų sukurtos grupės. Bendrinimo nuorodos nebeveiks.
            Būsite atjungti visuose įrenginiuose.</p>
          <label>Patvirtinkite slaptažodžiu
            <input type="password" autoComplete="current-password" name="password" required disabled={!!busy} />
          </label>
          <div className="playlist-actions">
            <button type="submit" className="danger-button" disabled={!!busy}>
              {busy === 'delete' ? 'Trinama…' : 'Negrįžtamai ištrinti paskyrą'}
            </button>
            <button type="button" className="secondary" disabled={!!busy}
              onClick={() => { setConfirming(false); setError('') }}>Atšaukti</button>
          </div>
        </form>
      )}
      {error && <p className="error" role="alert">{error}</p>}
      <Link to="/privacy">Privatumo politika</Link>
    </section>
  )
}
