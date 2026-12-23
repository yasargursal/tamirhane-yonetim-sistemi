import { useDeferredValue, useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { formatMoney, formatNumber, parseNumber } from '@/lib/format'
import { partsQuery } from '@/lib/queries'
import { type Part } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, TextField } from '@/components/field'
import { useChangeOrder } from './use-change-order'

type Props = { orderId: string; onClose: () => void }
const formClass = 'space-y-5 rounded-xl border bg-card shadow-xs p-4 sm:p-5'

export function LaborForm({ orderId, onClose }: Props) {
  const [description, setDescription] = useState('')
  const [price, setPrice] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const add = useChangeOrder(orderId, onClose)
  const unitPrice = parseNumber(price, 2)

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!description.trim() || unitPrice === null) return
    add.mutate({
      path: '/labor',
      method: 'POST',
      body: { description, unitPrice },
    })
  }

  return (
    <form onSubmit={submit} noValidate className={formClass}>
      <TextField
        label='Yapılan işçilik'
        value={description}
        onChange={(e) => setDescription(e.target.value)}
        maxLength={200}
        autoFocus
        error={showErrors && !description.trim() && 'Yapılan işi yaz.'}
      />
      <TextField
        label='Ücret (TL)'
        inputMode='decimal'
        value={price}
        onChange={(e) => setPrice(e.target.value)}
        error={
          showErrors &&
          unitPrice === null &&
          'Ücreti rakamla yaz, örnek: 1250,50'
        }
      />
      {add.error && <ErrorMessage>{add.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='İşçiliği ekle'
        pending={add.isPending}
        onCancel={onClose}
      />
    </form>
  )
}

export function PartForm({ orderId, onClose }: Props) {
  const [part, setPart] = useState<Part | null>(null)
  const [quantity, setQuantity] = useState('1')
  const [showErrors, setShowErrors] = useState(false)
  const add = useChangeOrder(orderId, onClose)
  const amount = parseNumber(quantity, 3)

  if (!part) return <PartPicker onPick={setPart} onClose={onClose} />

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!amount) return
    add.mutate({
      path: '/parts',
      method: 'POST',
      body: { partId: part!.id, quantity: amount },
    })
  }

  return (
    <form onSubmit={submit} noValidate className={formClass}>
      <div className='flex items-start justify-between gap-3'>
        <PartInfo part={part} />
        <Button
          type='button'
          variant='ghost'
          className='h-11'
          onClick={() => setPart(null)}
        >
          Değiştir
        </Button>
      </div>
      <TextField
        label={`Miktar (${part.unit})`}
        inputMode='decimal'
        value={quantity}
        onChange={(e) => setQuantity(e.target.value)}
        onFocus={(e) => e.target.select()}
        autoFocus
        error={showErrors && !amount && 'Miktarı rakamla yaz, örnek: 4,5'}
      />
      {!!amount && (
        <p className='font-medium tabular-nums'>
          Tutar: {formatMoney(amount * part.salePrice)}
        </p>
      )}
      {add.error && <ErrorMessage>{add.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Parçayı ekle'
        pending={add.isPending}
        onCancel={onClose}
      />
    </form>
  )
}

function PartPicker({
  onPick,
  onClose,
}: {
  onPick: (part: Part) => void
  onClose: () => void
}) {
  const [search, setSearch] = useState('')
  const { data: parts, error } = useQuery(
    partsQuery({ search: useDeferredValue(search.trim()) })
  )

  return (
    <div className={formClass}>
      <TextField
        label='Parça ara'
        placeholder='Ad veya kod'
        value={search}
        onChange={(e) => setSearch(e.target.value)}
        autoFocus
        error={error?.message}
      />
      {parts?.length === 0 && (
        <p className='text-sm text-muted-foreground'>Parça bulunamadı.</p>
      )}
      {parts && parts.length > 0 && (
        <ul className='max-h-80 divide-y overflow-y-auto rounded-md border'>
          {parts.map((part) => (
            <li key={part.id}>
              <button
                type='button'
                disabled={part.quantityOnHand <= 0}
                className='w-full p-3 text-left outline-none hover:bg-accent focus-visible:bg-accent disabled:opacity-60'
                onClick={() => onPick(part)}
              >
                <PartInfo part={part} />
              </button>
            </li>
          ))}
        </ul>
      )}
      <Button
        type='button'
        variant='outline'
        className='h-12 w-full bg-card text-base'
        onClick={onClose}
      >
        Vazgeç
      </Button>
    </div>
  )
}

function PartInfo({ part }: { part: Part }) {
  return (
    <span className='min-w-0'>
      <span className='block font-medium break-words'>{part.name}</span>
      <span className='block text-sm text-muted-foreground tabular-nums'>
        {formatMoney(part.salePrice)},{' '}
        {part.quantityOnHand > 0
          ? `stokta ${formatNumber(part.quantityOnHand)} ${part.unit}`
          : 'stokta yok'}
      </span>
    </span>
  )
}
