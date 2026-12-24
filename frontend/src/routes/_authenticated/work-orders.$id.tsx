import { useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, Pencil, Plus, Printer, Stethoscope, X } from 'lucide-react'
import { ApiError } from '@/lib/api'
import { formatDate, formatMoney, formatNumber } from '@/lib/format'
import { meQuery, orderProfitQuery, workOrderQuery } from '@/lib/queries'
import { type WorkOrder, type WorkOrderStatus } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ConfirmAction } from '@/components/confirm-action'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { ChoiceField } from '@/components/field'
import { PhoneButton } from '@/components/phone-button'
import { Plate } from '@/components/plate'
import { StatusBadge } from '@/components/status-badge'
import { ProfitBreakdown } from '@/features/profit/profit-breakdown'
import { DeliveryForm } from '@/features/work-orders/delivery-form'
import { LaborForm, PartForm } from '@/features/work-orders/item-forms'
import { NotifyCustomer } from '@/features/work-orders/notify-customer'
import { EstimatedDelivery } from '@/features/work-orders/order-list'
import { StatusHistory } from '@/features/work-orders/status-history'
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
      <div
        className={cn(
          'grid gap-6',
          open &&
            'lg:grid-cols-[minmax(0,1fr)_20rem] lg:grid-rows-[auto_1fr] lg:items-start'
        )}
      >
        {open && (
          <div className='space-y-4 lg:col-start-2'>
            <StatusPicker order={order} />
            {order.status === 'ready' && <NotifyCustomer order={order} />}
          </div>
        )}
        <div
          className={
            open ? 'lg:col-start-1 lg:row-span-2 lg:row-start-1' : undefined
          }
        >
          <Items order={order} open={open} />
        </div>
        {open && (
          <div className='space-y-6 lg:col-start-2'>
            {me.role === 'mechanic' ? (
              <p className='text-sm text-muted-foreground'>
                Teslimi kasiyer veya patron yapar.
              </p>
            ) : order.status === 'ready' ? (
              <DeliveryForm order={order} />
            ) : (
              <p className='text-sm text-muted-foreground'>
                Teslim etmek için önce durumu Hazır yap.
              </p>
            )}
            <CancelOrder id={order.id} />
          </div>
        )}
      </div>
      {me.role === 'owner' &&
        order.status !== 'cancelled' &&
        order.items.length > 0 && <OrderProfit id={order.id} />}
      <StatusHistory orderId={order.id} />
    </>
  )
}

function OrderHeader({ order, open }: { order: WorkOrder; open: boolean }) {
  const [editing, setEditing] = useState<'info' | 'diagnosis' | null>(null)
  const update = useChangeOrder(order.id, () => setEditing(null))
  const edit = (part: 'info' | 'diagnosis') => {
    update.reset()
    setEditing(part)
  }

  if (editing && open)
    return (
      <WorkOrderForm
        initial={order}
        previousOdometerKm={order.previousOdometerKm}
        focusDiagnosis={editing === 'diagnosis'}
        submitLabel='Kaydet'
        pending={update.isPending}
        error={update.error}
        onSubmit={(body) => update.mutate({ method: 'PUT', body })}
        onCancel={() => setEditing(null)}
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
          <h1 className='text-2xl font-semibold tracking-tight break-words whitespace-pre-line'>
            {order.complaint}
          </h1>
          <p className='text-muted-foreground'>{details.join(', ')}</p>
          <p className='text-sm text-muted-foreground'>
            İş emri {order.number}, {formatDate(order.createdAt)}
          </p>
          <EstimatedDelivery order={order} />
        </div>
        {open && (
          <Button
            variant='outline'
            className='h-11 bg-card'
            onClick={() => edit('info')}
          >
            <Pencil />
            Düzelt
          </Button>
        )}
      </div>
      {order.diagnosis && (
        <div className='rounded-xl border bg-card p-4 shadow-xs'>
          <h2 className='text-sm text-muted-foreground'>Arıza tespiti</h2>
          <p className='break-words whitespace-pre-line'>{order.diagnosis}</p>
        </div>
      )}
      <div className='flex flex-wrap gap-3'>
        {order.customerPhone && <PhoneButton phone={order.customerPhone} />}
        {open && !order.diagnosis && (
          <Button
            variant='outline'
            className='h-11 bg-card text-base'
            onClick={() => edit('diagnosis')}
          >
            <Stethoscope />
            Arıza tespiti yaz
          </Button>
        )}
        {order.status !== 'cancelled' && (
          <Button asChild variant='outline' className='h-11 bg-card text-base'>
            <Link to='/work-orders/$id/print' params={{ id: order.id }}>
              <Printer />
              Servis formu
            </Link>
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
        <div className='rounded-xl border bg-card px-4 shadow-xs'>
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

/** Yalnızca patron. Ekranı müşteriye çeviren olursa görünmesin diye kapalı gelir. */
function OrderProfit({ id }: { id: string }) {
  const [open, setOpen] = useState(false)
  const { data, error, refetch } = useQuery({
    ...orderProfitQuery(id),
    enabled: open,
  })

  if (!open)
    return (
      <Button
        variant='outline'
        className='h-11 bg-card'
        onClick={() => setOpen(true)}
      >
        Kârı göster
      </Button>
    )
  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!data) return <Skeleton className='h-48 w-full' />
  return (
    <div className='space-y-3 sm:max-w-md'>
      <ProfitBreakdown label='Bu işin kârı' totals={data} />
      <Button
        variant='outline'
        className='h-11 bg-card'
        onClick={() => setOpen(false)}
      >
        Kârı gizle
      </Button>
    </div>
  )
}

function CancelOrder({ id }: { id: string }) {
  const cancel = useChangeOrder(id)
  return (
    <ConfirmAction
      label='İş emrini iptal et'
      question='İş emri iptal edilsin mi? Eklenen parçalar stoğa döner. İptal edilen iş emri yeniden açılamaz.'
      confirmLabel='Evet, iptal et'
      pending={cancel.isPending}
      error={cancel.error}
      onConfirm={() =>
        cancel.mutate({
          path: '/status',
          method: 'PUT',
          body: { status: 'cancelled' },
        })
      }
    />
  )
}
