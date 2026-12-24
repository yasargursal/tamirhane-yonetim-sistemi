import {
  infiniteQueryOptions,
  keepPreviousData,
  queryOptions,
} from '@tanstack/react-query'
import { api } from './api'
import {
  type Account,
  type Appointment,
  type Assignee,
  type AuditEntry,
  type Collections,
  type Customer,
  type CustomerDetail,
  type Debtor,
  type Me,
  type Part,
  type Profit,
  type ProfitTotals,
  type PurchaseNeed,
  type PurchaseOrder,
  type PurchaseOrderSummary,
  type ServiceReminder,
  type StatusChange,
  type StockMovement,
  type Supplier,
  type SupplierAccount,
  type SupplierBalance,
  type SupplierPurchase,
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

/** Şifre yalnızca herkese açık demo sürümünde doludur. */
export const demoQuery = queryOptions({
  queryKey: ['demo'],
  queryFn: () => api<{ password: string | null }>('/demo'),
  staleTime: Infinity,
})

export const openOrdersQuery = queryOptions({
  queryKey: ['work-orders', 'open'],
  queryFn: () =>
    api<WorkOrderSummary[]>(
      '/work-orders?status=waiting&status=in_progress&status=ready'
    ),
})

export type OrderFilter = {
  q?: string
  status?: 'open' | 'delivered' | 'cancelled'
  from?: string
  to?: string
}

const PAGE_SIZE = 30

export const workOrderListQuery = (filter: OrderFilter) =>
  infiniteQueryOptions({
    queryKey: ['work-orders', 'list', filter],
    queryFn: ({ pageParam }) => {
      const params = new URLSearchParams({ limit: String(PAGE_SIZE) })
      const statuses =
        filter.status === 'open'
          ? ['waiting', 'in_progress', 'ready']
          : filter.status
            ? [filter.status]
            : []
      for (const status of statuses) params.append('status', status)
      if (filter.q) params.set('search', filter.q)
      if (filter.from) params.set('from', filter.from)
      if (filter.to) params.set('to', filter.to)
      if (pageParam !== null) params.set('before', String(pageParam))
      return api<WorkOrderSummary[]>(`/work-orders?${params}`)
    },
    initialPageParam: null as number | null,
    getNextPageParam: (page) =>
      page.length === PAGE_SIZE ? page[page.length - 1].number : null,
    placeholderData: keepPreviousData,
  })

export type ActivityFilter = {
  entities: string[]
  userId?: string
  from?: string
  to?: string
}

export const activityQuery = (filter: ActivityFilter) =>
  infiniteQueryOptions({
    queryKey: ['activity', filter],
    queryFn: ({ pageParam }) => {
      const params = new URLSearchParams({ limit: String(PAGE_SIZE) })
      for (const entity of filter.entities) params.append('entity', entity)
      if (filter.userId) params.set('userId', filter.userId)
      if (filter.from) params.set('from', filter.from)
      if (filter.to) params.set('to', filter.to)
      if (pageParam) params.set('before', pageParam)
      return api<AuditEntry[]>(`/audit-entries?${params}`)
    },
    initialPageParam: null as string | null,
    getNextPageParam: (page) =>
      page.length === PAGE_SIZE ? page[page.length - 1].id : null,
    placeholderData: keepPreviousData,
    // Her işlem buraya bir satır ekler. Ekran her açılışta yenilenir ki eski liste görünmesin.
    staleTime: 0,
  })

/** to verilmezse yalnızca from günü. */
export const appointmentsQuery = (from: string, to = from) =>
  queryOptions({
    queryKey: ['appointments', from, to],
    queryFn: () => api<Appointment[]>(`/appointments?from=${from}&to=${to}`),
  })

export const serviceRemindersQuery = queryOptions({
  queryKey: ['service-reminders'],
  queryFn: () => api<ServiceReminder[]>('/service-reminders'),
  // Teslim, randevu ve müşteri düzeltmesi de listeyi değiştirir. Her açılışta yenilenir.
  staleTime: 0,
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

export const partCostQuery = (id: string) =>
  queryOptions({
    queryKey: ['parts', 'cost', id],
    queryFn: () =>
      api<{ purchasePrice: number | null }>(
        `/parts/${encodeURIComponent(id)}/cost`
      ),
  })

export const stockMovementsQuery = (partId: string) =>
  queryOptions({
    queryKey: ['parts', 'movements', partId],
    queryFn: () =>
      api<StockMovement[]>(`/parts/${encodeURIComponent(partId)}/movements`),
  })

export const suppliersQuery = (includeInactive = false) =>
  queryOptions({
    queryKey: ['suppliers', 'list', includeInactive],
    queryFn: () =>
      api<Supplier[]>(`/suppliers?includeInactive=${includeInactive}`),
    placeholderData: keepPreviousData,
  })

export const supplierQuery = (id: string) =>
  queryOptions({
    queryKey: ['suppliers', 'detail', id],
    queryFn: () => api<Supplier>(`/suppliers/${encodeURIComponent(id)}`),
  })

export const supplierPurchasesQuery = (id: string) =>
  infiniteQueryOptions({
    queryKey: ['suppliers', 'purchases', id],
    queryFn: ({ pageParam }) => {
      const params = new URLSearchParams({ limit: String(PAGE_SIZE) })
      if (pageParam) params.set('before', pageParam)
      return api<SupplierPurchase[]>(
        `/suppliers/${encodeURIComponent(id)}/purchases?${params}`
      )
    },
    initialPageParam: null as string | null,
    getNextPageParam: (page) =>
      page.length === PAGE_SIZE ? page[page.length - 1].id : null,
  })

export const supplierBalancesQuery = queryOptions({
  queryKey: ['suppliers', 'balances'],
  queryFn: () => api<SupplierBalance[]>('/suppliers/balances'),
})

export const supplierAccountQuery = (id: string) =>
  queryOptions({
    queryKey: ['suppliers', 'account', id],
    queryFn: () =>
      api<SupplierAccount>(`/suppliers/${encodeURIComponent(id)}/account`),
  })

export const purchaseNeedsQuery = queryOptions({
  queryKey: ['purchasing', 'needs'],
  queryFn: () => api<PurchaseNeed[]>('/purchase-needs'),
  staleTime: 0, // iş emrine eklenen her parça listeyi değiştirebilir
})

export const purchaseOrdersQuery = (openOnly: boolean) =>
  infiniteQueryOptions({
    queryKey: ['purchasing', 'list', openOnly],
    queryFn: ({ pageParam }) => {
      const params = new URLSearchParams({ limit: String(PAGE_SIZE) })
      if (openOnly) params.set('open', 'true')
      if (pageParam !== null) params.set('before', String(pageParam))
      return api<PurchaseOrderSummary[]>(`/purchase-orders?${params}`)
    },
    initialPageParam: null as number | null,
    getNextPageParam: (page) =>
      page.length === PAGE_SIZE ? page[page.length - 1].number : null,
    placeholderData: keepPreviousData,
  })

export const purchaseOrderQuery = (id: string) =>
  queryOptions({
    queryKey: ['purchasing', 'detail', id],
    queryFn: () =>
      api<PurchaseOrder>(`/purchase-orders/${encodeURIComponent(id)}`),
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

// Anahtarlar 'work-orders' ile başlar: iş emri değişince veya teslim edilince yenilenir.
export const profitQuery = queryOptions({
  queryKey: ['work-orders', 'profit'],
  queryFn: () => api<Profit>('/profit'),
})

export const orderProfitQuery = (id: string) =>
  queryOptions({
    queryKey: ['work-orders', id, 'profit'],
    queryFn: () =>
      api<ProfitTotals>(`/work-orders/${encodeURIComponent(id)}/profit`),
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
