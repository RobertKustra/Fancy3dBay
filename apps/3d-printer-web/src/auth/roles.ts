interface TokenPayload {
  realm_access?: { roles?: unknown }
}

/** Reads realm roles from an access token. Only for choosing what to show; the API enforces access. */
export function rolesFromAccessToken(token: string | undefined): string[] {
  if (!token) {
    return []
  }

  try {
    const payload = token.split('.')[1] ?? ''
    const json = atob(payload.replaceAll('-', '+').replaceAll('_', '/'))
    const roles = (JSON.parse(json) as TokenPayload).realm_access?.roles

    return Array.isArray(roles) ? roles.filter((role): role is string => typeof role === 'string') : []
  } catch {
    return []
  }
}

export function isOperator(token: string | undefined): boolean {
  return rolesFromAccessToken(token).includes('operator')
}
