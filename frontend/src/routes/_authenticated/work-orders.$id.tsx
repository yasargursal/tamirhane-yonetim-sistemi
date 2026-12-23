import { useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, Pencil, Plus, X } from 'lucide-react'
import { ApiError } from '@/lib/api'
import { formatDate, formatMoney, formatNumber } from '@/lib/format'
import { meQuery, workOrderQuery } from '@/lib/queries'
import { type WorkOrder, type WorkOrderStatus } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { ChoiceField } from '@/components/field'
import { Plate } from '@/components/plate'
import { StatusBadge } from '@/components/status-badge'
import { DeliveryForm } from '@/features/work-orders/delivery-form'
import { LaborForm, PartForm } from '@/features/work-orders/item-forms'
import { useChangeOrder } from '@/features/work-orders/use-change-order'
import { WorkOrderForm } from '@/features/work-orders/work-order-form'

export const Route = createFileRoute('/_authenticated/work-orders/$id')({
  component: WorkOrderPage,
})

function WorkOrderPage() {
  const { id } = Route.useParams()
  const { data: order, error, refetch } = useQuery(workOrderQuery(id))

  return (
    <div className='space-y-6'>
      <Link
        to='/'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Dükkandaki araçlar
      </Link>
      {order ? (
        <OrderDetail key={order.id} order={order} />
      ) : error instanceof ApiError && error.status === 404 ? (
        <p>Bu iş emri bulunamadı.</p>
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-64 w-full' />
      )}
    </div>
  )
}

function OrderDetail({ order }: { order: WorkOrder }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const open = order.status !== 'delivered' && order.status !== 'cancelled'

  return (
    <>
      <OrderHeader order={order} open={open} />
      {open && <StatusPicker order={order} />}
      <Items order={order} open={open} />
      {open &&
        (me.role === 'mechanic' ? (
          <p className='text-sm text-muted-foreground'>
            Teslimi kasiyer veya patron yapar.
          </p>
        ) : order.status === 'ready' ? (
          <DeliveryForm order={order} />
        ) : (
          <p className='text-sm text-muted-foreground'>
            Teslim etmek için önce durumu Hazır yap.
          </p>
        ))}
      {open && <CancelOrder id={order.id} />}
    </>
  )
}

function OrderHeader({ order, open }: { order: WorkOrder; open: boolean }) {
  const [editing, setEditing] = useState(false)
  const update = useChangeOrder(order.id, () => setEditing(false))

  if (editing && open)
    return (
      <WorkOrderForm
        initial={order}
        submitLabel='Kaydet'
        pending={update.isPending}
        error={update.error}
        onSubmit={(body) => update.mutate({ method: 'PUT', body })}
        onCancel={() => setEditing(false)}
      />
    )

  const details = [
    order.customerName,
    order.odometerKm !== null && `${formatNumber(order.odometerKm)} km`,
    order.assignedUserName,
  ].filter(Boolean)

  return (
    <header className='space-y-3'>
      <div className='flex flex-wrap items-center justify-between gap-3'>
        <Link
          to='/vehicles/$plate'
          params={{ plate: order.plate }}
          aria-label={`${order.plate} geçmişini göster`}
        >
          <Plate plate={order.plate} size='lg' />
        </Link>
        {!open && <StatusBadge status={order.status} />}
      </div>
      <div className='flex items-start justify-between gap-3'>
        <div className='min-w-0'>
          <h1 className='text-xl font-semibold break-words whitespace-pre-line'>
            {order.complaint}
          </h1>
          <p className='text-muted-foreground'>{details.join(', ')}</p>
          <p className='text-sm text-muted-foreground'>
            İş emri {order.number}, {formatDate(order.createdAt)}
          </p>
        </div>
        {open && (
          <Button
            variant='outline'
            className='h-11 bg-card'
            onClick={() => {
              update.reset()
              setEditing(true)
            }}
          >
            <Pencil />
            Düzelt
          </Button>
        )}
      </div>
    </header>
  )
}

