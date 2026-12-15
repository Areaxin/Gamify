import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import QueryHistory from '../../src/QueryHistory'
import { callsTo, jsonResponse, mockFetch } from './helpers'

const entries = [
  { id: 3, text: 'Naujausia paieška', forGroup: false, createdAt: '2026-12-11T12:00:00Z' },
  { id: 2, text: 'Grupės paieška', forGroup: true, createdAt: '2026-12-10T12:00:00Z' },
  { id: 1, text: 'Seniausia paieška', forGroup: false, createdAt: '2026-12-09T12:00:00Z' },
]

describe('TC-035 paieškų istorija', () => {
  it('TC-035 istorija rodoma ta tvarka, kurią grąžina serveris (nuo naujausios)', async () => {
    mockFetch(() => jsonResponse(200, entries))
    render(<QueryHistory token="jwt" onUnauthorized={vi.fn()} onReuse={vi.fn()} />)

    const items = await screen.findAllByRole('button', { name: /paieška$/ })
    expect(items.map(item => item.textContent)).toEqual(['Naujausia paieška', 'Grupės paieška', 'Seniausia paieška'])
    expect(screen.getByText('Grupei')).toBeInTheDocument()
  })

  it('TC-035 paspaudus įrašą užklausa atkuriama', async () => {
    mockFetch(() => jsonResponse(200, entries))
    const onReuse = vi.fn()
    const user = userEvent.setup()
    render(<QueryHistory token="jwt" onUnauthorized={vi.fn()} onReuse={onReuse} />)

    await user.click(await screen.findByRole('button', { name: 'Grupės paieška' }))

    expect(onReuse).toHaveBeenCalledWith(entries[1])
  })

  it('TC-035 ištrintas įrašas išsiunčiamas į serverį ir pašalinamas iš sąrašo', async () => {
    const fetchMock = mockFetch(request => request.method === 'DELETE'
      ? new Response(null, { status: 204 })
      : jsonResponse(200, entries))
    const user = userEvent.setup()
    render(<QueryHistory token="jwt" onUnauthorized={vi.fn()} onReuse={vi.fn()} />)

    await user.click(await screen.findByRole('button', { name: 'Ištrinti užklausą „Seniausia paieška“' }))

    await waitFor(() => expect(screen.queryByText('Seniausia paieška')).not.toBeInTheDocument())
    expect(callsTo(fetchMock, '/api/profile/query-history/1', 'DELETE')).toHaveLength(1)
  })
})
