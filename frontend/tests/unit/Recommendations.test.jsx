import { useState } from 'react'
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import Recommendations from '../../src/Recommendations'
import {
  callsTo, jsonResponse, mockFetch, profile, profileOptions, recommendationResult, requestBody, templates,
} from './helpers'

function Harness({ initialText = '' }) {
  const [text, setText] = useState(initialText)
  const [forGroup, setForGroup] = useState(false)
  return (
    <MemoryRouter>
      <Recommendations profile={profile} token="jwt" onUnauthorized={vi.fn()}
        text={text} setText={setText} forGroup={forGroup} setForGroup={setForGroup} />
    </MemoryRouter>
  )
}

function backend(recommendations = () => jsonResponse(200, recommendationResult), extra = () => null) {
  return mockFetch(request => {
    const custom = extra(request)
    if (custom) return custom
    if (request.path === '/api/query-templates') return jsonResponse(200, templates)
    if (request.path === '/api/profile/options') return jsonResponse(200, profileOptions)
    if (request.path === '/api/recommendations') return recommendations(request)
    if (request.path === '/api/groups') return jsonResponse(200, [])
    return jsonResponse(404, { message: 'Nerasta' })
  })
}

function deferred() {
  let resolve
  const promise = new Promise(done => { resolve = done })
  return { promise, resolve }
}

const searchBox = () => screen.getByLabelText('Kokio žaidimo ieškai?')
const searchButton = () => screen.getByRole('button', { name: /Ieškoti žaidimų|Ieškoma…/ })

describe('TC-032 laisvos formos užklausa (naudotojo sąsaja)', () => {
  it('TC-032 tuščia užklausa atmetama su klaidos pranešimu ir nesiunčiama', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<Harness />)

    await user.click(searchButton())

    expect(screen.getByRole('alert')).toHaveTextContent('Aprašykite, kokio žaidimo ieškote.')
    expect(callsTo(fetchMock, '/api/recommendations')).toHaveLength(0)
  })

  it('TC-032 1001 simbolio užklausa atmetama su klaidos pranešimu ir nesiunčiama', async () => {
    const fetchMock = backend()
    render(<Harness />)

    fireEvent.change(searchBox(), { target: { value: 'a'.repeat(1001) } })
    fireEvent.submit(searchBox().closest('form'))

    expect(await screen.findByRole('alert')).toHaveTextContent('Aprašymas negali viršyti 1000 simbolių.')
    expect(callsTo(fetchMock, '/api/recommendations')).toHaveLength(0)
  })

  it('TC-032 pateikta užklausa išsiunčiama serveriui ir rodomi ne mažiau kaip 5 žaidimai', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<Harness />)

    await user.type(searchBox(), 'Noriu ramaus žaidimo vakarui su draugais, iki 20 €, kuris tiktų pradedantiesiems.')
    await user.click(searchButton())

    expect(await screen.findByRole('heading', { name: /Rasti žaidimai/ })).toHaveTextContent('5')
    const [call] = callsTo(fetchMock, '/api/recommendations', 'POST')
    expect(requestBody(call).text).toBe('Noriu ramaus žaidimo vakarui su draugais, iki 20 €, kuris tiktų pradedantiesiems.')
    expect(call[1].headers.Authorization).toBe('Bearer jwt')
  })
})

describe('TC-033 užklausų šablonai', () => {
  it('TC-033 rodomi ne mažiau kaip 5 šablonai ir kiekvieno tekstas įrašomas į paieškos lauką', async () => {
    backend()
    const user = userEvent.setup()
    render(<Harness />)

    for (const template of templates) {
      await user.click(await screen.findByRole('button', { name: template.title }))
      expect(searchBox()).toHaveValue(template.text)
    }
    expect(templates.length).toBeGreaterThanOrEqual(5)
  })

  it('TC-033 pakeistas šablono tekstas pateikiamas kaip laisvos formos užklausa', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<Harness />)

    await user.click(await screen.findByRole('button', { name: 'Žaidimas keturiems draugams' }))
    await user.clear(searchBox())
    await user.type(searchBox(), 'Ieškau smagaus žaidimo keturiems draugams, iki 30 eurų.')
    await user.click(searchButton())

    await screen.findByRole('heading', { name: /Rasti žaidimai/ })
    const [call] = callsTo(fetchMock, '/api/recommendations', 'POST')
    expect(requestBody(call).text).toBe('Ieškau smagaus žaidimo keturiems draugams, iki 30 eurų.')
  })
})

