import { useMemo, type ReactNode } from 'react'
import { useAuth } from 'react-oidc-context'
import { ApiContext } from './apiContext'
import { createApiClient } from './client'

export function ApiProvider({ children }: { children: ReactNode }) {
  const token = useAuth().user?.access_token

  // A renewed token yields a new client; queries pick it up on their next run.
  const client = useMemo(() => createApiClient(() => token), [token])

  return <ApiContext value={client}>{children}</ApiContext>
}
