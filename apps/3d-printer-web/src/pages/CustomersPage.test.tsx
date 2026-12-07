import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import type { Customer } from '../api/types'
import { signInAs } from '../test/authState'
import { customer } from '../test/fixtures'
import { renderWithProviders } from '../test/render'
import { server } from '../test/server'
import { CustomersPage } from './CustomersPage'

describe('CustomersPage', () => {
  it('lists pending registrations', async () => {
    signInAs(['operator'])
    server.use(
      http.get('*/api/customers', ({ request }) => {
        expect(new URL(request.url).searchParams.get('status')).toBe('Pending')
        return HttpResponse.json([customer({ status: 'Pending', displayName: 'Bob', email: 'bob@example.com' })])
      }),
    )

    renderWithProviders(<CustomersPage />)

    expect(await screen.findByText('Bob')).toBeDefined()
    expect(screen.getByText('bob@example.com')).toBeDefined()
  })

  it('approves a registration and removes it from the list', async () => {
    signInAs(['operator'])
    let pending: Customer[] = [customer({ status: 'Pending', displayName: 'Bob' })]
    server.use(
      http.get('*/api/customers', () => HttpResponse.json(pending)),
      http.post('*/api/customers/:id/approve', () => {
        pending = []
        return HttpResponse.json(customer({ status: 'Approved' }))
      }),
    )
    const user = userEvent.setup()

    renderWithProviders(<CustomersPage />)
    const row = within((await screen.findByText('Bob')).closest('tr')!)
    await user.click(row.getByRole('button', { name: 'Approve' }))

    expect(await screen.findByText(/no registrations are waiting/i)).toBeDefined()
  })

  it('rejects a registration', async () => {
    signInAs(['operator'])
    let rejected = false
    server.use(
      http.get('*/api/customers', () => HttpResponse.json(rejected ? [] : [customer({ status: 'Pending' })])),
      http.post('*/api/customers/:id/reject', () => {
        rejected = true
        return HttpResponse.json(customer({ status: 'Rejected' }))
      }),
    )
    const user = userEvent.setup()

    renderWithProviders(<CustomersPage />)
    await user.click(await screen.findByRole('button', { name: 'Reject' }))

    expect(await screen.findByText(/no registrations are waiting/i)).toBeDefined()
  })
})
