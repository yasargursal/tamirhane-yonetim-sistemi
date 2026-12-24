import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from '@tanstack/react-router'
import { api } from '@/lib/api'
import { type Appointment, type WorkOrder } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'

/** Randevudan iş emri açar ve ona geçer. Başkası daha önce açtıysa API aynı iş emrini döner. */
export function ArrivedButton({ appointment }: { appointment: Appointment }) {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const open = useMutation({
    mutationFn: () =>
      api<WorkOrder>(`/appointments/${appointment.id}/work-order`, {
        method: 'POST',
      }),
    onSuccess: (order) => {
      queryClient.setQueryData(['work-orders', order.id], order)
      navigate({ to: '/work-orders/$id', params: { id: order.id } })
    },
    // Hatada da yenilenir: randevu bu sırada iptal edilmiş olabilir.
    onSettled: () => {
      for (const key of [
        'appointments',
        'work-orders',
        'vehicle-history',
        'customers',
      ])
        queryClient.invalidateQueries({ queryKey: [key] })
    },
  })

  return (
    <div className='space-y-3'>
      <Button
        className='h-12 w-full text-base sm:w-auto sm:px-8'
        disabled={open.isPending}
        onClick={() => open.mutate()}
      >
        {open.isPending ? 'Açılıyor…' : 'Araç geldi, iş emri aç'}
      </Button>
      {open.error && <ErrorMessage>{open.error.message}</ErrorMessage>}
    </div>
  )
}
