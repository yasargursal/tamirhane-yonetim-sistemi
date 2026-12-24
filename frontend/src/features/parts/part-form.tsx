import { useState, type FormEvent } from 'react'
import { formatNumber, parseNumber } from '@/lib/format'
import { type Part } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, TextField } from '@/components/field'
import { NumberField } from '@/components/number-field'
import { parseCost } from './parse-cost'
import { CostField } from './part-cost'
import { useChangePart } from './use-change-part'

const maxPrice = 9_999_999
const maxQuantity = 99_999

/** part verilirse bilgilerini düzeltir, verilmezse yeni parça ekler. */
export function PartForm({
  part,
  onDone,
  onCancel,
}: {
  part?: Part
  onDone: (part: Part) => void
  onCancel: () => void
}) {
  const [name, setName] = useState(part?.name ?? '')
  const [code, setCode] = useState(part?.code ?? '')
  const [unit, setUnit] = useState(part?.unit ?? 'adet')
  const [price, setPrice] = useState(part ? formatNumber(part.salePrice) : '')
  const [minimum, setMinimum] = useState(formatNumber(part?.minQuantity ?? 0))
  const [initial, setInitial] = useState('0')
  const [costText, setCostText] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangePart(part?.id ?? null, onDone)

  const salePrice = parseNumber(price, 2)
  const minQuantity = parseNumber(minimum, 3)
  const initialQuantity = parseNumber(initial, 3)
  const purchasePrice = parseCost(costText)
  const errors = {
    cost: purchasePrice === undefined,
    name: !name.trim() && 'Parçanın adını yaz.',
    unit: !unit.trim() && 'Birimi yaz, örnek: adet',
    price:
      (salePrice === null || salePrice > maxPrice) &&
      'Fiyatı rakamla yaz, örnek: 1250,50',
    minimum:
      (minQuantity === null || minQuantity > maxQuantity) &&
      'Miktarı rakamla yaz.',
    initial:
      (initialQuantity === null || initialQuantity > maxQuantity) &&
      'Miktarı rakamla yaz.',
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (Object.values(errors).some(Boolean)) return
    const common = {
      name,
      code: code.trim() || null,
      unit,
      salePrice,
      minQuantity,
    }
    save.mutate(
      part
        ? { method: 'PUT', body: { ...common, isActive: part.isActive } }
        : {
            method: 'POST',
            body: { ...common, initialQuantity, purchasePrice },
          }
    )
  }

  return (
    <form
      onSubmit={submit}
      noValidate
      className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'
    >
      <TextField
        label='Parça adı'
        value={name}
        onChange={(e) => setName(e.target.value)}
        maxLength={100}
        autoFocus
        error={showErrors && errors.name}
      />
      <div className='grid grid-cols-2 gap-x-3 gap-y-5'>
        <TextField
          label='Kod (isteğe bağlı)'
          value={code}
          onChange={(e) => setCode(e.target.value)}
          maxLength={50}
        />
        <TextField
          label='Birim'
          value={unit}
          onChange={(e) => setUnit(e.target.value)}
          maxLength={20}
          list='units'
          error={showErrors && errors.unit}
        />
        <datalist id='units'>
          {['adet', 'litre', 'takım', 'metre', 'kg'].map((value) => (
            <option key={value} value={value} />
          ))}
        </datalist>
        <NumberField
          label='Satış fiyatı'
          suffix='TL'
          value={price}
          onChange={setPrice}
          error={showErrors && errors.price}
        />
        <NumberField
          label='En az olması gereken'
          value={minimum}
          onChange={setMinimum}
          error={showErrors && errors.minimum}
        />
        {!part && (
          <>
            <NumberField
              label='Şu an eldeki miktar'
              value={initial}
              onChange={setInitial}
              error={showErrors && errors.initial}
            />
            <CostField
              label='Alış fiyatı (isteğe bağlı)'
              value={costText}
              onChange={setCostText}
              showErrors={showErrors}
            />
          </>
        )}
      </div>
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel={part ? 'Kaydet' : 'Parçayı ekle'}
        pending={save.isPending}
        onCancel={onCancel}
      />
    </form>
  )
}
