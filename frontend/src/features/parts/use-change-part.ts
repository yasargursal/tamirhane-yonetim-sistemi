import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, newIdempotencyKey } from '@/lib/api'
import { type Part } from '@/lib/types'

type Change = { path?: string; method: string; body: unknown }

/** Parçayı değiştirir. id yoksa yeni parça ekler. */
export function useChangePart(
  id: string | null,
  onDone?: (part: Part) => void
) {
  const queryClient = useQueryClient()
  // Form açık kaldıkça aynı kalır: bağlantı kopup düğmeye yeniden basılırsa stok iki kez değişmez.
  const [idempotencyKey] = useState(newIdempotencyKey)
  return useMutation({
    mutationFn: ({ path = '', ...options }: Change) =>
      api<Part>(id ? `/parts/${id}${path}` : '/parts', {
        ...options,
        idempotencyKey,
      }),
    onSuccess: (part) => {
      queryClient.setQueryData(['parts', 'detail', part.id], part)
      onDone?.(part)
    },
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey: ['parts'] })
      queryClient.invalidateQueries({ queryKey: ['suppliers'] }) // alım geçmişi
      queryClient.invalidateQueries({ queryKey: ['purchasing'] }) // azalan parçalar
    },
  })
}
