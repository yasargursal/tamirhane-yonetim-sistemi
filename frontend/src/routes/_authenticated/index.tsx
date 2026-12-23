import { useId } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute, useNavigate } from '@tanstack/react-router'
import {
  CarFront,
  CircleCheckBig,
  Clock3,
  Wrench,
  type LucideIcon,
} from 'lucide-react'
import { formatDate } from '@/lib/format'
import { openOrdersQuery } from '@/lib/queries'
import { type WorkOrderStatus, type WorkOrderSummary } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { Plate } from '@/components/plate'
import { PlateSearch } from '@/components/plate-search'
import { StatusBadge } from '@/components/status-badge'

type Filter =
  Extract<WorkOrderStatus, 'waiting' | 'in_progress' | 'ready'> | 'all'

const filters: {
  value: Filter
  label: string
  icon: LucideIcon
  iconClass: string
}[] = [
  {
    value: 'all',
    label: 'Hepsi',
    icon: CarFront,
    iconClass: 'bg-primary/10 text-primary',
  },
  {
    value: 'waiting',
    label: 'Bekliyor',
    icon: Clock3,
    iconClass: 'bg-waiting/12 text-waiting',
  },
  {
    value: 'in_progress',
    label: 'Yapılıyor',
    icon: Wrench,
    iconClass: 'bg-in-progress/12 text-in-progress',
  },
  {
    value: 'ready',
    label: 'Hazır',
    icon: CircleCheckBig,
    iconClass: 'bg-ready/12 text-ready',
  },
]

// Filtre adreste durur: iş emrine girip geri dönünce seçim kaybolmaz.
export const Route = createFileRoute('/_authenticated/')({
  component: Home,
  validateSearch: (search): { status?: Filter } => ({
    status: filters.find((f) => f.value === search.status)?.value,
  }),
})

function Home() {
  return (
    <div className='space-y-8'>
      <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-6'>
        <PlateSearch />
      </div>
      <section className='space-y-4'>
        <h2 className='text-lg font-semibold'>Şu an dükkanda</h2>
        <OpenOrders />
      </section>
    </div>
  )
}

function OpenOrders() {
  const { data: orders, error, refetch } = useQuery(openOrdersQuery)
  const { status: filter = 'all' } = Route.useSearch()

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!orders) return <Skeleton className='h-40 w-full' />
  if (orders.length === 0)
    return <p className='text-muted-foreground'>Açık iş emri yok.</p>

  const visible =
    filter === 'all' ? orders : orders.filter((o) => o.status === filter)

  return (
    <>
      <StatusFilter orders={orders} value={filter} />
      {visible.length === 0 ? (
        <p className='text-muted-foreground'>Bu durumda araç yok.</p>
      ) : (
        <OrderList orders={visible} />
      )}
    </>
  )
}

/** Hem özet hem filtre. Altta gerçek radio var, klavyeyle de seçilir. */
function StatusFilter({
  orders,
  value,
}: {
  orders: WorkOrderSummary[]
  value: Filter
}) {
  const name = useId()
  const navigate = useNavigate()

  return (
    <fieldset className='grid grid-cols-2 gap-3 md:grid-cols-4'>
      <legend className='sr-only'>Duruma göre göster</legend>
      {filters.map(({ value: status, label, icon: Icon, iconClass }) => (
        <label
          key={status}
          className='flex cursor-pointer items-center justify-between gap-2 rounded-xl border bg-card p-4 shadow-xs hover:border-input has-checked:border-primary has-checked:ring-1 has-checked:ring-primary has-focus-visible:ring-[3px] has-focus-visible:ring-ring/50'
        >
          <input
            type='radio'
            name={name}
            className='sr-only'
            checked={value === status}
            onChange={() =>
              navigate({
                to: '/',
                search: { status: status === 'all' ? undefined : status },
                replace: true,
              })
            }
          />
          <span>
            <span className='block text-2xl leading-tight font-semibold tabular-nums'>
              {status === 'all'
                ? orders.length
                : orders.filter((o) => o.status === status).length}
            </span>{' '}
            <span className='block text-sm text-muted-foreground'>{label}</span>
          </span>
          <span
            className={cn(
              'flex size-10 shrink-0 items-center justify-center rounded-lg',
              iconClass
            )}
          >
            <Icon className='size-5' />
          </span>
        </label>
      ))}
    </fieldset>
  )
}

/** Telefonda üç satırlık kart, geniş ekranda tablo gibi hizalı sütunlar. */
function OrderList({ orders }: { orders: WorkOrderSummary[] }) {
  return (
    <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
      {orders.map((order) => (
        <li key={order.id}>
          <Link
            to='/work-orders/$id'
            params={{ id: order.id }}
            className='grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-1.5 p-4 outline-none hover:bg-accent/60 focus-visible:bg-accent lg:grid-cols-[8.5rem_minmax(0,1fr)_minmax(0,12rem)_8.5rem_7rem] lg:px-5'
          >
            <span className='flex'>
              <Plate plate={order.plate} />
            </span>
            <span className='justify-self-end lg:order-last'>
              <StatusBadge status={order.status} />
            </span>
            <span className='col-span-2 pt-1 font-medium break-words lg:col-span-1 lg:pt-0'>
              {order.complaint}
            </span>
            <span className='min-w-0 text-sm break-words text-muted-foreground'>
              {order.customerName}
            </span>
            <span className='text-right text-sm text-muted-foreground tabular-nums'>
              {formatDate(order.createdAt)}
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
