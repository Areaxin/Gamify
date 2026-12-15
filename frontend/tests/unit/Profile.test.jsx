import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import Profile from '../../src/Profile'
import { callsTo, jsonResponse, mockFetch, profile, profileOptions, requestBody } from './helpers'

function backend(update = request => jsonResponse(200, { ...profile, ...request.body, ageRating: profile.ageRating })) {
  return mockFetch(request => {
    if (request.path === '/api/profile' && request.method === 'PUT') return update(request)
    if (request.path === '/api/profile') return jsonResponse(200, profile)
    if (request.path === '/api/profile/options') return jsonResponse(200, profileOptions)
    if (request.path === '/api/groups') return jsonResponse(200, [])
    return jsonResponse(404)
  })
}

describe('TC-029 profilio peržiūra ir redagavimas', () => {
  it('TC-029 pakeistas vardas išsaugomas ir rodomas patvirtinimas', async () => {
    const fetchMock = backend()
    const onSave = vi.fn()
    const user = userEvent.setup()
    render(<Profile token="jwt" onUnauthorized={vi.fn()} onSave={onSave} />)

    const name = await screen.findByLabelText('Vardas')
    await user.clear(name)
    await user.type(name, 'Jonas')
    await user.click(screen.getByRole('button', { name: 'Išsaugoti' }))

    expect(await screen.findByText('Profilis išsaugotas.')).toBeInTheDocument()
    expect(requestBody(callsTo(fetchMock, '/api/profile', 'PUT')[0]).name).toBe('Jonas')
    expect(onSave).toHaveBeenCalledWith(expect.objectContaining({ name: 'Jonas' }))
  })

  it('TC-029 tuščias vardas: rodomas serverio validacijos pranešimas', async () => {
    backend(() => jsonResponse(400, { message: 'Įveskite vardą (iki 80 simbolių).' }))
    const onSave = vi.fn()
    const user = userEvent.setup()
    render(<Profile token="jwt" onUnauthorized={vi.fn()} onSave={onSave} />)

    await user.clear(await screen.findByLabelText('Vardas'))
    await user.click(screen.getByRole('button', { name: 'Išsaugoti' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Įveskite vardą (iki 80 simbolių).')
    expect(onSave).not.toHaveBeenCalled()
  })
})

describe('TC-030 platformų ir kompiuterio galimybių pasirinkimas', () => {
  it('TC-030 pasirinktos platformos ir PC lygis siunčiami išsaugoti', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<Profile token="jwt" onUnauthorized={vi.fn()} onSave={vi.fn()} />)

    await user.selectOptions(await screen.findByLabelText('PC specifikacijų lygis'), 'Aukštas')
    await user.click(screen.getByRole('checkbox', { name: 'PlayStation' }))
    await user.click(screen.getByRole('button', { name: 'Išsaugoti' }))

    await screen.findByText('Profilis išsaugotas.')
    const body = requestBody(callsTo(fetchMock, '/api/profile', 'PUT')[0])
    expect(body.platformIds.sort()).toEqual([1, 2, 4])
    expect(body.pcLevel).toBe('Aukštas')
  })

  it('TC-030 PC lygio laukas rodomas tik pasirinkus PC platformą', async () => {
    backend()
    const user = userEvent.setup()
    render(<Profile token="jwt" onUnauthorized={vi.fn()} onSave={vi.fn()} />)

    expect(await screen.findByLabelText('PC specifikacijų lygis')).toBeInTheDocument()
    await user.click(screen.getByRole('checkbox', { name: 'PC' }))

    expect(screen.queryByLabelText('PC specifikacijų lygis')).not.toBeInTheDocument()
  })

  it('TC-030 nepasirinkus platformų rodomas pranešimas apie privalomą platformą', async () => {
    backend(() => jsonResponse(400, { message: 'Pasirinkite bent vieną platformą.' }))
    const user = userEvent.setup()
    render(<Profile token="jwt" onUnauthorized={vi.fn()} onSave={vi.fn()} />)

    await user.click(await screen.findByRole('checkbox', { name: 'PC' }))
    await user.click(screen.getByRole('checkbox', { name: 'Switch' }))
    await user.click(screen.getByRole('button', { name: 'Išsaugoti' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Pasirinkite bent vieną platformą.')
  })
})

describe('TC-031 amžiaus apribojimai profilyje', () => {
  it('TC-031 išsaugotos gimimo datos pakeisti negalima ir rodomas leidžiamas reitingas', async () => {
    backend()
    render(<Profile token="jwt" onUnauthorized={vi.fn()} onSave={vi.fn()} />)

    expect(await screen.findByLabelText('Gimimo data')).toHaveAttribute('readonly')
    expect(screen.getByText('Leidžiamas amžiaus reitingas iki PEGI 18 / ESRB AO.')).toBeInTheDocument()
  })
})

describe('TC-013 įvesties tikrinimas profilyje', () => {
  it('TC-013 netinkamas biudžetas atmetamas be užklausos serveriui', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<Profile token="jwt" onUnauthorized={vi.fn()} onSave={vi.fn()} />)

    await user.type(await screen.findByLabelText('Didžiausias biudžetas (€)'), '1000.5')
    await user.click(screen.getByRole('button', { name: 'Išsaugoti' }))

    expect(screen.getByRole('alert')).toHaveTextContent('Pageidaujamas biudžetas turi būti nuo 0 iki 1000 €')
    expect(callsTo(fetchMock, '/api/profile', 'PUT')).toHaveLength(0)
  })
})
