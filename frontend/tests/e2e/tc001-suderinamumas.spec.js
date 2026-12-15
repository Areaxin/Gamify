import { expect, test } from '@playwright/test'

test('TC-001 pagrindinės funkcijos veikia naršyklėje: registracija, prisijungimas, profilis, atsijungimas', async ({ page, browserName }) => {
  const email = `e2e-${browserName}-${Date.now()}@example.com`
  const password = 'Slaptazodis123'

  await page.goto('/register')
  await page.getByLabel('Vardas').fill('Testas')
  await page.getByLabel('El. paštas').fill(email)
  await page.getByLabel('Slaptažodis').fill(password)
  await page.getByRole('button', { name: 'Registruotis' }).click()

  await expect(page.getByRole('heading', { name: 'Prisijungimas' })).toBeVisible()
  await expect(page.getByLabel('El. paštas')).toHaveValue(email)
  await page.getByLabel('Slaptažodis').fill(password)
  await page.getByRole('button', { name: 'Prisijungti' }).click()

  await expect(page.getByRole('heading', { name: 'Rekomendacijos tau' })).toBeVisible()
  await page.getByRole('link', { name: 'Mano profilis' }).click()
  await expect(page.getByRole('heading', { name: 'Mano profilis' })).toBeVisible()
  await expect(page.getByLabel('El. paštas')).toHaveValue(email)

  await page.getByRole('button', { name: 'Atsijungti' }).click()
  await expect(page).toHaveURL(/\/login$/)
  await expect(page.getByRole('heading', { name: 'Prisijungimas' })).toBeVisible()
})
