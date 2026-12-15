import { describe, expect, it } from 'vitest'
import { api, errorMessage } from '../../src/api'
import { jsonResponse, mockFetch } from './helpers'

describe('TC-004 REST API ir JSON duomenų formatas', () => {
  it('TC-004 siunčia JSON užklausą ir nuskaito JSON atsakymą', async () => {
    const fetchMock = mockFetch(() => jsonResponse(200, { status: 'ok' }))

    const data = await api('/api/auth/login', { method: 'POST', body: { email: 'a@b.lt', password: 'x' } })

    const [url, init] = fetchMock.mock.calls[0]
    expect(new URL(url).pathname).toBe('/api/auth/login')
    expect(init.method).toBe('POST')
    expect(init.headers['Content-Type']).toBe('application/json')
    expect(JSON.parse(init.body)).toEqual({ email: 'a@b.lt', password: 'x' })
    expect(data).toEqual({ status: 'ok' })
  })

  it('TC-004 perduoda JWT žetoną Authorization antraštėje', async () => {
    const fetchMock = mockFetch(() => jsonResponse(200, {}))

    await api('/api/profile', { token: 'abc' })

    expect(fetchMock.mock.calls[0][1].headers.Authorization).toBe('Bearer abc')
  })
})

describe('TC-012 ir TC-027 klaidų pranešimai naudotojui', () => {
  it('TC-012 rodo serverio pateiktą aiškų klaidos pranešimą', async () => {
    mockFetch(() => jsonResponse(502, { message: 'Nepavyko gauti žaidimų iš interneto paieškos. Pabandykite dar kartą.' }))

    const error = await api('/api/recommendations', { method: 'POST', body: { text: 'x' } }).catch(error => error)

    expect(error.status).toBe(502)
    expect(errorMessage(error)).toBe('Nepavyko gauti žaidimų iš interneto paieškos. Pabandykite dar kartą.')
  })

  it('TC-027 rodo bendrą serverio klaidos pranešimą, kai atsakyme nėra teksto', async () => {
    mockFetch(() => jsonResponse(500))

    const error = await api('/api/profile').catch(error => error)

    expect(errorMessage(error)).toBe('Serverio klaida. Pabandykite dar kartą vėliau.')
  })

  it('TC-013 rodo bendrą pranešimą neteisingai užklausai be teksto', async () => {
    mockFetch(() => jsonResponse(400))

    const error = await api('/api/profile', { method: 'PUT', body: {} }).catch(error => error)

    expect(errorMessage(error)).toBe('Užklausos įvykdyti nepavyko.')
  })

  it('TC-027 rodo pranešimą apie per daug bandymų', async () => {
    mockFetch(() => jsonResponse(429))

    const error = await api('/api/auth/login', { method: 'POST', body: {} }).catch(error => error)

    expect(errorMessage(error)).toBe('Per daug bandymų. Pabandykite po minutės.')
  })

  it('TC-027 rodo ryšio klaidos pranešimą, kai serveris nepasiekiamas', async () => {
    mockFetch(() => { throw new TypeError('Failed to fetch') })

    const error = await api('/health').catch(error => error)

    expect(errorMessage(error)).toBe('Nepavyko susisiekti su serveriu.')
  })
})
