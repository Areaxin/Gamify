import http from 'k6/http'
import { check, sleep } from 'k6'

const baseUrl = __ENV.GAMIFY_API_URL || 'http://localhost:5218'
const users = 5
const json = token => ({
  headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
})

export const options = {
  scenarios: {
    tc016: { executor: 'constant-vus', vus: users, duration: '1m' },
  },
  thresholds: {
    'http_req_duration{name:rekomendacijos}': ['p(95)<=10000'],
    'http_req_failed{name:rekomendacijos}': ['rate<0.01'],
  },
}

export function setup() {
  const run = Date.now()
  return Array.from({ length: users }, (_, index) => {
    const email = `k6-${run}-${index}@example.com`
    const password = 'Slaptazodis123'
    http.post(`${baseUrl}/api/auth/register`, JSON.stringify({ name: `K6 ${index}`, email, password }), json())
    const login = http.post(`${baseUrl}/api/auth/login`, JSON.stringify({ email, password }), json())
    const token = login.json('token')
    http.put(`${baseUrl}/api/profile`, JSON.stringify({
      name: `K6 ${index}`, platformIds: [1], pcLevel: 'Aukštas', birthDate: '1995-01-01',
      preferredBudgetEur: null, preferredExperience: null,
    }), json(token))
    return token
  })
}

export default function (tokens) {
  const token = tokens[(__VU - 1) % tokens.length]
  const response = http.post(`${baseUrl}/api/recommendations`, JSON.stringify({
    text: 'Noriu ramaus žaidimo vakarui su draugais, iki 20 €, kuris tiktų pradedantiesiems.',
    forGroup: false,
  }), { ...json(token), tags: { name: 'rekomendacijos' }, timeout: '120s' })

  check(response, {
    'TC-016 atsakymo būsena 200': result => result.status === 200,
    'TC-016 atsakymas per 10 s': result => result.timings.duration <= 10000,
  })
  sleep(5)
}
