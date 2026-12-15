import { expect, test } from '@playwright/test'

test('TC-015 pagrindinis puslapis įkeliamas per ne daugiau kaip 3 sekundes', async ({ page }) => {
  const started = Date.now()
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Prisijungimas' })).toBeVisible()
  const visibleAfter = Date.now() - started

  const loadTime = await page.evaluate(() => {
    const [navigation] = performance.getEntriesByType('navigation')
    return navigation.loadEventEnd - navigation.startTime
  })

  console.log(`TC-015: load=${Math.round(loadTime)} ms, matomas turinys po ${visibleAfter} ms`)
  expect(loadTime).toBeLessThanOrEqual(3000)
  expect(visibleAfter).toBeLessThanOrEqual(3000)
})
