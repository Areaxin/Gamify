import { describe, expect, it } from 'vitest'
import { emptyFilters, toRequestFilters, validateFilters } from '../../src/SearchFilters'

const filters = values => ({ ...emptyFilters, ...values })

describe('TC-040 filtrų ribinės reikšmės', () => {
  it.each(['0', '9', '-1', '2.5', 'du'])('TC-040 žaidėjų skaičius %s atmetamas', value => {
    expect(validateFilters(filters({ playerCount: value }))).toBe('Žaidėjų skaičius turi būti nuo 1 iki 8.')
  })

  it.each(['1', '8'])('TC-040 žaidėjų skaičius %s priimamas', value => {
    expect(validateFilters(filters({ playerCount: value }))).toBe('')
  })

  it.each([
    ['-1', 'Didžiausia kaina negali būti neigiama.'],
    ['1000.01', 'Didžiausia kaina negali viršyti 1000 €.'],
    ['10.555', 'Kainą nurodykite ne daugiau kaip dviejų skaitmenų po kablelio tikslumu.'],
    ['dešimt', 'Didžiausią kainą įveskite skaičiumi.'],
  ])('TC-040 kaina %s atmetama', (value, message) => {
    expect(validateFilters(filters({ maxPrice: value }))).toBe(message)
  })

  it.each(['0', '10', '10,5', '1000'])('TC-040 kaina %s priimama', value => {
    expect(validateFilters(filters({ maxPrice: value }))).toBe('')
  })

  it('TC-040 bent viena platforma privaloma', () => {
    expect(validateFilters(filters({ platformIds: [] }))).toBe('Pasirinkite bent vieną platformą.')
  })

  it('TC-040 filtrai paverčiami į API formatą, o nenurodyti filtrai nesiunčiami', () => {
    expect(toRequestFilters(emptyFilters)).toBeNull()
    expect(toRequestFilters(filters({ maxPrice: '10,50', playerCount: '4', platformIds: [1], experience: 'Beginner' })))
      .toEqual({ maxPriceEur: 10.5, playerCount: 4, platformIds: [1], experience: 'Beginner' })
  })
})
