import { useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Pencil } from 'lucide-react'
import { formatMoney, formatNumber } from '@/lib/format'
import { partCostQuery } from '@/lib/queries'
import { type Part } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { FormActions } from '@/components/field'
import { NumberField } from '@/components/number-field'
import { parseCost } from './parse-cost'
import { useChangePart } from './use-change-part'

const cardClass = 'rounded-xl border bg-card p-4 shadow-xs sm:p-5'

/** Yalnızca patrona gösterilir, API de başkasına vermez. */
export function PartCost({ part }: { part: Part }) {
  const [editing, setEditing] = useState(false)
  const { data, error, refetch } = useQuery(partCostQuery(part.id))

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!data) return <Skeleton className='h-24 w-full' />
  const { purchasePrice } = data
  if (editing)
    return (
      <CostForm
        part={part}
        purchasePrice={purchasePrice}
        onClose={() => setEditing(false)}
      />
    )

  return (
    <div className={cardClass}>
      <div className='flex items-start justify-between gap-3'>
        <dl>
          <dt className='text-sm text-muted-foreground'>Son alış fiyatı</dt>
          <dd className='text-lg font-semibold tabular-nums'>
            {purchasePrice === null ? 'Yazılmadı' : formatMoney(purchasePrice)}
          </dd>
          {purchasePrice !== null && (
            <>
              <dt className='mt-3 text-sm text-muted-foreground'>
                Birim başına kâr
              </dt>
              <dd className='text-lg font-semibold tabular-nums'>
                {formatMoney(part.salePrice - purchasePrice)}
              </dd>
            </>
          )}
        </dl>
        <Button
          variant='outline'
          className='h-11 bg-card'
          onClick={() => setEditing(true)}
        >
          <Pencil />
          {purchasePrice === null ? 'Alış fiyatı yaz' : 'Alış fiyatını düzelt'}
        </Button>
      </div>
      <p className='mt-3 text-sm text-muted-foreground'>
        Bu bölümü yalnızca patron görür.
      </p>
    </div>
  )
}

function CostForm({
  part,
  purchasePrice,
  onClose,
}: {
  part: Part
  purchasePrice: number | null
  onClose: () => void
}) {
  const [text, setText] = useState(
    purchasePrice === null ? '' : formatNumber(purchasePrice)
  )
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangePart(part.id, onClose)
  const cost = parseCost(text)

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (cost === undefined) return
    save.mutate({
      path: '/cost',
      method: 'PUT',
      body: { purchasePrice: cost },
    })
  }

  return (
    <form onSubmit={submit} noValidate className={`${cardClass} space-y-5`}>
      <CostField
        label={`Alış fiyatı (1 ${part.unit})`}
        value={text}
        onChange={setText}
        showErrors={showErrors}
        autoFocus
      />
      <p className='text-sm text-muted-foreground'>
        Bundan sonra iş emrine eklenen parçalarda kullanılır. Eski işlerin kârı
        değişmez.
      </p>
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Kaydet'
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}

export function CostField({
  label,
  value,
  onChange,
  showErrors,
  autoFocus,
}: {
  label: string
  value: string
  onChange: (value: string) => void
  showErrors: boolean
  autoFocus?: boolean
}) {
  return (
    <NumberField
      label={label}
      suffix='TL'
      value={value}
      onChange={onChange}
      autoFocus={autoFocus}
      error={
        showErrors &&
        parseCost(value) === undefined &&
        'Fiyatı rakamla yaz, örnek: 1250,50'
      }
    />
  )
}
