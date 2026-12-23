import { useState, type FormEvent } from 'react'
import { formatNumber, parseNumber } from '@/lib/format'
import { type Part } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { ChoiceField, FormActions, TextField } from '@/components/field'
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
  const [isActive, setIsActive] = useState(part?.isActive ?? true)
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangePart(part?.id ?? null, onDone)

  const salePrice = parseNumber(price, 2)
  const minQuantity = parseNumber(minimum, 3)
  const initialQuantity = parseNumber(initial, 3)
  const errors = {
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
        ? { method: 'PUT', body: { ...common, isActive } }
        : { method: 'POST', body: { ...common, initialQuantity } }
    )
  }

  return (
    <form
      onSubmit={submit}
      noValidate
      className='space-y-5 rounded-lg border bg-card p-4'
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
        <TextField
          label='Satış fiyatı (TL)'
          inputMode='decimal'
          value={price}
          onChange={(e) => setPrice(e.target.value)}
          error={showErrors && errors.price}
        />
        <TextField
          label='En az olması gereken'
          inputMode='decimal'
          value={minimum}
          onChange={(e) => setMinimum(e.target.value)}
          error={showErrors && errors.minimum}
        />
        {!part && (
          <TextField
            label='Şu an eldeki miktar'
            inputMode='decimal'
            value={initial}
            onChange={(e) => setInitial(e.target.value)}
            error={showErrors && errors.initial}
          />
        )}
      </div>
      {part && (
        <ChoiceField
          label='Yeni işlere eklenebilsin mi?'
          choices={[
            { value: 'yes', label: 'Evet' },
            { value: 'no', label: 'Hayır, kapat' },
          ]}
          value={isActive ? 'yes' : 'no'}
          onChange={(value) => setIsActive(value === 'yes')}
        />
      )}
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel={part ? 'Kaydet' : 'Parçayı ekle'}
        pending={save.isPending}
        onCancel={onCancel}
      />
    </form>
  )
}
