import { Link } from '@tanstack/react-router'
import { formatDate } from '@/lib/format'
import { type WorkOrderSummary } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Plate } from '@/components/plate'
import { StatusBadge } from '@/components/status-badge'

/** Telefonda üç satırlık kart, geniş ekranda tablo gibi hizalı sütunlar. */
export function OrderList({
  orders,
  hideCustomer = false,
}: {
  orders: WorkOrderSummary[]
  /** Müşterinin kendi sayfasında adı her satırda tekrarlanmasın. */
  hideCustomer?: boolean
}) {
  return (
    <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
      {orders.map((order) => (
        <li key={order.id}>
          <Link
            to='/work-orders/$id'
            params={{ id: order.id }}
            className={cn(
              'grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-1.5 p-4 outline-none hover:bg-accent/60 focus-visible:bg-accent lg:px-5',
              hideCustomer
                ? 'lg:grid-cols-[8.5rem_minmax(0,1fr)_8.5rem_7rem]'
                : 'lg:grid-cols-[8.5rem_minmax(0,1fr)_minmax(0,12rem)_8.5rem_7rem]'
            )}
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
            {!hideCustomer && (
              <span className='min-w-0 text-sm break-words text-muted-foreground'>
                {order.customerName}
              </span>
            )}
            <span
              className={cn(
                'text-sm text-muted-foreground tabular-nums lg:text-right',
                !hideCustomer && 'text-right'
              )}
            >
              {formatDate(order.createdAt)}
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
