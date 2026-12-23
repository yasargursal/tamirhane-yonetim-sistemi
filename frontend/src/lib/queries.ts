import { keepPreviousData, queryOptions } from '@tanstack/react-query'
import { api } from './api'
import {
  type Account,
  type Assignee,
  type Collections,
  type Customer,
  type CustomerDetail,
  type Debtor,
  type Me,
  type Part,
  type StatusChange,
  type StockMovement,
  type User,
  type VehicleHistory,
  type WorkOrder,
  type WorkOrderSummary,
} from './types'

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

export const workOrderQuery = (id: string) =>
  queryOptions({
    queryKey: ['work-orders', id],
    queryFn: () => api<WorkOrder>(`/work-orders/${encodeURIComponent(id)}`),
  })

export const statusHistoryQuery = (id: string) =>
  queryOptions({
    queryKey: ['work-orders', id, 'status-changes'],
    queryFn: () =>
      api<StatusChange[]>(
        `/work-orders/${encodeURIComponent(id)}/status-changes`
      ),
  })

export const assigneesQuery = queryOptions({
  queryKey: ['assignees'],
  queryFn: () => api<Assignee[]>('/work-orders/assignees'),
})

export const partsQuery = (filter: {
  search: string
  low?: boolean
  includeInactive?: boolean
}) =>
  queryOptions({
    queryKey: ['parts', 'list', filter],
    queryFn: () =>
      api<Part[]>(
        `/parts?${new URLSearchParams({
          search: filter.search,
          low: String(filter.low ?? false),
          includeInactive: String(filter.includeInactive ?? false),
        })}`
      ),
    placeholderData: keepPreviousData, // yazarken liste kaybolup geri gelmesin
  })

export const customersQuery = (search: string) =>
  queryOptions({
    queryKey: ['customers', 'list', search],
    queryFn: () =>
      api<Customer[]>(`/customers?search=${encodeURIComponent(search)}`),
    placeholderData: keepPreviousData,
  })

export const customerQuery = (id: string) =>
  queryOptions({
    queryKey: ['customers', 'detail', id],
    queryFn: () => api<CustomerDetail>(`/customers/${encodeURIComponent(id)}`),
  })

export const partQuery = (id: string) =>
  queryOptions({
    queryKey: ['parts', 'detail', id],
    queryFn: () => api<Part>(`/parts/${encodeURIComponent(id)}`),
  })

export const stockMovementsQuery = (partId: string) =>
  queryOptions({
    queryKey: ['parts', 'movements', partId],
    queryFn: () =>
      api<StockMovement[]>(`/parts/${encodeURIComponent(partId)}/movements`),
  })

export const debtorsQuery = queryOptions({
  queryKey: ['accounts', 'debtors'],
  queryFn: () => api<Debtor[]>('/debtors'),
})

// Anahtar 'accounts' ile başlar: ödeme alınınca borçlarla birlikte yenilenir.
export const collectionsQuery = queryOptions({
  queryKey: ['accounts', 'collections'],
  queryFn: () => api<Collections>('/collections'),
})

export const accountQuery = (customerId: string) =>
  queryOptions({
    queryKey: ['accounts', 'detail', customerId],
    queryFn: () =>
      api<Account>(`/customers/${encodeURIComponent(customerId)}/account`),
  })

export const usersQuery = queryOptions({
  queryKey: ['users'],
  queryFn: () => api<User[]>('/users'),
})
