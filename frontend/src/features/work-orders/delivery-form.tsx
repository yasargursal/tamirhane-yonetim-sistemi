import { useState, type FormEvent } from 'react'
import { formatMoney, parseNumber } from '@/lib/format'
import { type PaymentMethod, type WorkOrder } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { ChoiceField, FormActions } from '@/components/field'
import { NumberField } from '@/components/number-field'
import { paymentMethods } from '@/features/accounts/payment-methods'
import { NextServiceFields } from '@/features/reminders/next-service-fields'
import { useNextService } from '@/features/reminders/use-next-service'
import { useChangeOrder } from './use-change-order'

export function DeliveryForm({ order }: { order: WorkOrder }) {
  const [paid, setPaid] = useState<'all' | 'some' | 'none'>('all')
  const [amountText, setAmountText] = useState('')
  const [method, setMethod] = useState<PaymentMethod>('cash')
  const [showErrors, setShowErrors] = useState(false)
  const deliver = useChangeOrder(order.id)
  const plan = order.nextServiceOn
    ? { nextServiceOn: order.nextServiceOn, nextServiceKm: order.nextServiceKm }
    : null
  const nextService = useNextService('keep')

  const amount =
    paid === 'all'
      ? order.total
      : paid === 'none'
        ? 0
        : parseNumber(amountText, 2)
  const valid =
    amount !== null && amount <= order.total && (paid !== 'some' || amount > 0)
  // Kuruş hesabında 0.1 + 0.2 hatası olmasın diye yuvarlanır. Asıl hesabı API yapar.
  const debt = valid ? Math.round((order.total - amount) * 100) / 100 : 0

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!valid || nextService.error) return
    deliver.mutate({
      path: '/delivery',
      method: 'POST',
      body: {
        payment: amount > 0 ? { amount, method } : null,
        nextService: nextService.body,
      },
    })
  }

  return (
    <form
      onSubmit={submit}
      noValidate
      className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'
    >
      <h2 className='text-lg font-semibold'>Teslim et</h2>
      {order.total > 0 ? (
        <>
          <ChoiceField
            label='Ödeme alındı mı?'
            choices={[
              { value: 'all', label: 'Tamamı' },
              { value: 'some', label: 'Bir kısmı' },
              { value: 'none', label: 'Veresiye' },
            ]}
            value={paid}
            onChange={setPaid}
          />
          {paid === 'some' && (
            <NumberField
              label='Alınan tutar'
              suffix='TL'
              value={amountText}
              onChange={setAmountText}
              autoFocus
              error={
                showErrors &&
                !valid &&
                `0 ile ${formatMoney(order.total)} arasında bir tutar yaz.`
              }
            />
          )}
          {paid !== 'none' && (
            <ChoiceField
              label='Ödeme yöntemi'
              choices={paymentMethods}
              value={method}
              onChange={setMethod}
            />
          )}
          {debt > 0 && (
            <p className='font-medium'>
              {order.customerName} adına {formatMoney(debt)} borç yazılacak.
            </p>
          )}
        </>
      ) : (
        <p>Tutar sıfır, borç yazılmayacak.</p>
      )}
      <NextServiceFields
        form={nextService}
        plan={plan}
        odometerKm={order.odometerKm ?? order.previousOdometerKm}
        keepLabel={plan ? 'Aynı kalsın' : 'Yazma'}
        showErrors={showErrors}
      />
      <p className='text-sm text-muted-foreground'>
        Teslimden sonra iş emri değiştirilemez.
      </p>
      {deliver.error && <ErrorMessage>{deliver.error.message}</ErrorMessage>}
      <FormActions submitLabel='Aracı teslim et' pending={deliver.isPending} />
    </form>
  )
}
