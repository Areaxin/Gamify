import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import SavedPlaylists from '../../src/SavedPlaylists'
import { callsTo, game, jsonResponse, mockFetch, requestBody } from './helpers'

const summary = { id: 5, name: 'Savaitgaliui', createdAt: '2026-12-11T10:00:00Z' }
const playlist = { ...summary, games: [game(1, 'Stardew Valley', 1399, 95), game(2, 'Unpacking', 1999, 90)] }

function backend() {
  return mockFetch(request => {
    if (request.path === '/api/saved-playlists') return jsonResponse(200, [summary])
    if (request.path === '/api/saved-playlists/5' && request.method === 'GET') return jsonResponse(200, playlist)
    if (request.path === '/api/saved-playlists/5' && request.method === 'PUT')
      return jsonResponse(200, { ...summary, name: request.body.name })
    if (request.method === 'DELETE') return new Response(null, { status: 204 })
    return jsonResponse(404)
  })
}

describe('TC-038 išsaugotų sąrašų valdymas', () => {
  it('TC-038 sąrašas atidaromas ir rodomi jo žaidimai', async () => {
    backend()
    const user = userEvent.setup()
    render(<SavedPlaylists token="jwt" onUnauthorized={vi.fn()} />)

    await user.click(await screen.findByRole('button', { name: 'Atidaryti' }))

    expect(await screen.findByRole('heading', { name: 'Stardew Valley' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Unpacking' })).toBeInTheDocument()
  })

  it('TC-038 sąrašas pervadinamas', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<SavedPlaylists token="jwt" onUnauthorized={vi.fn()} />)

    await user.click(await screen.findByRole('button', { name: 'Pervadinti' }))
    const input = screen.getByLabelText('Grojaraščio pavadinimas')
    await user.clear(input)
    await user.type(input, 'Vakarui')
    await user.click(screen.getByRole('button', { name: 'Išsaugoti pavadinimą' }))

    expect(await screen.findByText('Vakarui')).toBeInTheDocument()
    expect(requestBody(callsTo(fetchMock, '/api/saved-playlists/5', 'PUT')[0])).toEqual({ name: 'Vakarui' })
  })

  it('TC-038 ištrintas sąrašas neberodomas', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<SavedPlaylists token="jwt" onUnauthorized={vi.fn()} />)

    await user.click(await screen.findByRole('button', { name: 'Ištrinti' }))

    await waitFor(() => expect(screen.queryByText('Savaitgaliui')).not.toBeInTheDocument())
    expect(screen.getByText('Išsaugotų grojaraščių dar nėra.')).toBeInTheDocument()
    expect(callsTo(fetchMock, '/api/saved-playlists/5', 'DELETE')).toHaveLength(1)
  })
})

describe('TC-037 žaidimo pašalinimas iš rekomendacijų sąrašo', () => {
  it('TC-037 patvirtinus žaidimas pašalinamas ir užklausa išsiunčiama į serverį', async () => {
    const fetchMock = backend()
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    const user = userEvent.setup()
    render(<SavedPlaylists token="jwt" onUnauthorized={vi.fn()} />)

    await user.click(await screen.findByRole('button', { name: 'Atidaryti' }))
    const card = (await screen.findByRole('heading', { name: 'Stardew Valley' })).closest('li')
    await user.click(within(card).getByRole('button', { name: 'Pašalinti' }))

    await waitFor(() => expect(screen.queryByRole('heading', { name: 'Stardew Valley' })).not.toBeInTheDocument())
    expect(screen.getByRole('heading', { name: 'Unpacking' })).toBeInTheDocument()
    expect(window.confirm).toHaveBeenCalledWith('Pašalinti „Stardew Valley“ iš išsaugoto grojaraščio?')
    expect(callsTo(fetchMock, '/api/saved-playlists/5/games/1', 'DELETE')).toHaveLength(1)
  })

  it('TC-037 nepatvirtinus žaidimas nepašalinamas', async () => {
    const fetchMock = backend()
    vi.spyOn(window, 'confirm').mockReturnValue(false)
    const user = userEvent.setup()
    render(<SavedPlaylists token="jwt" onUnauthorized={vi.fn()} />)

    await user.click(await screen.findByRole('button', { name: 'Atidaryti' }))
    const card = (await screen.findByRole('heading', { name: 'Stardew Valley' })).closest('li')
    await user.click(within(card).getByRole('button', { name: 'Pašalinti' }))

    expect(screen.getByRole('heading', { name: 'Stardew Valley' })).toBeInTheDocument()
    expect(callsTo(fetchMock, '/api/saved-playlists/5/games/1', 'DELETE')).toHaveLength(0)
  })
})
