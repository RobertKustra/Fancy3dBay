import { cleanup } from '@testing-library/react'
import type { ReactNode } from 'react'
import { afterAll, afterEach, beforeAll, vi } from 'vitest'
import { resetAuth } from './authState'
import { server } from './server'

vi.mock('react-oidc-context', async () => {
  const { authState } = await import('./authState')
  return {
    useAuth: () => authState.current,
    AuthProvider: ({ children }: { children: ReactNode }) => children,
  }
})

beforeAll(() => server.listen({ onUnhandledRequest: 'error' }))

afterEach(() => {
  cleanup()
  server.resetHandlers()
  resetAuth()
})

afterAll(() => server.close())