function StatusPicker({ order }: { order: WorkOrder }) {
  const change = useChangeOrder(order.id)
  return (
    <div className='space-y-2'>
      <ChoiceField<WorkOrderStatus>
        label='Durum'
        choices={[
          { value: 'waiting', label: 'Bekliyor' },
          { value: 'in_progress', label: 'Yapılıyor' },
          { value: 'ready', label: 'Hazır' },
        ]}
        value={order.status}
        onChange={(status) =>
          change.mutate({ path: '/status', method: 'PUT', body: { status } })
        }
        disabled={change.isPending}
      />
      {change.error && <ErrorMessage>{change.error.message}</ErrorMessage>}
    </div>
  )
}

function Items({ order, open }: { order: WorkOrder; open: boolean }) {
  const [adding, setAdding] = useState<'part' | 'labor' | null>(null)
  const remove = useChangeOrder(order.id)
  const close = () => setAdding(null)

  return (
    <section className='space-y-3'>
      <h2 className='text-lg font-semibold'>Parça ve işçilik</h2>
      {order.items.length === 0 ? (
        <p className='text-muted-foreground'>Henüz bir şey eklenmedi.</p>
      ) : (
        <div className='rounded-lg border bg-card px-4'>
          <ul className='divide-y'>
            {order.items.map((item) => (
              <li key={item.id} className='flex items-center gap-2 py-2'>
                <span className='min-w-0 flex-1 py-1'>
                  <span className='block break-words'>{item.description}</span>
                  {item.quantity !== 1 && (
                    <span className='block text-sm text-muted-foreground tabular-nums'>
                      {formatNumber(item.quantity)} ×{' '}
                      {formatMoney(item.unitPrice)}
                    </span>
                  )}
                </span>
                <span className='whitespace-nowrap tabular-nums'>
                  {formatMoney(item.total)}
                </span>
                {open && (
                  <Button
                    variant='ghost'
                    className='-mr-3 size-11 text-muted-foreground'
                    aria-label={`${item.description} satırını kaldır`}
                    disabled={remove.isPending}
                    onClick={() =>
                      remove.mutate({
                        path: `/items/${item.id}`,
                        method: 'DELETE',
                      })
                    }
                  >
                    <X />
                  </Button>
                )}
              </li>
            ))}
          </ul>
          <p className='flex justify-between border-t py-3 font-semibold tabular-nums'>
            <span>Toplam</span>
            <span>{formatMoney(order.total)}</span>
          </p>
        </div>
      )}
      {remove.error && <ErrorMessage>{remove.error.message}</ErrorMessage>}
      {open && adding === null && (
        <div className='grid grid-cols-2 gap-3'>
          <Button
            variant='outline'
            className='h-12 bg-card text-base'
            onClick={() => setAdding('part')}
          >
            <Plus />
            Parça ekle
          </Button>
          <Button
            variant='outline'
            className='h-12 bg-card text-base'
            onClick={() => setAdding('labor')}
          >
            <Plus />
            İşçilik ekle
          </Button>
        </div>
      )}
      {open && adding === 'part' && (
        <PartForm orderId={order.id} onClose={close} />
      )}
      {open && adding === 'labor' && (
        <LaborForm orderId={order.id} onClose={close} />
      )}
    </section>
  )
}

function CancelOrder({ id }: { id: string }) {
  const [asking, setAsking] = useState(false)
  const cancel = useChangeOrder(id)

  if (!asking)
    return (
      <Button
        variant='ghost'
        className='-ml-3 h-11 text-destructive hover:text-destructive'
        onClick={() => setAsking(true)}
      >
        İş emrini iptal et
      </Button>
    )

  return (
    <div className='space-y-3 rounded-lg border border-destructive p-4'>
      <p>
        İş emri iptal edilsin mi? Eklenen parçalar stoğa döner. İptal edilen iş
        emri yeniden açılamaz.
      </p>
      {cancel.error && <ErrorMessage>{cancel.error.message}</ErrorMessage>}
      <div className='flex flex-wrap gap-3'>
        <Button
          variant='destructive'
          className='h-11'
          disabled={cancel.isPending}
          onClick={() =>
            cancel.mutate({
              path: '/status',
              method: 'PUT',
              body: { status: 'cancelled' },
            })
          }
        >
          Evet, iptal et
        </Button>
        <Button
          variant='outline'
          className='h-11 bg-card'
          onClick={() => setAsking(false)}
        >
          Vazgeç
        </Button>
      </div>
    </div>
  )
}
