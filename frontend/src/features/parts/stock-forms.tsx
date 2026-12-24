import { useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { formatMoney, formatNumber, parseNumber } from '@/lib/format'
import { suppliersQuery } from '@/lib/queries'
import { type Part, type PaymentMethod } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import {
  ChoiceField,
  FormActions,
  SelectField,
  TextField,
} from '@/components/field'
import { NumberField } from '@/components/number-field'
import { paymentMethods } from '@/features/accounts/payment-methods'
import { parseCost } from './parse-cost'
import { CostField } from './part-cost'
import { useChangePart } from './use-change-part'

type Props = { part: Part; onClose: () => void }
const formClass = 'space-y-5 rounded-xl border bg-card shadow-xs p-4 sm:p-5'
const isValid = (amount: number | null) =>
  amount !== null && amount > 0 && amount <= 99_999

/** Satın alınan parçayı stoğa ekler. */
export function PurchaseForm({ part, onClose }: Props) {
  const [quantity, setQuantity] = useState('')
  const [supplierId, setSupplierId] = useState('')
  const { data: suppliers = [], error: suppliersError } =
    useQuery(suppliersQuery())
  const [costText, setCostText] = useState('')
  const [note, setNote] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangePart(part.id, onClose)
  const amount = parseNumber(quantity, 3)
  const unitCost = parseCost(costText)
  const [paidWith, setPaidWith] = useState<PaymentMethod | 'debt'>('debt')
  // Kuruş hesabında 0.1 + 0.2 hatası olmasın diye yuvarlanır. Asıl hesabı API yapar.
  const total =
    supplierId && isValid(amount) && unitCost
      ? Math.round(amount! * unitCost * 100) / 100
      : 0

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!isValid(amount) || unitCost === undefined) return
    save.mutate({
      path: '/purchases',
      method: 'POST',
      body: {
        quantity: amount,
        unitCost,
        supplierId: supplierId || null,
        paidWith: total > 0 && paidWith !== 'debt' ? paidWith : null,
        note: note.trim() || null,
      },
    })
  }

  return (
    <form onSubmit={submit} noValidate className={formClass}>
      <h2 className='text-lg font-semibold'>Stok girişi</h2>
      <NumberField
        label={`Gelen miktar (${part.unit})`}
        value={quantity}
        onChange={setQuantity}
        autoFocus
        error={
          showErrors && !isValid(amount) && 'Miktarı rakamla yaz, örnek: 10'
        }
      />
      <div className='space-y-2'>
        <SelectField
          label='Tedarikçi (isteğe bağlı)'
          value={supplierId}
          onChange={(e) => setSupplierId(e.target.value)}
        >
          <option value=''>Seçilmedi</option>
          {suppliers.map((supplier) => (
            <option key={supplier.id} value={supplier.id}>
              {supplier.name}
            </option>
          ))}
        </SelectField>
        {suppliersError && (
          <ErrorMessage>
            Tedarikçiler yüklenemedi. {suppliersError.message}
          </ErrorMessage>
        )}
      </div>
      <CostField
        label={`Alış fiyatı (1 ${part.unit}, isteğe bağlı)`}
        value={costText}
        onChange={setCostText}
        showErrors={showErrors}
      />
      {total > 0 ? (
        <div className='space-y-2'>
          <ChoiceField
            label='Ödeme'
            choices={[{ value: 'debt', label: 'Veresiye' }, ...paymentMethods]}
            value={paidWith}
            onChange={setPaidWith}
          />
          <p className='text-sm text-muted-foreground'>
            {paidWith === 'debt'
              ? `Tedarikçiye ${formatMoney(total)} borç yazılacak.`
              : `${formatMoney(total)} ödendi olarak yazılacak, borç oluşmayacak.`}
          </p>
        </div>
      ) : (
        supplierId &&
        unitCost === null && (
          <p className='text-sm text-muted-foreground'>
            Alış fiyatı yazılmazsa tedarikçiye borç yazılmaz.
          </p>
        )
      )}
      <TextField
        label='Not (isteğe bağlı)'
        value={note}
        onChange={(e) => setNote(e.target.value)}
        maxLength={500}
      />
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Stoğa ekle'
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}

/** Sayım farkı, kırılan veya kaybolan parça gibi durumlar için. */
export function CorrectionForm({ part, onClose }: Props) {
  const [direction, setDirection] = useState<'down' | 'up'>('down')
  const [quantity, setQuantity] = useState('')
  const [note, setNote] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangePart(part.id, onClose)
  const amount = parseNumber(quantity, 3)

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!isValid(amount) || !note.trim()) return
    save.mutate({
      path: '/corrections',
      method: 'POST',
      body: { quantityChange: direction === 'down' ? -amount! : amount, note },
    })
  }

  return (
    <form onSubmit={submit} noValidate className={formClass}>
      <div>
        <h2 className='text-lg font-semibold'>Stok düzeltme</h2>
        <p className='text-sm text-muted-foreground'>
          Kayıtta {formatNumber(part.quantityOnHand)} {part.unit} görünüyor.
        </p>
      </div>
      <ChoiceField
        label='Gerçekte'
        choices={[
          { value: 'down', label: 'Daha az var' },
          { value: 'up', label: 'Daha çok var' },
        ]}
        value={direction}
        onChange={setDirection}
      />
      <NumberField
        label={`Fark (${part.unit})`}
        value={quantity}
        onChange={setQuantity}
        error={showErrors && !isValid(amount) && 'Farkı rakamla yaz, örnek: 2'}
      />
      <TextField
        label='Nedeni'
        placeholder='Örnek: sayım farkı'
        value={note}
        onChange={(e) => setNote(e.target.value)}
        maxLength={500}
        error={showErrors && !note.trim() && 'Düzeltmenin nedenini yaz.'}
      />
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Stoğu düzelt'
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}