describe('TC-034 apdorojimo būsena ir apsauga nuo pakartotinio pateikimo', () => {
  it('TC-034 rodomas indikatorius, mygtukas užblokuojamas ir išsiunčiama tik viena užklausa', async () => {
    const pending = deferred()
    const fetchMock = backend(() => pending.promise)
    const user = userEvent.setup()
    render(<Harness initialText="Ramus žaidimas" />)

    await user.dblClick(searchButton())
    await user.click(searchButton())

    expect(await screen.findByText('Ieškome žaidimų')).toBeInTheDocument()
    expect(searchButton()).toBeDisabled()
    expect(searchButton()).toHaveTextContent('Ieškoma…')
    expect(searchBox()).toBeDisabled()
    expect(callsTo(fetchMock, '/api/recommendations')).toHaveLength(1)

    pending.resolve(jsonResponse(200, recommendationResult))
    expect(await screen.findByRole('heading', { name: /Rasti žaidimai/ })).toBeInTheDocument()
    expect(searchButton()).toBeEnabled()
  })

  it('TC-034 ilgai trunkant apdorojimui rodoma valdoma klaida ir galima bandyti dar kartą', async () => {
    let attempt = 0
    const fetchMock = backend(() => {
      attempt += 1
      return attempt === 1
        ? jsonResponse(504, { message: 'DI atsakymas užtruko per ilgai. Pabandykite dar kartą.' })
        : jsonResponse(200, recommendationResult)
    })
    const user = userEvent.setup()
    render(<Harness initialText="Ramus žaidimas" />)

    await user.click(searchButton())
    expect(await screen.findByRole('alert')).toHaveTextContent('DI atsakymas užtruko per ilgai. Pabandykite dar kartą.')
    expect(searchButton()).toBeEnabled()

    await user.click(searchButton())
    expect(await screen.findByRole('heading', { name: /Rasti žaidimai/ })).toBeInTheDocument()
    expect(callsTo(fetchMock, '/api/recommendations')).toHaveLength(2)
  })
})

describe('TC-027 darbo tęsimas po sutrikimo', () => {
  it('TC-027 nepavykus įkelti šablonų rodomas pranešimas ir mygtukas „Bandyti dar kartą“', async () => {
    let attempt = 0
    backend(undefined, request => {
      if (request.path !== '/api/query-templates') return null
      attempt += 1
      return attempt === 1 ? jsonResponse(503, { message: 'Paslauga laikinai nepasiekiama.' }) : jsonResponse(200, templates)
    })
    const user = userEvent.setup()
    render(<Harness />)

    expect(await screen.findByRole('alert')).toHaveTextContent('Paslauga laikinai nepasiekiama.')
    await user.click(screen.getByRole('button', { name: 'Bandyti dar kartą' }))

    expect(await screen.findByRole('button', { name: 'Siaubo žaidimas' })).toBeInTheDocument()
  })
})

describe('TC-036 rekomenduojamų žaidimų kortelės', () => {
  it('TC-036 kortelėje rodomas pavadinimas, kaina, platformos, atitikimas ir paaiškinimas, rikiuota pagal atitikimą', async () => {
    backend()
    const user = userEvent.setup()
    render(<Harness initialText="Ramus žaidimas" />)

    await user.click(searchButton())
    await screen.findByRole('heading', { name: /Rasti žaidimai/ })

    const titles = screen.getAllByRole('heading', { level: 3 }).map(heading => heading.textContent)
    expect(titles).toEqual(['Stardew Valley', 'Unpacking', 'Human Fall Flat', 'Palia', 'Cat Quest II'])
    const card = screen.getByRole('heading', { name: 'Stardew Valley' }).closest('li')
    expect(within(card).getByText('95% atitikimas')).toBeInTheDocument()
    expect(within(card).getByText(/Atitinka „rami“ nuotaiką/)).toBeInTheDocument()
    expect(within(card).getByText(/13,99/)).toBeInTheDocument()
    expect(within(card).getByText('PC')).toBeInTheDocument()
    expect(card.querySelector('img.game-cover')).not.toBeNull()
  })
})

