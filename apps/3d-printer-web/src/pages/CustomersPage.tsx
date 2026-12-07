import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { useCustomerDecision, usePendingCustomers } from '../api/queries'
import { ErrorAlert } from '../components/ErrorAlert'
import { formatDate } from '../format'

export function CustomersPage() {
  const pending = usePendingCustomers()
  const decision = useCustomerDecision()

  return (
    <Stack spacing={2}>
      <Typography variant="h5">Registrations waiting for approval</Typography>
      <ErrorAlert error={pending.error ?? decision.error} />

      {pending.isPending ? (
        <CircularProgress aria-label="Loading registrations" />
      ) : pending.data?.length === 0 ? (
        <Typography color="text.secondary">No registrations are waiting for approval.</Typography>
      ) : (
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Name</TableCell>
              <TableCell>Email</TableCell>
              <TableCell>Registered</TableCell>
              <TableCell />
            </TableRow>
          </TableHead>
          <TableBody>
            {pending.data?.map((customer) => (
              <TableRow key={customer.id}>
                <TableCell>{customer.displayName}</TableCell>
                <TableCell>{customer.email}</TableCell>
                <TableCell>{formatDate(customer.registeredAt)}</TableCell>
                <TableCell align="right">
                  <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end' }}>
                    <Button size="small" onClick={() => decision.mutate({ id: customer.id, decision: 'approve' })}>
                      Approve
                    </Button>
                    <Button
                      size="small"
                      color="error"
                      onClick={() => decision.mutate({ id: customer.id, decision: 'reject' })}
                    >
                      Reject
                    </Button>
                  </Stack>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}
    </Stack>
  )
}
