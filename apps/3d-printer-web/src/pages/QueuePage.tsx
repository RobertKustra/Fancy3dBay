import Button from '@mui/material/Button'
import CircularProgress from '@mui/material/CircularProgress'
import Stack from '@mui/material/Stack'
import Table from '@mui/material/Table'
import TableBody from '@mui/material/TableBody'
import TableCell from '@mui/material/TableCell'
import TableHead from '@mui/material/TableHead'
import TableRow from '@mui/material/TableRow'
import Typography from '@mui/material/Typography'
import { useState } from 'react'
import { useDownloadModel, useJobAction, useQueue, useRejectJob } from '../api/queries'
import type { PrintJob } from '../api/types'
import { ErrorAlert } from '../components/ErrorAlert'
import { RejectDialog } from '../components/RejectDialog'
import { StatusChip } from '../components/StatusChip'
import { formatBytes, formatDate } from '../format'

export function QueuePage() {
  const queue = useQueue()
  const action = useJobAction()
  const reject = useRejectJob()
  const download = useDownloadModel()
  const [rejecting, setRejecting] = useState<PrintJob | null>(null)

  return (
    <Stack spacing={2}>
      <Typography variant="h5">Print queue</Typography>
      <ErrorAlert error={queue.error ?? action.error ?? reject.error ?? download.error} />

      {queue.isPending ? (
        <CircularProgress aria-label="Loading queue" />
      ) : queue.data?.length === 0 ? (
        <Typography color="text.secondary">Nothing is waiting to be printed.</Typography>
      ) : (
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Customer</TableCell>
              <TableCell>Title</TableCell>
              <TableCell>File</TableCell>
              <TableCell>Sent</TableCell>
              <TableCell>Status</TableCell>
              <TableCell />
            </TableRow>
          </TableHead>
          <TableBody>
            {queue.data?.map((job) => (
              <TableRow key={job.id}>
                <TableCell>{job.customerName}</TableCell>
                <TableCell>
                  {job.title}
                  {job.notes && (
                    <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
                      {job.notes}
                    </Typography>
                  )}
                </TableCell>
                <TableCell>
                  {job.fileName} ({formatBytes(job.fileSizeBytes)})
                </TableCell>
                <TableCell>{formatDate(job.submittedAt)}</TableCell>
                <TableCell>
                  <StatusChip status={job.status} />
                </TableCell>
                <TableCell align="right">
                  <Stack direction="row" spacing={1} sx={{ justifyContent: 'flex-end' }}>
                    <Button size="small" onClick={() => download.mutate({ id: job.id, fileName: job.fileName })}>
                      Download
                    </Button>
                    {job.status === 'Submitted' && (
                      <Button size="small" onClick={() => action.mutate({ id: job.id, action: 'accept' })}>
                        Accept
                      </Button>
                    )}
                    {job.status === 'Accepted' && (
                      <Button size="small" onClick={() => action.mutate({ id: job.id, action: 'printed' })}>
                        Mark printed
                      </Button>
                    )}
                    <Button size="small" color="error" onClick={() => setRejecting(job)}>
                      Reject
                    </Button>
                  </Stack>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}

      {rejecting && (
        <RejectDialog
          jobTitle={rejecting.title}
          onCancel={() => setRejecting(null)}
          onConfirm={(reason) => {
            reject.mutate({ id: rejecting.id, reason })
            setRejecting(null)
          }}
        />
      )}
    </Stack>
  )
}
