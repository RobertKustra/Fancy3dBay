import Button from '@mui/material/Button'
import Dialog from '@mui/material/Dialog'
import DialogActions from '@mui/material/DialogActions'
import DialogContent from '@mui/material/DialogContent'
import DialogTitle from '@mui/material/DialogTitle'
import TextField from '@mui/material/TextField'
import { useState } from 'react'

interface Props {
  jobTitle: string
  onCancel: () => void
  onConfirm: (reason: string) => void
}

export function RejectDialog({ jobTitle, onCancel, onConfirm }: Props) {
  const [reason, setReason] = useState('')

  return (
    <Dialog open onClose={onCancel} fullWidth maxWidth="sm">
      <DialogTitle>Reject "{jobTitle}"</DialogTitle>
      <DialogContent>
        <TextField
          autoFocus
          fullWidth
          multiline
          minRows={2}
          margin="dense"
          label="Reason shown to the customer"
          value={reason}
          onChange={(event) => setReason(event.target.value)}
          slotProps={{ htmlInput: { maxLength: 2000 } }}
        />
      </DialogContent>
      <DialogActions>
        <Button onClick={onCancel}>Cancel</Button>
        <Button color="error" disabled={reason.trim() === ''} onClick={() => onConfirm(reason.trim())}>
          Reject
        </Button>
      </DialogActions>
    </Dialog>
  )
}
