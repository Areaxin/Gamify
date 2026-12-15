import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { callsTo, jsonResponse, mockFetch, profile, profileOptions, templates } from './helpers'

async function startApp(path, { isAdmin = false, profileStatus = 200 } = {}) {
  sessionStorage.setItem('gamify.session', JSON.stringify({ token: 'jwt', expiresAt: new Date(Date.now() + 8 * 60 * 60 * 1000).toISOString() }))
  window.history.pushState({}, '', path)
  const fetchMock = mockFetch(request => {
    if (request.path === '/api/profile') return profileStatus === 200 ? jsonResponse(200, { ...profile, isAdmin }) : jsonResponse(profileStatus)
    if (request.path === '/api/profile/options') return jsonResponse(200, profileOptions)
    if (request.path === '/api/query-templates') return jsonResponse(200, templates)
    if (request.path === '/api/auth/logout') return new Response(null, { status: 204 })
    if (request.path === '/api/admin/users') return jsonResponse(200, [])
    return jsonResponse(200, [])
  })
  await import('../../src/main.jsx')
  return fetchMock
}

beforeEach(() => {
  vi.resetModules()
  document.body.innerHTML = '<div id="root"></div>'
  window.scrollTo = vi.fn()
})

afterEach(() => {
  document.body.innerHTML = ''
})

describe('TC-028 atsijungimas', () => {
  it('TC-028 paspaudus „Atsijungti“ sesija nutraukiama ir nukreipiama į prisijungimą', async () => {
    const fetchMock = await startApp('/profile')
    const user = userEvent.setup({ document })

    await user.click(await screen.findByRole('button', { name: /Atsijungti/ }))

    expect(await screen.findByRole('heading', { name: 'Prisijungimas' })).toBeInTheDocument()
    expect(window.location.pathname).toBe('/login')
    expect(sessionStorage.getItem('gamify.session')).toBeNull()
    expect(callsTo(fetchMock, '/api/auth/logout', 'POST')).toHaveLength(1)
  })
})

describe('TC-014 neautorizuota prieiga', () => {
  it('TC-014 pasibaigusi sesija (HTTP 401) nukreipia į prisijungimą', async () => {
    await startApp('/history', { profileStatus: 401 })

    expect(await screen.findByRole('heading', { name: 'Prisijungimas' })).toBeInTheDocument()
    expect(sessionStorage.getItem('gamify.session')).toBeNull()
  })
})

describe('TC-022 vaidmenimis pagrįstos teisės (sąsaja)', () => {
  it('TC-022 paprastam naudotojui administravimo meniu nerodomas ir puslapis nepasiekiamas', async () => {
    await startApp('/admin/users')

    await screen.findByRole('navigation', { name: 'Pagrindinis meniu' })
    expect(screen.queryByRole('link', { name: /Administravimas/ })).not.toBeInTheDocument()
    await waitFor(() => expect(window.location.pathname).toBe('/'))
  })

  it('TC-022 administratoriui rodomas administravimo meniu ir puslapis', async () => {
    await startApp('/admin/users', { isAdmin: true })

    expect(await screen.findByRole('link', { name: /Administravimas/ })).toBeInTheDocument()
    expect(await screen.findByRole('heading', { name: 'Vartotojų administravimas' })).toBeInTheDocument()
  })
})
