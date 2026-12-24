import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { type Appointment } from '@/lib/types'

/** Randevu ekler, düzeltir veya iptal eder. Hata olsa da liste yenilenir: başkası değiştirmiş olabilir. */
export function useChangeAppointment(
  path: string,
  method: 'POST' | 'PUT',
  onDone: (appointment: Appointment) => void
) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: unknown) =>
      api<Appointment>(`/appointments${path}`, { method, body }),
    onSuccess: onDone,
    onSettled: () =>
      queryClient.invalidateQueries({ queryKey: ['appointments'] }),
  })
}