describe('TC-043 rekomendacijų rūšiavimas', () => {
  it('TC-043 pakeitus rūšiavimą pagal kainą sąrašas pertvarkomas be naujos užklausos, nežinoma kaina – gale', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<Harness initialText="Ramus žaidimas" />)

    await user.click(searchButton())
    await screen.findByRole('heading', { name: /Rasti žaidimai/ })
    await user.selectOptions(screen.getByLabelText('Rikiuoti'), 'price')

    const titles = screen.getAllByRole('heading', { level: 3 }).map(heading => heading.textContent)
    expect(titles).toEqual(['Palia', 'Stardew Valley', 'Cat Quest II', 'Unpacking', 'Human Fall Flat'])
    expect(callsTo(fetchMock, '/api/recommendations')).toHaveLength(1)

    await user.selectOptions(screen.getByLabelText('Rikiuoti'), 'match')
    expect(screen.getAllByRole('heading', { level: 3 })[0]).toHaveTextContent('Stardew Valley')
  })
})

describe('TC-040 paieškos filtrai', () => {
  it('TC-040 netinkamas žaidėjų skaičius atmetamas prieš siunčiant užklausą', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<Harness initialText="Žaidimas draugams iki 50 €" />)

    await user.type(screen.getByLabelText('Žaidėjų skaičius'), '9')
    await user.click(searchButton())

    expect(screen.getByRole('alert')).toHaveTextContent('Žaidėjų skaičius turi būti nuo 1 iki 8.')
    expect(callsTo(fetchMock, '/api/recommendations')).toHaveLength(0)
  })

  it('TC-040 nurodyti filtrai siunčiami kaip privalomi apribojimai kartu su tekstu', async () => {
    const fetchMock = backend()
    const user = userEvent.setup()
    render(<Harness initialText="Žaidimas draugams iki 50 €" />)

    await user.type(screen.getByLabelText('Max kaina (€)'), '10')
    await user.type(screen.getByLabelText('Žaidėjų skaičius'), '8')
    await user.selectOptions(screen.getByLabelText('Patirties lygis'), 'Beginner')
    expect(screen.getByText(/Filtrai \(3\)/)).toBeInTheDocument()
    await user.click(searchButton())

    await screen.findByRole('heading', { name: /Rasti žaidimai/ })
    const body = requestBody(callsTo(fetchMock, '/api/recommendations', 'POST')[0])
    expect(body.text).toBe('Žaidimas draugams iki 50 €')
    expect(body.filters).toEqual({ maxPriceEur: 10, playerCount: 8, platformIds: null, experience: 'Beginner' })
  })
})

describe('TC-039 saugios parduotuvių nuorodos rezultatuose', () => {
  it('TC-039 patvirtinta nuoroda atidaroma naujame skirtuke, o be nuorodos veiksmas išjungtas', async () => {
    backend(() => jsonResponse(200, {
      ...recommendationResult,
      games: [recommendationResult.games[0], { ...recommendationResult.games[1], storeUrl: 'http://store.steampowered.com/app/1/' }],
    }))
    const user = userEvent.setup()
    render(<Harness initialText="Ramus žaidimas" />)

    await user.click(searchButton())
    await screen.findByRole('heading', { name: /Rasti žaidimai/ })

    const link = screen.getByRole('link', { name: /Atidaryti Steam/ })
    expect(link).toHaveAttribute('href', 'https://store.steampowered.com/app/1001/')
    expect(link).toHaveAttribute('target', '_blank')
    expect(link).toHaveAttribute('rel', 'noopener noreferrer')
    expect(screen.getByRole('button', { name: 'Pirkti' })).toBeDisabled()
  })
})

