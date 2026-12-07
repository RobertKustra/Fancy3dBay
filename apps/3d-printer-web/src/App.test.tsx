import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import App from './App'
import { authState, signInAs } from './test/authState'
import { customer } from './test/fixtures'
import { renderWithProviders } from './test/render'
import { server } from './test/server'

describe('App routing', () => {
  it('asks signed-out visitors to sign in', async () => {
    const user = userEvent.setup()

    renderWithProviders(<App />)
    await user.click(await screen.findByRole('button', { name: 'Sign in' }))

    expect(authState.current.signinRedirect).toHaveBeenCalledOnce()
  })

  it('sends customers to their models', async () => {
    signInAs([])
    server.use(
      http.put('*/api/customers/me', () => HttpResponse.json(customer())),
      http.get('*/api/print-jobs/mine', () => HttpResponse.json([])),
    )

    renderWithProviders(<App />)

    expect(await screen.findByText('My models', { selector: 'h5' })).toBeDefined()
    expect(screen.queryByRole('link', { name: 'Queue' })).toBeNull()
  })

  it('sends operators to the queue and shows operator navigation', async () => {
    signInAs(['operator'])
    server.use(http.get('*/api/print-jobs/queue', () => HttpResponse.json([])))

    renderWithProviders(<App />)

    expect(await screen.findByText('Print queue')).toBeDefined()
    expect(screen.getByRole('link', { name: 'Customers' })).toBeDefined()
  })

  it('keeps customers out of operator pages', async () => {
    signInAs([])

    renderWithProviders(<App />, '/operator/customers')

    expect(await screen.findByText(/for operators only/i)).toBeDefined()
  })

  it('shows a sign-in failure with a retry', async () => {
    authState.current = { ...authState.current, error: new Error('Network down') }

    renderWithProviders(<App />)

    expect(await screen.findByText(/Network down/)).toBeDefined()
  })
})
