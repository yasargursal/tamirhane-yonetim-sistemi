import { useState, type FormEvent } from 'react'
import { formatMoney, formatNumber, parseNumber } from '@/lib/format'
import { type PaymentMethod, type PurchaseOrder } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { ChoiceField, FormActions } from '@/components/field'
import { NumberField } from '@/components/number-field'
import { paymentMethods } from '@/features/accounts/payment-methods'
import { parseCost } from '@/features/parts/parse-cost'
import { CostField } from '@/features/parts/part-cost'
import { useChangePurchase } from './use-change-purchase'

/** Gelen malı tek seferde stoğa ekler. Miktarlar siparişteki gibi hazır gelir. */
export function ReceiptForm({
  order,
  onClose,
}: {
  order: PurchaseOrder
  onClose: () => void
}) {
  const [rows, setRows] = useState(() =>
    order.items.map((item) => ({
      item,
      quantityText: formatNumber(item.quantity),
      costText: '',
    }))
  )
  const [paidWith, setPaidWith] = useState<PaymentMethod | 'debt'>('debt')
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangePurchase(`/${order.id}/receipt`, onClose)

  const lines = rows.map((row) => {
    const quantity = parseNumber(row.quantityText, 3)
    return {
      ...row,
      quantity: quantity !== null && quantity <= 99_999 ? quantity : null,
      unitCost: parseCost(row.costText),
    }
  })
  const received = lines.filter((line) => line.quantity !== 0)
  const allPriced = received.every((line) => typeof line.unitCost === 'number')
  // Kuruş hesabında 0.1 + 0.2 hatası olmasın diye yuvarlanır. Asıl hesabı API yapar.
  const total = received.reduce(
    (sum, line) =>
      sum + Math.round((line.quantity ?? 0) * (line.unitCost ?? 0) * 100) / 100,
    0
  )
  const update = (
    id: string,
    values: { quantityText?: string; costText?: string }
  ) =>
    setRows((all) =>
      all.map((row) => (row.item.id === id ? { ...row, ...values } : row))
    )

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (
      received.length === 0 ||
      lines.some((l) => l.quantity === null || l.unitCost === undefined)
    )
      return
    save.mutate({
      items: lines.map((line) => ({
        itemId: line.item.id,
        quantity: line.quantity,
        unitCost: line.quantity === 0 ? null : line.unitCost,
      })),
      paidWith: allPriced && total > 0 && paidWith !== 'debt' ? paidWith : null,
    })
  }

  return (
    <form
      onSubmit={submit}
      noValidate
      className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'
    >
      <div>
        <h2 className='text-lg font-semibold'>Siparişi teslim al</h2>
        <p className='text-sm text-muted-foreground'>
          Eksik geldiyse miktarı düzelt, hiç gelmeyen parçaya 0 yaz.
        </p>
      </div>
      <ul className='divide-y border-y'>
        {lines.map(({ item, quantityText, costText, quantity }) => (
          <li key={item.id} className='space-y-3 py-4'>
            <p className='font-medium break-words'>{item.partName}</p>
            <div className='grid grid-cols-2 items-start gap-3'>
              <NumberField
                label='Gelen miktar'
                suffix={item.unit}
                value={quantityText}
                onChange={(text) => update(item.id, { quantityText: text })}
                error={showErrors && quantity === null && 'Miktarı yaz.'}
              />
              {quantity !== 0 && (
                <CostField
                  label={`Alış fiyatı (1 ${item.unit})`}
                  value={costText}
                  onChange={(text) => update(item.id, { costText: text })}
                  showErrors={showErrors}
                />
              )}
            </div>
          </li>
        ))}
      </ul>
      {total > 0 && allPriced && (
        <ChoiceField
          label='Ödeme'
          choices={[{ value: 'debt', label: 'Veresiye' }, ...paymentMethods]}
          value={paidWith}
          onChange={setPaidWith}
        />
      )}
      <p className='text-sm text-muted-foreground'>
        {total > 0 &&
          (allPriced && paidWith !== 'debt'
            ? `${formatMoney(total)} ödendi olarak yazılacak, borç oluşmayacak.`
            : `Tedarikçiye ${formatMoney(total)} borç yazılacak.`)}{' '}
        {received.length > 0 &&
          !allPriced &&
          'Alış fiyatı yazılmayan parça için borç yazılmaz. Peşin ödeme, bütün fiyatlar yazılınca seçilebilir.'}
      </p>
      {showErrors && received.length === 0 && (
        <ErrorMessage>Hiç parça gelmediyse siparişi iptal et.</ErrorMessage>
      )}
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Stoğa ekle'
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}
