import Chip from '@mui/material/Chip'
import type { PrintJobStatus } from '../api/types'

const colors: Record<PrintJobStatus, 'default' | 'info' | 'success' | 'error'> = {
  Submitted: 'default',
  Accepted: 'info',
  Printed: 'success',
  Rejected: 'error',
}

export function StatusChip({ status }: { status: PrintJobStatus }) {
  return <Chip size="small" label={status} color={colors[status]} />
}
