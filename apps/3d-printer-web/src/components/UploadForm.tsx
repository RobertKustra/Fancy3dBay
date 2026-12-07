import Button from '@mui/material/Button'
import Paper from '@mui/material/Paper'
import Stack from '@mui/material/Stack'
import TextField from '@mui/material/TextField'
import Typography from '@mui/material/Typography'
import { useState, type FormEvent } from 'react'
import { useSubmitJob } from '../api/queries'
import { ErrorAlert } from './ErrorAlert'

const ACCEPTED_FORMATS = '.stl,.obj,.3mf'

export function UploadForm() {
  const submit = useSubmitJob()
  const [title, setTitle] = useState('')
  const [notes, setNotes] = useState('')
  const [file, setFile] = useState<File | null>(null)

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (!file) {
      return
    }

    submit.mutate(
      { title: title.trim(), notes: notes.trim(), file },
      {
        onSuccess: () => {
          setTitle('')
          setNotes('')
          setFile(null)
        },
      },
    )
  }

  return (
    <Paper component="form" onSubmit={handleSubmit} sx={{ p: 3 }}>
      <Stack spacing={2}>
        <Typography variant="h6">Send a model for printing</Typography>
        <TextField
          required
          label="Title"
          value={title}
          onChange={(event) => setTitle(event.target.value)}
          slotProps={{ htmlInput: { maxLength: 200 } }}
        />
        <TextField
          multiline
          minRows={2}
          label="Notes (material, colour, quantity)"
          value={notes}
          onChange={(event) => setNotes(event.target.value)}
          slotProps={{ htmlInput: { maxLength: 2000 } }}
        />
        <Button component="label" variant="outlined">
          {file ? file.name : 'Choose model file (STL, OBJ, 3MF)'}
          <input
            hidden
            type="file"
            aria-label="Model file"
            accept={ACCEPTED_FORMATS}
            onChange={(event) => setFile(event.target.files?.[0] ?? null)}
          />
        </Button>
        <ErrorAlert error={submit.error} />
        <Button type="submit" variant="contained" disabled={!file || title.trim() === '' || submit.isPending}>
          {submit.isPending ? 'Uploading…' : 'Upload'}
        </Button>
      </Stack>
    </Paper>
  )
}
