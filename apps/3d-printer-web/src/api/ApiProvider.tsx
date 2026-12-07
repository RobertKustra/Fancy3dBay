import { createContext, useContext, useMemo, useRef, type ReactNode } from 'react'
import { useAuth } from 'react-oidc-context'
import { createApiClient, type ApiClient } from './client'

const ApiContext = createContext<ApiClient | null>(null)

export function ApiProvider({ children }: { children: ReactNode }) {
  const auth = useAuth()

  // Assigned during render so requests fired by child effects already see the current token.
  const token = useRef<string | undefined>(undefined)
  token.current = auth.user?.access_token

  const client = useMemo(() => createApiClient(() => token.current), [])

  return <ApiContext value={client}>{children}</ApiContext>
}

export function useApi(): ApiClient {
  const client = useContext(ApiContext)
  if (!client) {
    throw new Error('useApi must be used inside ApiProvider')
  }

  return client
}
