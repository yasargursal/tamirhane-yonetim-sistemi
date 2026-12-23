import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { type Part } from '@/lib/types'

type Change = { path?: string; method: string; body: unknown }

/** Parçayı değiştirir. id yoksa yeni parça ekler. */
export function useChangePart(
  id: string | null,
  onDone?: (part: Part) => void
) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ path = '', ...options }: Change) =>
      api<Part>(id ? `/parts/${id}${path}` : '/parts', options),
    onSuccess: (part) => {
      queryClient.setQueryData(['parts', 'detail', part.id], part)
      onDone?.(part)
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['parts'] }),
  })
}
