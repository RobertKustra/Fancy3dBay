import type { Browser, Page } from '@playwright/test'

export interface Credentials {
  email: string
  password: string
}

export function required(name: string): string {
  const value = process.env[name]
  if (!value) {
    throw new Error(`${name} is required`)
  }
  return value
}

export async function newPage(browser: Browser): Promise<Page> {
  const context = await browser.newContext()
  return context.newPage()
}

// Keycloak redirects back to the app once the form is accepted.
async function waitForApp(page: Page, baseURL: string) {
  await page.waitForURL((url) => url.origin === new URL(baseURL).origin)
}

// The app redirects to Keycloak from script, which aborts the initial page load.
async function openLogin(page: Page) {
  await page.goto('/', { waitUntil: 'commit' })
}

export async function register(page: Page, baseURL: string, { email, password }: Credentials) {
  await openLogin(page)
  await page.getByRole('link', { name: 'Register' }).click()
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('First name').fill('E2E')
  await page.getByLabel('Last name').fill('Customer')
  await page.getByLabel('Password', { exact: true }).fill(password)
  await page.getByLabel('Confirm password').fill(password)
  await page.getByRole('button', { name: 'Register' }).click()
  await waitForApp(page, baseURL)
}

export async function signIn(page: Page, baseURL: string, { email, password }: Credentials) {
  await openLogin(page)
  await page.getByLabel(/email|username/i).fill(email)
  await page.getByLabel('Password', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Sign In' }).click()

  // The seeded operator has to choose a password on the first login; keep the one it already has.
  const newPassword = page.getByLabel('New password', { exact: true })
  await Promise.race([newPassword.waitFor(), waitForApp(page, baseURL)])
  if (await newPassword.isVisible()) {
    await newPassword.fill(password)
    await page.getByLabel('Confirm password').fill(password)
    await page.getByRole('button', { name: 'Submit' }).click()
    await waitForApp(page, baseURL)
  }
}
