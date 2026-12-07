import Alert from '@mui/material/Alert'

export function ErrorAlert({ error }: { error: Error | null }) {
  return error ? <Alert severity="error">{error.message}</Alert> : null
}
