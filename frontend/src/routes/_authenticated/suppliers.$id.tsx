import { useState } from 'react'
import {
  useInfiniteQuery,
  useMutation,
  useQuery,
  useQueryClient,
  useSuspenseQuery,
} from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, Pencil } from 'lucide-react'
import { ApiError, api } from '@/lib/api'
import { formatDate, formatMoney, formatNumber } from '@/lib/format'
import { meQuery, supplierPurchasesQuery, supplierQuery } from '@/lib/queries'
import { type Supplier, type SupplierPurchase } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ConfirmAction } from '@/components/confirm-action'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { PhoneButton } from '@/components/phone-button'
import { CancelPurchaseForm } from '@/features/suppliers/cancel-purchase-form'
import { SupplierAccountSection } from '@/features/suppliers/supplier-account'
import { SupplierForm } from '@/features/suppliers/supplier-form'

export const Route = createFileRoute('/_authenticated/suppliers/$id')({
  component: SupplierPage,
})

function SupplierPage() {
  const { id } = Route.useParams()
  const { data: supplier, error, refetch } = useQuery(supplierQuery(id))

  return (
    <div className='space-y-6'>
      <Link
        to='/suppliers'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Bütün tedarikçiler
      </Link>
      {supplier ? (
        <Detail key={supplier.id} supplier={supplier} />
      ) : error instanceof ApiError && error.status === 404 ? (
        <p>Bu tedarikçi bulunamadı.</p>
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-48 w-full' />
      )}
    </div>
  )
}

function Detail({ supplier }: { supplier: Supplier }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const [editing, setEditing] = useState(false)
  const close = () => setEditing(false)

  return (
    <>
      <header className='flex flex-wrap items-center justify-between gap-3'>
        <div className='min-w-0'>
          <h1 className='text-2xl font-semibold tracking-tight break-words'>
            {supplier.name}
          </h1>
          {supplier.contactName && (
            <p className='break-words text-muted-foreground'>
              Yetkili: {supplier.contactName}
            </p>
          )}
          {!supplier.isActive && (
            <p className='font-medium'>Kaldırıldı, stok girişinde seçilemez.</p>
          )}
        </div>
        {supplier.phone && <PhoneButton phone={supplier.phone} />}
      </header>
      {supplier.note && (
        <p className='break-words whitespace-pre-line'>{supplier.note}</p>
      )}
      {editing ? (
        <SupplierForm supplier={supplier} onDone={close} onCancel={close} />
      ) : (
        <Button
          variant='outline'
          className='h-11 bg-card'
          onClick={() => setEditing(true)}
        >
          <Pencil />
          Bilgileri düzelt
        </Button>
      )}
      {me.role === 'owner' && (
        <>
          <SupplierAccountSection id={supplier.id} />
          <Purchases id={supplier.id} />
          {!editing && (
            <ToggleActive key={String(supplier.isActive)} supplier={supplier} />
          )}
        </>
      )}
    </>
  )
}

/** Alış fiyatı göründüğü için yalnızca patron. API de başkasına vermez. */
function Purchases({ id }: { id: string }) {
  const query = useInfiniteQuery(supplierPurchasesQuery(id))
  const purchases = query.data?.pages.flat()

  return (
    <section className='space-y-3'>
      <div>
        <h2 className='text-lg font-semibold'>Alım geçmişi</h2>
        <p className='text-sm text-muted-foreground'>
          Bu bölümü yalnızca patron görür.
        </p>
      </div>
      {!purchases && query.error ? (
        <LoadError error={query.error} onRetry={query.refetch} />
      ) : !purchases ? (
        <Skeleton className='h-24 w-full' />
      ) : purchases.length === 0 ? (
        <p className='text-muted-foreground'>
          Bu firmadan henüz alım yazılmamış. Stok girişi yaparken tedarikçiyi
          seçersen burada görünür.
        </p>
      ) : (
        <>
          <ul className='divide-y rounded-xl border bg-card px-4 shadow-xs'>
            {purchases.map((purchase) => (
              <PurchaseRow key={purchase.id} purchase={purchase} />
            ))}
          </ul>
          {query.isFetchNextPageError && (
            <ErrorMessage>{query.error?.message}</ErrorMessage>
          )}
          {query.hasNextPage && (
            <Button
              variant='outline'
              className='h-12 w-full bg-card text-base'
              disabled={query.isFetchingNextPage}
              onClick={() => query.fetchNextPage()}
            >
              {query.isFetchingNextPage
                ? 'Yükleniyor…'
                : 'Daha eskileri göster'}
            </Button>
          )}
        </>
      )}
    </section>
  )
}

function PurchaseRow({ purchase }: { purchase: SupplierPurchase }) {
  const { unitCost, total, isCancelled } = purchase
  const [cancelling, setCancelling] = useState(false)
  return (
    <li className='py-3'>
      <div className='flex items-start justify-between gap-3'>
        <div className='min-w-0'>
          <Link
            to='/parts/$id'
            params={{ id: purchase.partId }}
            className='-my-2 inline-flex min-h-11 items-center font-medium break-words text-primary underline underline-offset-4'
          >
            {purchase.partName}
          </Link>
          <p className='tabular-nums'>
            {formatNumber(purchase.quantity)} {purchase.unit}
            {unitCost !== null && ` × ${formatMoney(unitCost)}`}
            {isCancelled && ' (iptal edildi)'}
          </p>
          {purchase.note && <p className='break-words'>{purchase.note}</p>}
          <p className='text-sm text-muted-foreground'>
            {formatDate(purchase.createdAt)}, {purchase.userName}
          </p>
        </div>
        <p
          className={cn(
            'shrink-0 text-right font-semibold tabular-nums',
            isCancelled && 'text-muted-foreground line-through'
          )}
        >
          {total === null ? (
            <span className='text-sm font-normal text-muted-foreground'>
              Fiyat yazılmadı
            </span>
          ) : (
            formatMoney(total)
          )}
        </p>
      </div>
      {!isCancelled &&
        (cancelling ? (
          <CancelPurchaseForm
            purchase={purchase}
            onClose={() => setCancelling(false)}
          />
        ) : (
          <Button
            variant='outline'
            className='mt-2 h-11 bg-card'
            onClick={() => setCancelling(true)}
          >
            Alımı iptal et
          </Button>
        ))}
    </li>
  )
}

function ToggleActive({ supplier }: { supplier: Supplier }) {
  const queryClient = useQueryClient()
  const change = useMutation({
    mutationFn: () =>
      api<Supplier>(`/suppliers/${supplier.id}/active`, {
        method: 'PUT',
        body: { isActive: !supplier.isActive },
      }),
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['suppliers'] }),
  })

  if (supplier.isActive)
    return (
      <ConfirmAction
        label='Tedarikçiyi kaldır'
        question='Tedarikçi kaldırılsın mı? Stok girişinde artık seçilemez. Eski alımları görünmeye devam eder. İstediğinde geri getirebilirsin.'
        confirmLabel='Evet, kaldır'
        pending={change.isPending}
        error={change.error}
        onConfirm={() => change.mutate()}
      />
    )

  return (
    <div className='space-y-3'>
      <Button
        className='h-12 text-base'
        disabled={change.isPending}
        onClick={() => change.mutate()}
      >
        Tedarikçiyi geri getir
      </Button>
      {change.error && <ErrorMessage>{change.error.message}</ErrorMessage>}
    </div>
  )
}
