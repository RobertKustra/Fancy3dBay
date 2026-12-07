import type { Customer, PrintJob } from '../api/types'

export function customer(overrides: Partial<Customer> = {}): Customer {
  return {
    id: '11111111-1111-1111-1111-111111111111',
    email: 'anna@example.com',
    displayName: 'Anna',
    status: 'Approved',
    registeredAt: '2026-12-01T10:00:00Z',
    decidedAt: null,
    ...overrides,
  }
}

export function job(overrides: Partial<PrintJob> = {}): PrintJob {
  return {
    id: '22222222-2222-2222-2222-222222222222',
    customerId: '11111111-1111-1111-1111-111111111111',
    customerName: 'Anna',
    title: 'Dragon',
    notes: null,
    status: 'Submitted',
    rejectionReason: null,
    fileName: 'dragon.stl',
    fileSizeBytes: 2048,
    submittedAt: '2026-12-02T10:00:00Z',
    updatedAt: '2026-12-02T10:00:00Z',
    ...overrides,
  }
}
