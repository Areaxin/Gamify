import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes, useLocation } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import AuthForm from '../../src/AuthForm'
import { callsTo, jsonResponse, mockFetch } from './helpers'

function Where() {
  return <p data-testid="where">{useLocation().pathname}</p>
}

function renderAuth(path, onLogin = vi.fn()) {
  render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route path="/register" element={<AuthForm key="register" register />} />
        <Route path="/login" element={<AuthForm key="login" onLogin={onLogin} />} />
        <Route path="/" element={<Where />} />
      </Routes>
    </MemoryRouter>,
  )
  return onLogin
}

async function fillRegistration(user, { name = 'Jonas', email = 'jonas@example.com', password = 'Slaptazodis123' } = {}) {
  await user.type(screen.getByLabelText('Vardas'), name)
  await user.type(screen.getByLabelText('El. paštas'), email)
  await user.type(screen.getByLabelText('Slaptažodis'), password)
  await user.click(screen.getByRole('button', { name: 'Registruotis' }))
}

describe('TC-028 registracija ir prisijungimas naudotojo sąsajoje', () => {
  it('TC-028 sėkmingai užregistruoja ir nukreipia į prisijungimą su užpildytu el. paštu', async () => {
    const fetchMock = mockFetch(() => new Response(null, { status: 201 }))
    const user = userEvent.setup()
    renderAuth('/register')

    await fillRegistration(user)

    expect(callsTo(fetchMock, '/api/auth/register')).toHaveLength(1)
    expect(JSON.parse(callsTo(fetchMock, '/api/auth/register')[0][1].body)).toEqual({
      name: 'Jonas', email: 'jonas@example.com', password: 'Slaptazodis123',
    })
    expect(await screen.findByRole('heading', { name: 'Prisijungimas' })).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('Paskyra sukurta. Dabar galite prisijungti.')
    expect(screen.getByLabelText('El. paštas')).toHaveValue('jonas@example.com')
  })

  it('TC-028 rodo aiškų pranešimą, kai el. paštas jau naudojamas', async () => {
    mockFetch(() => jsonResponse(409, { message: 'Šis el. paštas jau naudojamas.' }))
    const user = userEvent.setup()
    renderAuth('/register')

    await fillRegistration(user)

    expect(await screen.findByRole('alert')).toHaveTextContent('Šis el. paštas jau naudojamas.')
    expect(screen.getByRole('heading', { name: 'Registracija' })).toBeInTheDocument()
  })

  it('TC-013 rodo aiškų pranešimą, kai slaptažodis per trumpas', async () => {
    mockFetch(() => jsonResponse(400, { message: 'Slaptažodis turi būti bent 8 simbolių.' }))
    const user = userEvent.setup()
    renderAuth('/register')

    await fillRegistration(user, { password: 'abc1234' })

    expect(await screen.findByRole('alert')).toHaveTextContent('Slaptažodis turi būti bent 8 simbolių.')
  })

  it('TC-021 prisijungus teisingais duomenimis išsaugo sesiją ir nukreipia į pagrindinį langą', async () => {
    const session = { token: 'jwt-token', expiresAt: '2099-01-01T00:00:00Z' }
    mockFetch(() => jsonResponse(200, session))
    const user = userEvent.setup()
    const onLogin = renderAuth('/login')

    await user.type(screen.getByLabelText('El. paštas'), 'jonas@example.com')
    await user.type(screen.getByLabelText('Slaptažodis'), 'Slaptazodis123')
    await user.click(screen.getByRole('button', { name: 'Prisijungti' }))

    expect(onLogin).toHaveBeenCalledWith(session)
    expect(await screen.findByTestId('where')).toHaveTextContent('/')
  })

  it('TC-021 prisijungus neteisingu slaptažodžiu rodo „Neteisingi duomenys“', async () => {
    mockFetch(() => jsonResponse(401, { message: 'Neteisingi duomenys' }))
    const user = userEvent.setup()
    const onLogin = renderAuth('/login')

    await user.type(screen.getByLabelText('El. paštas'), 'jonas@example.com')
    await user.type(screen.getByLabelText('Slaptažodis'), 'BlogasSlaptazodis')
    await user.click(screen.getByRole('button', { name: 'Prisijungti' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Neteisingi duomenys')
    expect(onLogin).not.toHaveBeenCalled()
  })
})
