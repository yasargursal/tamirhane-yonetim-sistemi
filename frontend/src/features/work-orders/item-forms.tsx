import { useState, type FormEvent } from 'react'
import { formatMoney, parseNumber } from '@/lib/format'
import { type Part } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, TextField } from '@/components/field'
import { NumberField } from '@/components/number-field'
import { PartInfo, PartPicker } from '@/features/parts/part-picker'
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
      <NumberField
        label='Ücret'
        suffix='TL'
        value={price}
        onChange={setPrice}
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

  if (!part)
    return <PartPicker onPick={setPart} onClose={onClose} inStockOnly />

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
      <NumberField
        label={`Miktar (${part.unit})`}
        value={quantity}
        onChange={setQuantity}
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
