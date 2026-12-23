import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { type WorkOrder } from '@/lib/types'

type Change = { path?: string; method: string; body?: unknown }

/** İş emrini değiştirir. API her değişiklikte son hali döndüğü için ekran hemen güncellenir. */
export function useChangeOrder(id: string, onDone?: () => void) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ path = '', ...options }: Change) =>
      api<WorkOrder>(`/work-orders/${id}${path}`, options),
    onSuccess: (order) => {
      queryClient.setQueryData(['work-orders', id], order)
      onDone?.()
    },
    // Hata sonrasında da yenilenir: başka biri iş emrini kapatmış veya parçayı kullanmış olabilir.
    onSettled: () => {
      for (const key of [
        'work-orders',
        'vehicle-history',
        'customers',
        'parts',
        'accounts',
      ])
        queryClient.invalidateQueries({ queryKey: [key] })
    },
  })
}
