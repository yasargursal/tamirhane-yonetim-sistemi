import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, newIdempotencyKey } from '@/lib/api'
import { type PurchaseOrder } from '@/lib/types'

/** Sipariş verir (yol boş), teslim alır veya iptal eder. */
export function useChangePurchase(
  path: '' | `/${string}/receipt` | `/${string}/cancellation`,
  onDone?: (order: PurchaseOrder) => void
) {
  const queryClient = useQueryClient()
  // Form açık kaldıkça aynı kalır: düğmeye yeniden basılırsa ikinci sipariş açılmaz.
  const [idempotencyKey] = useState(newIdempotencyKey)
  return useMutation({
    mutationFn: (body?: unknown) =>
      api<PurchaseOrder>(`/purchase-orders${path}`, {
        method: 'POST',
        body,
        idempotencyKey,
      }),
    onSuccess: (order) => {
      queryClient.setQueryData(['purchasing', 'detail', order.id], order)
      onDone?.(order)
    },
    // Hatada da yenilenir: siparişi bu sırada başka biri teslim almış olabilir.
    onSettled: () => {
      for (const key of ['purchasing', 'parts', 'suppliers'])
        queryClient.invalidateQueries({ queryKey: [key] })
    },
  })
}
