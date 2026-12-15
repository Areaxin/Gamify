import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import AdminUsers from '../../src/AdminUsers'
import { callsTo, jsonResponse, mockFetch } from './helpers'

const users = [
  { id: 1, username: 'Admin', email: 'admin@example.com', registeredAt: '2026-11-01T10:00:00Z' },
  { id: 2, username: 'Jonas', email: 'jonas@example.com', registeredAt: '2026-11-02T10:00:00Z' },
]

describe('TC-045 naudotojų peržiūra ir trinimas (sąsaja)', () => {
  it('TC-045 administratorius mato naudotojų sąrašą ir patvirtinęs ištrina paskyrą', async () => {
    const fetchMock = mockFetch(request => request.method === 'DELETE'
      ? new Response(null, { status: 204 })
      : jsonResponse(200, users))
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    const user = userEvent.setup()
    render(<AdminUsers token="jwt" currentEmail="admin@example.com" onUnauthorized={vi.fn()} onAccountDeleted={vi.fn()} />)

    expect(await screen.findByText('jonas@example.com')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Ištrinti paskyrą ID 2' }))

    await waitFor(() => expect(screen.queryByText('jonas@example.com')).not.toBeInTheDocument())
    expect(callsTo(fetchMock, '/api/admin/users/2', 'DELETE')).toHaveLength(1)
  })

  it('TC-045 nesėkmingo ištrynimo atveju rodomas pranešimas ir įrašas lieka', async () => {
    mockFetch(request => request.method === 'DELETE'
      ? jsonResponse(500, { message: 'Nepavyko ištrinti paskyros. Duomenys nebuvo pakeisti.' })
      : jsonResponse(200, users))
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    const user = userEvent.setup()
    render(<AdminUsers token="jwt" currentEmail="admin@example.com" onUnauthorized={vi.fn()} onAccountDeleted={vi.fn()} />)

    await user.click(await screen.findByRole('button', { name: 'Ištrinti paskyrą ID 2' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Nepavyko ištrinti paskyros. Duomenys nebuvo pakeisti.')
    expect(screen.getByText('jonas@example.com')).toBeInTheDocument()
  })
})
