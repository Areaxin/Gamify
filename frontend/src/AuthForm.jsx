import { useState } from 'react'
import { Gamepad2, Crown } from 'lucide-react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { api, errorMessage } from './api'

export default function AuthForm({ register = false, onLogin }) {
  const [error, setError] = useState('')
  const [saving, setSaving] = useState(false)
  const [clicks, setClicks] = useState(0)
  const localDemo = register && import.meta.env.DEV && ['localhost', '127.0.0.1'].includes(window.location.hostname)
  const admin = localDemo && clicks === 5
  const location = useLocation()
  const navigate = useNavigate()

  async function submit(event) {
    event.preventDefault()
    setError('')
    setSaving(true)
    const body = Object.fromEntries(new FormData(event.currentTarget))

    try {
      if (register) {
        if (admin) body.localDemoAdmin = true
        await api('/api/auth/register', { method: 'POST', body })
        navigate('/login', { replace: true, state: { registered: true, admin, email: body.email.trim() } })
      } else {
        const session = await api('/api/auth/login', { method: 'POST', body })
        onLogin(session)
        navigate('/', { replace: true })
      }
    } catch (error) {
      setError(errorMessage(error))
    } finally {
      setSaving(false)
    }
  }

  return (
    <section className="panel auth-panel">
      <div className="auth-heading">
        <h1>{register ? 'Registracija' : 'Prisijungimas'}</h1>
        {localDemo && (
          <button type="button" className="brand-icon" disabled={saving} aria-pressed={admin}
            aria-label={admin ? 'Grįžti į įprastą registraciją' : 'Gamify logotipas'}
            onClick={() => setClicks(n => n === 5 ? 0 : n + 1)}>
            {admin ? <Crown size={23} /> : <Gamepad2 size={23} />}
          </button>
        )}
      </div>
      {admin && <p className="playlist-message" role="status">Atrakinta administratoriaus registracija!</p>}
      {!register && location.state?.deleted && <p role="status">Paskyra ir jos duomenys ištrinti.</p>}
      {!register && location.state?.registered && (
        <p role="status">{location.state.admin ? 'Administratoriaus paskyra sukurta.' : 'Paskyra sukurta.'} Dabar galite prisijungti.</p>
      )}
      <form onSubmit={submit} noValidate>
        {register && (
          <label>
            Vardas
            <input name="name" autoComplete="name" required />
          </label>
        )}
        <label>
          El. paštas
          <input name="email" type="email" autoComplete="email" required defaultValue={location.state?.email ?? ''} />
        </label>
        <label>
          Slaptažodis
          <input name="password" type="password" autoComplete={register ? 'new-password' : 'current-password'}
            minLength={register ? 8 : undefined} required />
        </label>
        {error && <p className="error" role="alert">{error}</p>}
        <button type="submit" disabled={saving}>{admin ? 'Registruotis kaip administratoriui' : register ? 'Registruotis' : 'Prisijungti'}</button>
      </form>
      {register && <p><Link to="/privacy" target="_blank" rel="noopener noreferrer">Privatumo politika</Link></p>}
      <p>{register ? <Link to="/login">Jau turiu paskyrą</Link> : <Link to="/register">Sukurti paskyrą</Link>}</p>
    </section>
  )
}
