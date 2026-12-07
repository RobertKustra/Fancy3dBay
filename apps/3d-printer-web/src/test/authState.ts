import { vi, type Mock } from 'vitest'

export interface FakeAuth {
  isLoading: boolean
  isAuthenticated: boolean
  error?: Error
  user?: { access_token: string; profile: { name?: string; email?: string } }
  signinRedirect: Mock
  signoutRedirect: Mock
}

export function makeToken(roles: string[]): string {
  const encode = (value: object) => btoa(JSON.stringify(value)).replaceAll('+', '-').replaceAll('/', '_').replace(/=+$/, '')
  return `${encode({ alg: 'none' })}.${encode({ realm_access: { roles } })}.signature`
}

function signedOut(): FakeAuth {
  return { isLoading: false, isAuthenticated: false, signinRedirect: vi.fn(), signoutRedirect: vi.fn() }
}

/** Stand-in for the react-oidc-context state that components read through useAuth(). */
export const authState = { current: signedOut() }

export function resetAuth() {
  authState.current = signedOut()
}

export function signInAs(roles: string[], name = 'Test User') {
  authState.current = {
    ...signedOut(),
    isAuthenticated: true,
    user: { access_token: makeToken(roles), profile: { name, email: 'test@example.com' } },
  }
}
