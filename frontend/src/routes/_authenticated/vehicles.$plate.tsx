import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, Phone } from 'lucide-react'
import { ApiError } from '@/lib/api'
import { formatDate, formatMoney, formatNumber } from '@/lib/format'
import { vehicleHistoryQuery } from '@/lib/queries'
import { type VehicleHistory, type WorkOrder } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { Plate } from '@/components/plate'
import { StatusBadge } from '@/components/status-badge'

export const Route = createFileRoute('/_authenticated/vehicles/$plate')({
  component: VehiclePage,
})

function VehiclePage() {
  const { plate } = Route.useParams()
  const { data, error, refetch } = useQuery(vehicleHistoryQuery(plate))

  return (
    <div className='space-y-6'>
      <Link
        to='/'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Plaka ara
      </Link>
      <h1>
        <Plate plate={data?.vehicle.plate ?? plate} size='lg' />
      </h1>
      {data ? (
        <History {...data} />
      ) : error instanceof ApiError && error.status === 404 ? (
        <p>Bu plaka kayıtlı değil. Plakayı kontrol edip yeniden ara.</p>
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-48 w-full' />
      )}
    </div>
  )
}

function History({ vehicle, customer, workOrders }: VehicleHistory) {
  const vehicleName = [vehicle.brand, vehicle.model, vehicle.year]
    .filter(Boolean)
    .join(' ')
  return (
    <>
      <section className='flex flex-wrap items-center justify-between gap-3'>
        <div>
          <p className='text-xl font-semibold'>{customer.fullName}</p>
          {vehicleName && (
            <p className='text-muted-foreground'>{vehicleName}</p>
          )}
        </div>
        {customer.phone && (
          <Button asChild variant='outline' className='h-11 bg-card text-base'>
            <a href={`tel:${customer.phone.replace(/\s/g, '')}`}>
              <Phone />
              {customer.phone}
            </a>
          </Button>
        )}
      </section>
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>Yapılan işler</h2>
        {workOrders.length === 0 && (
          <p className='text-muted-foreground'>
            Bu araca henüz iş emri açılmamış.
          </p>
        )}
        {workOrders.map((order) => (
          <WorkOrderCard
            key={order.id}
            order={order}
            // Araç satıldıysa eski işin kime yapıldığı görünsün.
            previousOwner={
              order.customerId === customer.id ? null : order.customerName
            }
          />
        ))}
      </section>
    </>
  )
}

function WorkOrderCard({
  order,
  previousOwner,
}: {
  order: WorkOrder
  previousOwner: string | null
}) {
  const details = [
    formatDate(order.createdAt),
    order.odometerKm !== null && `${formatNumber(order.odometerKm)} km`,
    order.assignedUserName,
  ].filter(Boolean)

  return (
    <article className='rounded-lg border bg-card p-4'>
      <div className='flex items-start justify-between gap-3'>
        <h3 className='min-w-0 font-semibold break-words'>{order.complaint}</h3>
        <StatusBadge status={order.status} />
      </div>
      <p className='mt-1 text-sm text-muted-foreground'>{details.join(', ')}</p>
      {previousOwner && (
        <p className='mt-1 text-sm'>O zamanki sahibi: {previousOwner}</p>
      )}
      {order.items.length > 0 && (
        <table className='mt-4 w-full'>
          <caption className='sr-only'>Parça ve işçilikler</caption>
          <thead className='sr-only'>
            <tr>
              <th>Açıklama</th>
              <th>Tutar</th>
            </tr>
          </thead>
          <tbody className='divide-y border-y'>
            {order.items.map((item) => (
              <tr key={item.id}>
                <td className='py-2 pr-3 break-words'>
                  {item.description}
                  {item.quantity !== 1 && (
                    <span className='block text-sm text-muted-foreground tabular-nums'>
                      {formatNumber(item.quantity)} ×{' '}
                      {formatMoney(item.unitPrice)}
                    </span>
                  )}
                </td>
                <td className='py-2 text-right align-top whitespace-nowrap tabular-nums'>
                  {formatMoney(item.total)}
                </td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr className='font-semibold'>
              <th scope='row' className='pt-3 text-left'>
                Toplam
              </th>
              <td className='pt-3 text-right tabular-nums'>
                {formatMoney(order.total)}
              </td>
            </tr>
          </tfoot>
        </table>
      )}
    </article>
  )
}
