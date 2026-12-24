import { useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, Pencil, Plus } from 'lucide-react'
import { ApiError } from '@/lib/api'
import {
  formatChange,
  formatDate,
  formatMoney,
  formatNumber,
} from '@/lib/format'
import { meQuery, partQuery, stockMovementsQuery } from '@/lib/queries'
import { type Part, type StockMovement } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ConfirmAction } from '@/components/confirm-action'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { PartCost } from '@/features/parts/part-cost'
import { PartForm } from '@/features/parts/part-form'
import { CorrectionForm, PurchaseForm } from '@/features/parts/stock-forms'
import { useChangePart } from '@/features/parts/use-change-part'

export const Route = createFileRoute('/_authenticated/parts/$id')({
  component: PartPage,
})

function PartPage() {
  const { id } = Route.useParams()
  const { data: part, error, refetch } = useQuery(partQuery(id))

  return (
    <div className='space-y-6'>
      <Link
        to='/parts'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Bütün parçalar
      </Link>
      {part ? (
        <PartDetail key={part.id} part={part} />
      ) : error instanceof ApiError && error.status === 404 ? (
        <p>Bu parça bulunamadı.</p>
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-48 w-full' />
      )}
    </div>
  )
}

function PartDetail({ part }: { part: Part }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const [form, setForm] = useState<'purchase' | 'correction' | 'edit' | null>(
    null
  )
  const close = () => setForm(null)

  return (
    <>
      <header className='space-y-1'>
        <h1 className='text-2xl font-semibold tracking-tight break-words'>
          {part.name}
        </h1>
        {part.code && <p className='text-muted-foreground'>{part.code}</p>}
        {!part.isActive && (
          <p className='font-medium'>Kaldırıldı, yeni işlere eklenemez.</p>
        )}
      </header>
      <dl className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
        <dt className='text-sm text-muted-foreground'>Eldeki miktar</dt>
        <dd className='text-3xl font-bold tabular-nums'>
          {formatNumber(part.quantityOnHand)} {part.unit}
        </dd>
        {part.isLow && (
          <dd className='font-medium text-in-progress'>
            Azaldı, en az {formatNumber(part.minQuantity)} {part.unit} olmalı
          </dd>
        )}
        <dt className='mt-4 text-sm text-muted-foreground'>Satış fiyatı</dt>
        <dd className='text-lg font-semibold tabular-nums'>
          {formatMoney(part.salePrice)}
        </dd>
      </dl>
      {me.role === 'owner' && form === null && <PartCost part={part} />}
      {form === 'purchase' && <PurchaseForm part={part} onClose={close} />}
      {form === 'correction' && <CorrectionForm part={part} onClose={close} />}
      {form === 'edit' && (
        <PartForm part={part} onDone={close} onCancel={close} />
      )}
      {form === null && me.role !== 'mechanic' && (
        <div className='flex flex-wrap gap-3'>
          {part.isActive && (
            <Button
              className='h-12 grow text-base sm:grow-0'
              onClick={() => setForm('purchase')}
            >
              <Plus />
              Stok girişi
            </Button>
          )}
          {me.role === 'owner' && (
            <>
              <Button
                variant='outline'
                className='h-12 grow bg-card text-base sm:grow-0'
                onClick={() => setForm('correction')}
              >
                Stoğu düzelt
              </Button>
              <Button
                variant='outline'
                className='h-12 grow bg-card text-base sm:grow-0'
                onClick={() => setForm('edit')}
              >
                <Pencil />
                Bilgileri düzelt
              </Button>
            </>
          )}
        </div>
      )}
      {me.role !== 'mechanic' && <Movements part={part} />}
      {me.role === 'owner' && form === null && (
        <ToggleActive key={String(part.isActive)} part={part} />
      )}
    </>
  )
}

/** Parça silinmez, kullanımdan kaldırılır: eski iş emirleri ve stok hareketleri ona bağlı. */
function ToggleActive({ part }: { part: Part }) {
  const change = useChangePart(part.id)
  const save = () =>
    change.mutate({
      method: 'PUT',
      body: { ...part, isActive: !part.isActive },
    })

  if (part.isActive)
    return (
      <ConfirmAction
        label='Parçayı kaldır'
        question='Parça kaldırılsın mı? Listeden kalkar ve yeni işlere eklenemez. Eski iş emirlerinde görünmeye devam eder. İstediğinde geri getirebilirsin.'
        confirmLabel='Evet, kaldır'
        pending={change.isPending}
        error={change.error}
        onConfirm={save}
      />
    )

  return (
    <div className='space-y-3'>
      <Button
        className='h-12 text-base'
        disabled={change.isPending}
        onClick={save}
      >
        Parçayı geri getir
      </Button>
      {change.error && <ErrorMessage>{change.error.message}</ErrorMessage>}
    </div>
  )
}

function Movements({ part }: { part: Part }) {
  const {
    data: movements,
    error,
    refetch,
  } = useQuery(stockMovementsQuery(part.id))

  return (
    <section className='space-y-3'>
      <h2 className='text-lg font-semibold'>Stok hareketleri</h2>
      {error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : !movements ? (
        <Skeleton className='h-24 w-full' />
      ) : movements.length === 0 ? (
        <p className='text-muted-foreground'>Henüz hareket yok.</p>
      ) : (
        <ul className='divide-y rounded-xl border bg-card px-4 shadow-xs'>
          {movements.map((movement) => (
            <li
              key={movement.id}
              className='flex items-start justify-between gap-3 py-3'
            >
              <span className='min-w-0'>
                <span className='block font-medium'>
                  {describeMovement(movement)}
                </span>
                {movement.note && (
                  <span className='block break-words'>{movement.note}</span>
                )}
                <span className='block text-sm text-muted-foreground'>
                  {formatDate(movement.createdAt)}, {movement.userName}
                </span>
              </span>
              <span className='shrink-0 font-semibold tabular-nums'>
                {formatChange(movement.quantityChange)} {part.unit}
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function describeMovement({
  reason,
  workOrderNumber,
  supplierName,
}: StockMovement): string {
  switch (reason) {
    case 'purchase':
      return supplierName ? `Stok girişi, ${supplierName}` : 'Stok girişi'
    case 'work_order':
      return `İş emri ${workOrderNumber} için kullanıldı`
    case 'return':
      return `İş emri ${workOrderNumber} üzerinden iade`
    case 'purchase_cancellation':
      return 'Stok girişi iptali'
    case 'correction':
      return 'Düzeltme'
  }
}
