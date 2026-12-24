import { useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, PackageCheck } from 'lucide-react'
import { ApiError } from '@/lib/api'
import { formatDate, formatNumber } from '@/lib/format'
import { meQuery, purchaseOrderQuery } from '@/lib/queries'
import { type PurchaseOrder } from '@/lib/types'
import { purchaseMessage } from '@/lib/whatsapp'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ConfirmAction } from '@/components/confirm-action'
import { LoadError } from '@/components/error-message'
import { PhoneButton } from '@/components/phone-button'
import { WhatsAppButton } from '@/components/whatsapp-button'
import { OrderStatus } from '@/features/purchasing/order-status'
import { ReceiptForm } from '@/features/purchasing/receipt-form'
import { useChangePurchase } from '@/features/purchasing/use-change-purchase'

export const Route = createFileRoute('/_authenticated/purchase-orders/$id')({
  component: PurchaseOrderPage,
})

function PurchaseOrderPage() {
  const { id } = Route.useParams()
  const { data: order, error, refetch } = useQuery(purchaseOrderQuery(id))

  return (
    <div className='space-y-6'>
      <Link
        to='/purchase-orders'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Bütün siparişler
      </Link>
      {order ? (
        <Detail key={order.id} order={order} />
      ) : error instanceof ApiError && error.status === 404 ? (
        <p>Bu sipariş bulunamadı.</p>
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-48 w-full' />
      )}
    </div>
  )
}

function Detail({ order }: { order: PurchaseOrder }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const [receiving, setReceiving] = useState(false)
  const { supplier } = order
  const open = order.status === 'open'

  return (
    <>
      <header className='space-y-3'>
        <div className='flex items-start justify-between gap-3'>
          <div className='min-w-0'>
            <h1 className='text-2xl font-semibold tracking-tight'>
              Sipariş {order.number}
            </h1>
            <Link
              to='/suppliers/$id'
              params={{ id: supplier.id }}
              className='inline-flex min-h-11 items-center font-medium break-words text-primary underline underline-offset-4'
            >
              {supplier.name}
            </Link>
            <p className='text-sm text-muted-foreground'>
              {formatDate(order.createdAt)}, {order.userName}
            </p>
          </div>
          <OrderStatus status={order.status} />
        </div>
        {order.note && <p className='break-words'>Not: {order.note}</p>}
        {supplier.phone && <PhoneButton phone={supplier.phone} />}
      </header>
      {receiving && open ? (
        <ReceiptForm order={order} onClose={() => setReceiving(false)} />
      ) : (
        <>
          <ul className='divide-y rounded-xl border bg-card px-4 shadow-xs'>
            {order.items.map((item) => (
              <li
                key={item.id}
                className='flex items-start justify-between gap-3 py-3'
              >
                <span className='min-w-0'>
                  <span className='block font-medium break-words'>
                    {item.partName}
                  </span>
                  {item.code && (
                    <span className='block text-sm text-muted-foreground'>
                      {item.code}
                    </span>
                  )}
                </span>
                <span className='shrink-0 text-right tabular-nums'>
                  <span className='block font-semibold'>
                    {formatNumber(item.quantity)} {item.unit}
                  </span>
                  {order.status === 'received' && (
                    <span className='block text-sm text-muted-foreground'>
                      {item.receivedQuantity === null
                        ? 'Gelmedi'
                        : item.isCancelled
                          ? 'Alımı iptal edildi'
                          : `${formatNumber(item.receivedQuantity)} ${item.unit} geldi`}
                    </span>
                  )}
                </span>
              </li>
            ))}
          </ul>
          {open && (
            <>
              <div className='grid gap-3 sm:grid-cols-2'>
                <WhatsAppButton
                  phone={supplier.phone}
                  message={purchaseMessage(order, me)}
                  label="WhatsApp'tan gönder"
                  recipient='Tedarikçinin'
                />
                <Button
                  className='h-12 text-base'
                  onClick={() => setReceiving(true)}
                >
                  <PackageCheck />
                  Mal geldi, stoğa ekle
                </Button>
              </div>
              <CancelOrder id={order.id} />
            </>
          )}
        </>
      )}
    </>
  )
}

function CancelOrder({ id }: { id: string }) {
  const cancel = useChangePurchase(`/${id}/cancellation`)
  return (
    <ConfirmAction
      label='Siparişi iptal et'
      question='Sipariş iptal edilsin mi? Stok ve borç değişmez. İptal edilen sipariş yeniden açılamaz. Tedarikçiye gönderdiysen ona da haber ver.'
      confirmLabel='Evet, iptal et'
      pending={cancel.isPending}
      error={cancel.error}
      onConfirm={() => cancel.mutate(undefined)}
    />
  )
}
