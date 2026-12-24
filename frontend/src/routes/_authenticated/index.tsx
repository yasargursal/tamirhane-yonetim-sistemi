import { useId } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute, useNavigate } from '@tanstack/react-router'
import {
  CarFront,
  ChevronRight,
  CircleCheckBig,
  Clock3,
  Wrench,
  type LucideIcon,
} from 'lucide-react'
import { openOrdersQuery } from '@/lib/queries'
import { type WorkOrderStatus, type WorkOrderSummary } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { PlateSearch } from '@/components/plate-search'
import { TodayAppointments } from '@/features/appointments/today-appointments'
import { RemindersLink } from '@/features/reminders/reminders-link'
import { OrderList } from '@/features/work-orders/order-list'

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
      <TodayAppointments />
      <RemindersLink />
      <section className='space-y-4'>
        <div className='flex items-center justify-between gap-3'>
          <h2 className='text-lg font-semibold'>Şu an dükkanda</h2>
          <Link
            to='/work-orders'
            className='inline-flex h-11 items-center gap-1 font-medium text-primary'
          >
            Bütün iş emirleri
            <ChevronRight className='size-4' />
          </Link>
        </div>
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
