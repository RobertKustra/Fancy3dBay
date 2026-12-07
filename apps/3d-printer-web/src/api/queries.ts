import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useApi } from './ApiProvider'
import { unwrap } from './client'
import type { components } from './schema'

const POLL_MS = 30_000

/** Registers the signed-in user on first call and returns the same record afterwards. */
export function useCurrentCustomer(enabled: boolean) {
  const api = useApi()
  return useQuery({
    queryKey: ['customer', 'me'],
    queryFn: async () => unwrap(await api.PUT('/api/customers/me')),
    enabled,
  })
}

export function useMyJobs(enabled: boolean) {
  const api = useApi()
  return useQuery({
    queryKey: ['jobs', 'mine'],
    queryFn: async () => unwrap(await api.GET('/api/print-jobs/mine')),
    enabled,
    refetchInterval: POLL_MS,
  })
}

export function useQueue() {
  const api = useApi()
  return useQuery({
    queryKey: ['jobs', 'queue'],
    queryFn: async () => unwrap(await api.GET('/api/print-jobs/queue')),
    refetchInterval: POLL_MS,
  })
}

export function usePendingCustomers() {
  const api = useApi()
  return useQuery({
    queryKey: ['customers', 'pending'],
    queryFn: async () => unwrap(await api.GET('/api/customers', { params: { query: { status: 'Pending' } } })),
    refetchInterval: POLL_MS,
  })
}

export interface UploadInput {
  title: string
  notes: string
  file: File
}

export function useSubmitJob() {
  const api = useApi()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ title, notes, file }: UploadInput) =>
      unwrap(
        await api.POST('/api/print-jobs', {
          // The generated schema cannot describe a file part, so the form is built by hand.
          body: { title, notes: notes || null, file: file as unknown as components['schemas']['IFormFile'] },
          bodySerializer: () => {
            const form = new FormData()
            form.append('title', title)
            if (notes) {
              form.append('notes', notes)
            }
            form.append('file', file)
            return form
          },
        }),
      ),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['jobs'] }),
  })
}

export type JobAction = 'accept' | 'printed'

export function useJobAction() {
  const api = useApi()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, action }: { id: string; action: JobAction }) =>
      unwrap(
        action === 'accept'
          ? await api.POST('/api/print-jobs/{id}/accept', { params: { path: { id } } })
          : await api.POST('/api/print-jobs/{id}/printed', { params: { path: { id } } }),
      ),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['jobs'] }),
  })
}

export function useRejectJob() {
  const api = useApi()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason: string }) =>
      unwrap(await api.POST('/api/print-jobs/{id}/reject', { params: { path: { id } }, body: { reason } })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['jobs'] }),
  })
}

export function useCustomerDecision() {
  const api = useApi()
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, decision }: { id: string; decision: 'approve' | 'reject' }) =>
      unwrap(
        decision === 'approve'
          ? await api.POST('/api/customers/{id}/approve', { params: { path: { id } } })
          : await api.POST('/api/customers/{id}/reject', { params: { path: { id } } }),
      ),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['customers'] }),
  })
}

/** Fetches the model with the user's token and hands it to the browser as a file download. */
export function useDownloadModel() {
  const api = useApi()
  return useMutation({
    mutationFn: async ({ id, fileName }: { id: string; fileName: string }) => {
      const { data, response } = await api.GET('/api/print-jobs/{id}/model', {
        params: { path: { id } },
        parseAs: 'blob',
      })
      if (!response.ok || !data) {
        throw new Error(`Download failed (${response.status})`)
      }

      const url = URL.createObjectURL(data)
      const link = document.createElement('a')
      link.href = url
      link.download = fileName
      link.click()
      URL.revokeObjectURL(url)
    },
  })
}
