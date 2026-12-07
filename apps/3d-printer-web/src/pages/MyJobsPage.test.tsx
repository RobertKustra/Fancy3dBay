import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'
import type { PrintJob } from '../api/types'
import { customer, job } from '../test/fixtures'
import { renderWithProviders } from '../test/render'
import { server } from '../test/server'
import { signInAs } from '../test/authState'
import { MyJobsPage } from './MyJobsPage'

function serveAccount(status: 'Pending' | 'Approved' | 'Rejected', jobs: PrintJob[] = []) {
  server.use(
    http.put('*/api/customers/me', () => HttpResponse.json(customer({ status }))),
    http.get('*/api/print-jobs/mine', () => HttpResponse.json(jobs)),
  )
}

describe('MyJobsPage', () => {
  it('tells a pending customer to wait and offers no upload', async () => {
    signInAs([])
    serveAccount('Pending')

    renderWithProviders(<MyJobsPage />)

    expect(await screen.findByText(/waiting for approval/i)).toBeDefined()
    expect(screen.queryByRole('button', { name: /upload/i })).toBeNull()
  })

  it('tells a rejected customer to contact the operator', async () => {
    signInAs([])
    serveAccount('Rejected')

    renderWithProviders(<MyJobsPage />)

    expect(await screen.findByText(/registration was rejected/i)).toBeDefined()
  })

  it('lists the models of an approved customer with status and rejection reason', async () => {
    signInAs([])
    serveAccount('Approved', [
      job({ title: 'Dragon', status: 'Accepted' }),
      job({ id: '33333333-3333-3333-3333-333333333333', title: 'Vase', status: 'Rejected', rejectionReason: 'Not watertight' }),
    ])

    renderWithProviders(<MyJobsPage />)

    expect(await screen.findByText('Dragon')).toBeDefined()
    expect(screen.getByText('Accepted')).toBeDefined()
    expect(screen.getByText('Vase')).toBeDefined()
    expect(screen.getByText('Not watertight')).toBeDefined()
  })

  it('uploads a model as multipart form data and shows it in the list', async () => {
    signInAs([])
    const jobs: PrintJob[] = []
    let received: FormData | undefined
    server.use(
      http.put('*/api/customers/me', () => HttpResponse.json(customer())),
      http.get('*/api/print-jobs/mine', () => HttpResponse.json(jobs)),
      http.post('*/api/print-jobs', async ({ request }) => {
        received = await request.formData()
        const created = job({ title: String(received.get('title')) })
        jobs.push(created)
        return HttpResponse.json(created, { status: 201 })
      }),
    )
    const user = userEvent.setup()

    renderWithProviders(<MyJobsPage />)
    await user.type(await screen.findByLabelText(/title/i), 'Dragon')
    await user.type(screen.getByLabelText(/notes/i), 'PLA please')
    await user.upload(screen.getByLabelText('Model file'), new File(['solid x'], 'dragon.stl'))
    await user.click(screen.getByRole('button', { name: 'Upload' }))

    expect(await screen.findByText('Dragon', { selector: 'td' })).toBeDefined()
    expect(received?.get('title')).toBe('Dragon')
    expect(received?.get('notes')).toBe('PLA please')
    expect(received?.get('file')).toHaveProperty('name', 'dragon.stl')
  })

  it('shows the reason when the API refuses the upload', async () => {
    signInAs([])
    server.use(
      http.put('*/api/customers/me', () => HttpResponse.json(customer())),
      http.get('*/api/print-jobs/mine', () => HttpResponse.json([])),
      http.post('*/api/print-jobs', () =>
        HttpResponse.json({ title: 'Invalid request', detail: 'Only STL, OBJ and 3MF files are accepted.' }, { status: 400 }),
      ),
    )
    const user = userEvent.setup()

    renderWithProviders(<MyJobsPage />)
    await user.type(await screen.findByLabelText(/title/i), 'Notes')
    await user.upload(screen.getByLabelText('Model file'), new File(['x'], 'notes.stl'))
    await user.click(screen.getByRole('button', { name: 'Upload' }))

    expect(await screen.findByText('Only STL, OBJ and 3MF files are accepted.')).toBeDefined()
  })
})
