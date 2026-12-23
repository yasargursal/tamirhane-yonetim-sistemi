import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { openOrdersQuery } from '@/lib/queries'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { Plate } from '@/components/plate'
import { PlateSearch } from '@/components/plate-search'
import { StatusBadge } from '@/components/status-badge'

export const Route = createFileRoute('/_authenticated/')({ component: Home })

function Home() {
  return (
    <div className='space-y-10'>
      <PlateSearch />
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>Şu an dükkanda</h2>
        <OpenOrders />
      </section>
    </div>
  )
}

function OpenOrders() {
  const { data: orders, error, refetch } = useQuery(openOrdersQuery)

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!orders) return <Skeleton className='h-20 w-full' />
  if (orders.length === 0)
    return <p className='text-muted-foreground'>Açık iş emri yok.</p>

  return (
    <ul className='divide-y overflow-hidden rounded-lg border bg-card'>
      {orders.map((order) => (
        <li key={order.id}>
          <Link
            to='/vehicles/$plate'
            params={{ plate: order.plate }}
            className='block space-y-2 p-4 outline-none hover:bg-accent focus-visible:bg-accent'
          >
            <span className='flex items-center justify-between gap-3'>
              <Plate plate={order.plate} />
              <StatusBadge status={order.status} />
            </span>
            <span className='block font-medium break-words'>
              {order.complaint}
            </span>
            <span className='block text-sm text-muted-foreground'>
              {order.customerName}
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
