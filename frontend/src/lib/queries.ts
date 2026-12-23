import { queryOptions } from '@tanstack/react-query'
import { api } from './api'
import { type Me, type VehicleHistory, type WorkOrderSummary } from './types'

export const meQuery = queryOptions({
  queryKey: ['me'],
  queryFn: () => api<Me>('/auth/me'),
  staleTime: 5 * 60 * 1000,
})

export const openOrdersQuery = queryOptions({
  queryKey: ['work-orders', 'open'],
  queryFn: () =>
    api<WorkOrderSummary[]>(
      '/work-orders?status=waiting&status=in_progress&status=ready'
    ),
})

export const vehicleHistoryQuery = (plate: string) =>
  queryOptions({
    queryKey: ['vehicle-history', plate],
    queryFn: () =>
      api<VehicleHistory>(`/vehicles/by-plate/${encodeURIComponent(plate)}`),
  })
