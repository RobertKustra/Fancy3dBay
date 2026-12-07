import Alert from '@mui/material/Alert'
import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { useCurrentCustomer, useDownloadModel, useMyJobs } from '../api/queries'
import { ErrorAlert } from '../components/ErrorAlert'
import { StatusChip } from '../components/StatusChip'
import { UploadForm } from '../components/UploadForm'
import { formatBytes, formatDate } from '../format'

export function MyJobsPage() {
  const customer = useCurrentCustomer(true)
  const approved = customer.data?.status === 'Approved'
  const jobs = useMyJobs(approved)
  const download = useDownloadModel()

  if (customer.isPending) {
    return <CircularProgress aria-label="Loading account" />
  }

  if (customer.isError) {
    return <ErrorAlert error={customer.error} />
  }

  if (customer.data.status === 'Pending') {
    return (
      <Alert severity="info">
        Your account is waiting for approval. You can send models as soon as the operator approves it.
      </Alert>
    )
  }

  if (customer.data.status === 'Rejected') {
    return <Alert severity="error">Your registration was rejected. Please contact the operator.</Alert>
  }

  return (
    <Stack spacing={3}>
      <UploadForm />

      <Typography variant="h5">My models</Typography>
      <ErrorAlert error={jobs.error ?? download.error} />
      {jobs.isPending ? (
        <CircularProgress aria-label="Loading models" />
      ) : jobs.data?.length === 0 ? (
        <Typography color="text.secondary">You have not sent any models yet.</Typography>
      ) : (
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Title</TableCell>
              <TableCell>File</TableCell>
              <TableCell>Sent</TableCell>
              <TableCell>Status</TableCell>
              <TableCell />
            </TableRow>
          </TableHead>
          <TableBody>
            {jobs.data?.map((job) => (
              <TableRow key={job.id}>
                <TableCell>{job.title}</TableCell>
                <TableCell>
                  {job.fileName} ({formatBytes(job.fileSizeBytes)})
                </TableCell>
                <TableCell>{formatDate(job.submittedAt)}</TableCell>
                <TableCell>
                  <Stack spacing={0.5} sx={{ alignItems: 'flex-start' }}>
                    <StatusChip status={job.status} />
                    {job.rejectionReason && (
                      <Typography variant="caption" color="error">
                        {job.rejectionReason}
                      </Typography>
                    )}
                  </Stack>
                </TableCell>
                <TableCell align="right">
                  <Button size="small" onClick={() => download.mutate({ id: job.id, fileName: job.fileName })}>
                    Download
                  </Button>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}
    </Stack>
  )
}
