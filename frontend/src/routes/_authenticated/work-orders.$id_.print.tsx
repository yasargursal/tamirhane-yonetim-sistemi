import { useEffect, type ReactNode } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, Printer } from 'lucide-react'
import {
  formatDate,
  formatMoney,
  formatNumber,
  formatPlate,
} from '@/lib/format'
import { meQuery, workOrderQuery } from '@/lib/queries'
import { type Me, type WorkOrder } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'

/**
 * Servis formu. PDF'i tarayıcının yazdırma ekranı üretir, ayrı bir kütüphane gerekmez.
 * Kağıt koyu temada da beyazdır, bu yüzden renkler temadan alınmaz.
 */
export const Route = createFileRoute('/_authenticated/work-orders/$id_/print')({
  component: PrintPage,
})

function PrintPage() {
  const { id } = Route.useParams()
  const { data: me } = useSuspenseQuery(meQuery)
  const { data: order, error, refetch } = useQuery(workOrderQuery(id))

  // Tarayıcı, PDF dosyasının adını sayfa başlığından alır.
  const title =
    order && `Servis formu ${order.number} - ${formatPlate(order.plate)}`
  useEffect(() => {
    if (!title) return
    const previous = document.title
    document.title = title
    return () => {
      document.title = previous
    }
  }, [title])

  return (
    <div className='space-y-6'>
      <div className='flex flex-wrap items-center justify-between gap-3 print:hidden'>
        <Link
          to='/work-orders/$id'
          params={{ id }}
          className='inline-flex h-11 items-center gap-2 font-medium text-primary'
        >
          <ArrowLeft className='size-4' />
          İş emrine dön
        </Link>
        {order && (
          <Button className='h-11 text-base' onClick={() => window.print()}>
            <Printer />
            Yazdır veya PDF kaydet
          </Button>
        )}
      </div>
      {order ? (
        <ServiceForm order={order} me={me} />
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-96 w-full' />
      )}
    </div>
  )
}

function ServiceForm({ order, me }: { order: WorkOrder; me: Me }) {
  const vehicle = [order.vehicleBrand, order.vehicleModel, order.vehicleYear]
    .filter(Boolean)
    .join(' ')

  return (
    <article className='mx-auto max-w-3xl space-y-6 rounded-xl border border-neutral-300 bg-white p-5 text-neutral-900 sm:p-8 print:max-w-none print:rounded-none print:border-0 print:p-0 print:text-sm'>
      <header className='flex flex-wrap items-start justify-between gap-x-6 gap-y-3 border-b-2 border-neutral-900 pb-4'>
        <div className='min-w-0'>
          <p className='text-xl font-bold break-words'>{me.shopName}</p>
          {me.shopPhone && <p>{me.shopPhone}</p>}
        </div>
        <div className='sm:text-right print:text-right'>
          <h1 className='text-xl font-bold'>Servis formu</h1>
          <p>İş emri {order.number}</p>
        </div>
      </header>
      <dl className='grid gap-x-6 gap-y-3 sm:grid-cols-2 print:grid-cols-2'>
        <Info label='Müşteri'>{order.customerName}</Info>
        <Info label='Telefon'>{order.customerPhone}</Info>
        <Info label='Plaka'>{formatPlate(order.plate)}</Info>
        <Info label='Araç'>{vehicle}</Info>
        <Info label='Kilometre'>
          {order.odometerKm !== null && `${formatNumber(order.odometerKm)} km`}
        </Info>
        <Info label='Geliş tarihi'>{formatDate(order.createdAt)}</Info>
        {order.deliveredAt ? (
          <Info label='Teslim tarihi'>{formatDate(order.deliveredAt)}</Info>
        ) : (
          order.estimatedDeliveryOn && (
            <Info label='Tahmini teslim tarihi'>
              {formatDate(order.estimatedDeliveryOn)}
            </Info>
          )
        )}
      </dl>
      <dl className='space-y-3'>
        <Info label='Müşterinin şikayeti veya yapılacak iş'>
          {order.complaint}
        </Info>
        {order.diagnosis && (
          <Info label='Arıza tespiti'>{order.diagnosis}</Info>
        )}
      </dl>
      <table className='w-full'>
        <caption className='pb-2 text-left font-bold'>Parça ve işçilik</caption>
        <thead>
          <tr className='border-b border-neutral-900 text-left text-sm'>
            <th className='py-1.5 pr-3 font-semibold'>Açıklama</th>
            <th className='py-1.5 pr-3 text-right font-semibold'>Miktar</th>
            <th className='hidden py-1.5 pr-3 text-right font-semibold sm:table-cell print:table-cell'>
              Birim fiyat
            </th>
            <th className='py-1.5 text-right font-semibold'>Tutar</th>
          </tr>
        </thead>
        <tbody>
          {order.items.map((item) => (
            <tr
              key={item.id}
              className='break-inside-avoid border-b border-neutral-300 align-top'
            >
              <td className='py-1.5 pr-3 break-words'>{item.description}</td>
              <td className='py-1.5 pr-3 text-right tabular-nums'>
                {formatNumber(item.quantity)}
              </td>
              <td className='hidden py-1.5 pr-3 text-right whitespace-nowrap tabular-nums sm:table-cell print:table-cell'>
                {formatMoney(item.unitPrice)}
              </td>
              <td className='py-1.5 text-right whitespace-nowrap tabular-nums'>
                {formatMoney(item.total)}
              </td>
            </tr>
          ))}
          {order.items.length === 0 && (
            <tr>
              <td colSpan={4} className='py-1.5'>
                Henüz bir şey eklenmedi.
              </td>
            </tr>
          )}
        </tbody>
      </table>
      <p className='flex justify-between text-lg font-bold tabular-nums'>
        <span>Toplam</span>
        <span>{formatMoney(order.total)}</span>
      </p>
      <div className='grid break-inside-avoid grid-cols-2 gap-8 pt-4'>
        <Signature label='Müşteri imzası' />
        <Signature label='Servis yetkilisi imzası' />
      </div>
      <p className='text-xs text-neutral-600'>
        Bu form bilgi amaçlıdır, fatura yerine geçmez.
      </p>
    </article>
  )
}

/** Boş bilgi formda hiç görünmez. */
function Info({ label, children }: { label: string; children: ReactNode }) {
  if (!children) return null
  return (
    <div className='min-w-0'>
      <dt className='text-sm text-neutral-600'>{label}</dt>
      <dd className='font-medium break-words whitespace-pre-line'>
        {children}
      </dd>
    </div>
  )
}

function Signature({ label }: { label: string }) {
  return (
    <div className='border-b border-neutral-900 pb-16 text-sm'>{label}</div>
  )
}
