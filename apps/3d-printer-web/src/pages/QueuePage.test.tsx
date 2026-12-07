import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import type { PrintJob } from '../api/types'
import { signInAs } from '../test/authState'
import { job } from '../test/fixtures'
import { renderWithProviders } from '../test/render'
import { server } from '../test/server'
import { QueuePage } from './QueuePage'

describe('QueuePage', () => {
  it('shows an empty message when nothing is waiting', async () => {
    signInAs(['operator'])
    server.use(http.get('*/api/print-jobs/queue', () => HttpResponse.json([])))

    renderWithProviders(<QueuePage />)

    expect(await screen.findByText(/nothing is waiting/i)).toBeDefined()
  })

  it('offers only the actions that fit the job status', async () => {
    signInAs(['operator'])
    server.use(
      http.get('*/api/print-jobs/queue', () =>
        HttpResponse.json([
          job({ title: 'Fresh', status: 'Submitted' }),
          job({ id: '33333333-3333-3333-3333-333333333333', title: 'Ready', status: 'Accepted' }),
        ]),
      ),
    )

    renderWithProviders(<QueuePage />)

    const fresh = within((await screen.findByText('Fresh')).closest('tr')!)
    expect(fresh.getByRole('button', { name: 'Accept' })).toBeDefined()
    expect(fresh.queryByRole('button', { name: 'Mark printed' })).toBeNull()

    const ready = within(screen.getByText('Ready').closest('tr')!)
    expect(ready.getByRole('button', { name: 'Mark printed' })).toBeDefined()
    expect(ready.queryByRole('button', { name: 'Accept' })).toBeNull()
  })

  it('accepts a job and refreshes the queue', async () => {
    signInAs(['operator'])
    let status: PrintJob['status'] = 'Submitted'
    server.use(
      http.get('*/api/print-jobs/queue', () => HttpResponse.json([job({ status })])),
      http.post('*/api/print-jobs/:id/accept', () => {
        status = 'Accepted'
        return HttpResponse.json(job({ status }))
      }),
    )
    const user = userEvent.setup()

    renderWithProviders(<QueuePage />)
    await user.click(await screen.findByRole('button', { name: 'Accept' }))

    expect(await screen.findByRole('button', { name: 'Mark printed' })).toBeDefined()
  })

  it('requires a reason before rejecting and sends it to the API', async () => {
    signInAs(['operator'])
    let body: unknown
    server.use(
      http.get('*/api/print-jobs/queue', () => HttpResponse.json([job()])),
      http.post('*/api/print-jobs/:id/reject', async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(job({ status: 'Rejected' }))
      }),
    )
    const user = userEvent.setup()

    renderWithProviders(<QueuePage />)
    await user.click(await screen.findByRole('button', { name: 'Reject' }))
    const dialog = within(await screen.findByRole('dialog'))
    const confirm = dialog.getByRole('button', { name: 'Reject' })
    expect((confirm as HTMLButtonElement).disabled).toBe(true)

    await user.type(dialog.getByLabelText(/reason/i), 'Not watertight')
    await user.click(confirm)

    await screen.findByText(/nothing is waiting|Dragon/)
    expect(body).toEqual({ reason: 'Not watertight' })
  })

  it('shows the API error when an action fails', async () => {
    signInAs(['operator'])
    server.use(
      http.get('*/api/print-jobs/queue', () => HttpResponse.json([job()])),
      http.post('*/api/print-jobs/:id/accept', () =>
        HttpResponse.json({ title: 'Conflict', detail: 'Print job is Rejected.' }, { status: 409 }),
      ),
    )
    const user = userEvent.setup()

    renderWithProviders(<QueuePage />)
    await user.click(await screen.findByRole('button', { name: 'Accept' }))

    expect(await screen.findByText('Print job is Rejected.')).toBeDefined()
  })
})
