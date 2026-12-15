import { vi } from 'vitest'

export function jsonResponse(status, data) {
  return new Response(data === undefined ? null : JSON.stringify(data), {
    status,
    headers: data === undefined ? {} : { 'Content-Type': 'application/json' },
  })
}

export function mockFetch(handler) {
  const fetchMock = vi.fn(async (url, init = {}) => {
    const target = new URL(url)
    return handler({
      path: target.pathname,
      method: init.method ?? 'GET',
      headers: init.headers ?? {},
      body: init.body ? JSON.parse(init.body) : undefined,
      signal: init.signal,
    })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

export function callsTo(fetchMock, path, method) {
  return fetchMock.mock.calls.filter(([url, init = {}]) =>
    new URL(url).pathname === path && (!method || (init.method ?? 'GET') === method))
}

export function requestBody(call) {
  return JSON.parse(call[1].body)
}

export const profile = {
  name: 'Demo',
  email: 'demo@example.com',
  platformIds: [1, 4],
  pcLevel: 'Vidutinis',
  birthDate: '2000-01-01',
  ageRating: { pegi: 18, esrb: 'AO' },
  preferredBudgetEur: null,
  preferredExperience: null,
  isAdmin: false,
}

export const profileOptions = {
  platforms: [
    { id: 1, name: 'PC' },
    { id: 2, name: 'PlayStation' },
    { id: 3, name: 'Xbox' },
    { id: 4, name: 'Switch' },
  ],
  pcLevels: ['Žemas', 'Vidutinis', 'Aukštas'],
}

export const templates = [
  { id: 1, title: 'Ramus žaidimas vienam', text: 'Ieškau ramaus žaidimo vienam, iki 15 eurų, pradedantiesiems.' },
  { id: 2, title: 'Žaidimas dviem draugams', text: 'Ieškau smagaus žaidimo dviem žmonėms, kurį galėčiau žaisti su draugu.' },
  { id: 3, title: 'Siaubo žaidimas', text: 'Ieškau siaubo žaidimo su gera istorija ir įtempta atmosfera.' },
  { id: 4, title: 'Žaidimas keturiems draugams', text: 'Ieškau smagaus žaidimo keturiems draugams, iki 20 eurų.' },
  { id: 5, title: 'Žaidimas pradedantiesiems', text: 'Ieškau lengvai išmokstamo žaidimo pradedantiesiems.' },
]

export function game(id, title, priceCents, matchPercentage, extra = {}) {
  return {
    id,
    title,
    coverImageUrl: null,
    priceCents,
    platforms: ['PC'],
    matchPercentage,
    explanation: `Atitinka „rami“ nuotaiką; kaina sudaro ${matchPercentage}/100 biudžeto balų.`,
    maxPlayers: 4,
    pegi: 3,
    esrb: 'E',
    storeUrl: `https://store.steampowered.com/app/${1000 + id}/`,
    storeName: 'Steam',
    ratingUrl: null,
    minimumPcLevel: 1,
    ...extra,
  }
}

export const recommendationResult = {
  games: [
    game(1, 'Stardew Valley', 1399, 95),
    game(2, 'Unpacking', 1999, 90),
    game(3, 'Human Fall Flat', null, 80),
    game(4, 'Palia', 0, 70),
    game(5, 'Cat Quest II', 1499, 60),
  ],
  message: null,
  blockingMembers: [],
  recommendationToken: 'bilietas',
}
