import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'

/** Aracın bakım planını değiştirir veya "haber verildi" işaretini koyar. */
export function useChangeService(
  vehicleId: string,
  path: 'next-service' | 'service-reminder',
  onDone?: () => void
) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: unknown) =>
      api(`/vehicles/${vehicleId}/${path}`, { method: 'PUT', body }),
    // Liste yenilenene kadar düğme kapalı kalsın diye beklenir.
    onSettled: () =>
      Promise.all(
        ['service-reminders', 'vehicle-history', 'work-orders'].map((key) =>
          queryClient.invalidateQueries({ queryKey: [key] })
        )
      ),
    onSuccess: onDone,
  })
}
