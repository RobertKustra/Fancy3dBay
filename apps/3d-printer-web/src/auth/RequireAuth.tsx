import Alert from '@mui/material/Alert'
import Box from '@mui/material/Box'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Typography from '@mui/material/Typography'
import type { ReactNode } from 'react'
import { useAuth } from 'react-oidc-context'
import { isOperator } from './roles'

/** Renders children only for signed-in users; everyone else gets a sign-in prompt. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const auth = useAuth()

  if (auth.isLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
        <CircularProgress aria-label="Signing in" />
      </Box>
    )
  }

  if (auth.error) {
    return (
      <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
        <Alert severity="error">Sign-in failed: {auth.error.message}</Alert>
        <Button variant="contained" onClick={() => void auth.signinRedirect()}>
          Try again
        </Button>
      </Stack>
    )
  }

  if (!auth.isAuthenticated) {
    return (
      <Stack spacing={2} sx={{ alignItems: 'flex-start' }}>
        <Typography variant="h4">Welcome to Fancy3DBay</Typography>
        <Typography>Sign in or create an account to send 3D models for printing.</Typography>
        <Button variant="contained" onClick={() => void auth.signinRedirect()}>
          Sign in
        </Button>
      </Stack>
    )
  }

  return children
}

export function RequireOperator({ children }: { children: ReactNode }) {
  const auth = useAuth()

  return isOperator(auth.user?.access_token) ? (
    children
  ) : (
    <Alert severity="warning">This page is for operators only.</Alert>
  )
}