describe('TC-041 paieška grupei', () => {
  it('TC-041 pasirinkus išsaugotą grupę užklausoje perduodamas grupės identifikatorius', async () => {
    const group = {
      id: 7, name: 'Draugai', ownerUserId: 1,
      members: [{ id: 1, name: 'Demo', email: 'demo@example.com', platforms: ['PC'] }, { id: 2, name: 'Aistė', email: 'a@example.com', platforms: ['PC'] }],
    }
    const fetchMock = backend(undefined, request => request.path === '/api/groups' ? jsonResponse(200, [group]) : null)
    const user = userEvent.setup()
    render(<Harness initialText="Co-op žaidimas" />)

    await user.click(screen.getByLabelText('Ieškoti žaidimų grupei'))
    await user.selectOptions(await screen.findByLabelText('Grupė'), '7')
    await user.click(searchButton())

    await screen.findByRole('heading', { name: /Rasti žaidimai/ })
    const body = requestBody(callsTo(fetchMock, '/api/recommendations', 'POST')[0])
    expect(body).toMatchObject({ forGroup: true, groupId: 7 })
  })

  it('TC-041 nesant bendrų variantų rodomas paaiškinimas, kurie nariai riboja paiešką', async () => {
    backend(() => jsonResponse(200, {
      games: [],
      message: 'Nėra bendros platformos, kurią turėtų visi paieškos dalyviai. Patikrinkite kiekvieno nario platformų pasirinkimą.',
      blockingMembers: [{ name: 'Jūs', constraints: ['platformos'] }, { name: 'Aistė', constraints: ['platformos'] }],
      recommendationToken: null,
    }))
    const user = userEvent.setup()
    render(<Harness initialText="Co-op žaidimas" />)

    await user.click(searchButton())

    expect(await screen.findByText(/Nėra bendros platformos/)).toBeInTheDocument()
    expect(screen.getByText('Aistė').closest('li')).toHaveTextContent('Aistė: platformos')
  })
})

describe('TC-038 rekomendacijų sąrašo išsaugojimas', () => {
  it('TC-038 rezultatai išsaugomi kaip grojaraštis su naudotojo nurodytu pavadinimu', async () => {
    const fetchMock = backend(undefined, request => request.path === '/api/saved-playlists'
      ? jsonResponse(201, { id: 3, name: request.body.name, createdAt: '2026-12-11T10:00:00Z', games: [] })
      : null)
    const user = userEvent.setup()
    render(<Harness initialText="Ramus žaidimas" />)

    await user.click(searchButton())
    await user.click(await screen.findByRole('button', { name: 'Išsaugoti grojaraštį' }))
    await user.type(screen.getByLabelText('Išsaugoti grojaraštį pavadinimu'), 'Savaitgaliui')
    await user.click(screen.getAllByRole('button', { name: 'Išsaugoti grojaraštį' }).at(-1))

    expect(await screen.findByText(/Grojaraštis „Savaitgaliui“ išsaugotas./)).toBeInTheDocument()
    expect(requestBody(callsTo(fetchMock, '/api/saved-playlists', 'POST')[0]))
      .toEqual({ name: 'Savaitgaliui', recommendationToken: 'bilietas' })
  })
})

describe('TC-014 neautorizuota prieiga', () => {
  it('TC-014 gavus HTTP 401 naudotojo sesija nutraukiama', async () => {
    backend(() => jsonResponse(401))
    const onUnauthorized = vi.fn()
    const user = userEvent.setup()
    function Unauthorized() {
      const [text, setText] = useState('Ramus žaidimas')
      return (
        <MemoryRouter>
          <Recommendations profile={profile} token="pasibaigęs" onUnauthorized={onUnauthorized}
            text={text} setText={setText} forGroup={false} setForGroup={vi.fn()} />
        </MemoryRouter>
      )
    }
    render(<Unauthorized />)

    await user.click(searchButton())

    await waitFor(() => expect(onUnauthorized).toHaveBeenCalled())
  })
})
