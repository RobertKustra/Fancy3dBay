import createClient from 'openapi-fetch'
import type { paths } from './schema'

export type ApiClient = ReturnType<typeof createApiClient>

export function createApiClient(getAccessToken: () => string | undefined) {
  const client = createClient<paths>({ baseUrl: window.location.origin })

  client.use({
    onRequest({ request }) {
      const token = getAccessToken()
      if (token) {
        request.headers.set('Authorization', `Bearer ${token}`)
      }

      return request
    },
  })

  return client
}

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

interface ProblemDetails {
  title?: string
  detail?: string
}

/** Returns the response data, or throws an ApiError carrying the problem details message. */
export function unwrap<T>(result: { data?: T; error?: unknown; response: Response }): T {
  if (result.error !== undefined || !result.response.ok) {
    const problem = (result.error ?? {}) as ProblemDetails
    throw new ApiError(
      result.response.status,
      problem.detail ?? problem.title ?? `Request failed (${result.response.status})`,
    )
  }

  return result.data as T
}
