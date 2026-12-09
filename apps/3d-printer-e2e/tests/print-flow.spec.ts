import { randomUUID } from 'node:crypto'
import { readFile } from 'node:fs/promises'
import { expect, test } from '@playwright/test'
import { newPage, register, required, signIn } from './auth'

const operator = { email: required('E2E_OPERATOR_EMAIL'), password: required('E2E_OPERATOR_PASSWORD') }

const model = Buffer.from(
  'solid e2e\nfacet normal 0 0 1\nouter loop\nvertex 0 0 0\nvertex 1 0 0\nvertex 0 1 0\nendloop\nendfacet\nendsolid e2e\n',
)

test('a customer sends a model and the operator prints it', async ({ browser, baseURL }) => {
  if (!baseURL) {
    throw new Error('baseURL is required')
  }

  // Unique per run, because registrations stay in the environment.
  const run = randomUUID().slice(0, 8)
  const customer = { email: `e2e-${run}@fancy3dbay.test`, password: `Pw-${randomUUID()}` }
  const title = `E2E model ${run}`

  const customerPage = await newPage(browser)
  const operatorPage = await newPage(browser)

  await test.step('the customer registers and waits for approval', async () => {
    await register(customerPage, baseURL, customer)
    await expect(customerPage.getByText('Your account is waiting for approval')).toBeVisible()
  })

  await test.step('the operator approves the registration', async () => {
    await signIn(operatorPage, baseURL, operator)
    await operatorPage.getByRole('link', { name: 'Customers' }).click()
    const row = operatorPage.getByRole('row').filter({ hasText: customer.email })
    await row.getByRole('button', { name: 'Approve' }).click()
    await expect(row).toBeHidden()
  })

  await test.step('the customer uploads a model', async () => {
    await customerPage.reload()
    await customerPage.getByLabel('Title', { exact: true }).fill(title)
    await customerPage.getByLabel('Model file').setInputFiles({ name: 'e2e.stl', mimeType: 'model/stl', buffer: model })
    await customerPage.getByRole('button', { name: 'Upload' }).click()
    const row = customerPage.getByRole('row').filter({ hasText: title })
    await expect(row.getByText('Submitted')).toBeVisible()
  })

  await test.step('the operator downloads, accepts and prints it', async () => {
    await operatorPage.getByRole('link', { name: 'Queue' }).click()
    const row = operatorPage.getByRole('row').filter({ hasText: title })

    const [download] = await Promise.all([
      operatorPage.waitForEvent('download'),
      row.getByRole('button', { name: 'Download' }).click(),
    ])
    expect(download.suggestedFilename()).toBe('e2e.stl')
    expect(await readFile(await download.path())).toEqual(model)

    await row.getByRole('button', { name: 'Accept' }).click()
    await expect(row.getByText('Accepted')).toBeVisible()
    await row.getByRole('button', { name: 'Mark printed' }).click()
    await expect(row.getByRole('button', { name: 'Mark printed' })).toBeHidden()
  })

  await test.step('the customer sees the result and has no operator access', async () => {
    await customerPage.reload()
    const row = customerPage.getByRole('row').filter({ hasText: title })
    await expect(row.getByText('Printed')).toBeVisible()

    await customerPage.goto('/operator/queue')
    await expect(customerPage.getByText('This page is for operators only.')).toBeVisible()
  })
})
