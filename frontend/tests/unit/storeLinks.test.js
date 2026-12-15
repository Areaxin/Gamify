import { describe, expect, it } from 'vitest'
import { trustedStoreLink } from '../../src/storeLinks'

describe('TC-039 saugios parduotuvių nuorodos', () => {
  it.each([
    ['https://store.steampowered.com/app/413150/', 'Steam'],
    ['https://store.epicgames.com/p/fall-guys', 'Epic Games'],
    ['https://store.playstation.com/en-ie/concept/10005673', 'PlayStation Store'],
    ['https://www.xbox.com/lt-LT/games/store/minecraft/9mvxmvt8zkwc', 'Xbox Store'],
    ['https://www.nintendo.com/us/store/products/stardew-valley-switch/', 'Nintendo eShop'],
  ])('TC-039 leidžiama HTTPS nuoroda %s', (url, store) => {
    expect(trustedStoreLink(url)).toEqual({ url, store })
  })

  it.each([
    ['http://store.steampowered.com/app/413150/'],
    ['https://store.steampowered.com.evil.example/app/1/'],
    ['https://evil.example/store.steampowered.com/app/1/'],
    ['https://store.steampowered.com:8443/app/1/'],
    ['https://user:pass@store.steampowered.com/app/1/'],
    ['javascript:alert(1)'],
    ['ne nuoroda'],
    [''],
    [null],
  ])('TC-039 atmetama neleistina nuoroda %s', url => {
    expect(trustedStoreLink(url)).toBeNull()
  })
})
