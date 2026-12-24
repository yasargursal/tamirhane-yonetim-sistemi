import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, newIdempotencyKey } from '@/lib/api'
import { formatMoney, parseNumber } from '@/lib/format'
import { type PaymentMethod } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { ChoiceField, FormActions, TextField } from '@/components/field'
import { NumberField } from '@/components/number-field'
import { type AccountTarget } from './account-target'
import { paymentMethods } from './payment-methods'

/** Müşteri ve tedarikçi hesabı aynı formları kullanır, farkı target taşır. */
type Props = { target: AccountTarget; balance: number; onClose: () => void }
const formClass = 'space-y-5 rounded-xl border bg-card shadow-xs p-4 sm:p-5'

function useAddTransaction(
  { url, queryKey }: AccountTarget,
  path: 'payments' | 'corrections' | `payments/${string}/cancellation`,
  onDone: () => void
) {
  const queryClient = useQueryClient()
  // Form açık kaldıkça aynı kalır: bağlantı kopup düğmeye yeniden basılırsa ödeme iki kez yazılmaz.
  const [idempotencyKey] = useState(newIdempotencyKey)
  return useMutation({
    mutationFn: (body: unknown) =>
      api<unknown>(`${url}/${path}`, {
        method: 'POST',
        body,
        idempotencyKey,
      }),
    onSuccess: (account) => {
      queryClient.setQueryData(queryKey, account)
      onDone()
    },
    // Hatada da yenilenir: borç bu sırada başka biri tarafından ödenmiş olabilir.
    onSettled: () => queryClient.invalidateQueries({ queryKey: [queryKey[0]] }),
  })
}

export function PaymentForm({ target, balance, onClose }: Props) {
  const [paid, setPaid] = useState<'all' | 'some'>('all')
  const [amountText, setAmountText] = useState('')
  const [method, setMethod] = useState<PaymentMethod>('cash')
  const [note, setNote] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const save = useAddTransaction(target, 'payments', onClose)

  const amount = paid === 'all' ? balance : parseNumber(amountText, 2)
  const valid = amount !== null && amount > 0 && amount <= balance

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!valid) return
    save.mutate({ amount, method, note: note.trim() || null })
  }

  return (
    <form onSubmit={submit} noValidate className={formClass}>
      <h2 className='text-lg font-semibold'>{target.payLabel}</h2>
      <ChoiceField
        label='Ne kadarı ödendi?'
        choices={[
          { value: 'all', label: 'Tamamı' },
          { value: 'some', label: 'Bir kısmı' },
        ]}
        value={paid}
        onChange={setPaid}
      />
      {paid === 'some' && (
        <NumberField
          label={target.amountLabel}
          suffix='TL'
          value={amountText}
          onChange={setAmountText}
          autoFocus
          error={
            showErrors &&
            !valid &&
            `0 ile ${formatMoney(balance)} arasında bir tutar yaz.`
          }
        />
      )}
      <ChoiceField
        label='Ödeme yöntemi'
        choices={paymentMethods}
        value={method}
        onChange={setMethod}
      />
      <TextField
        label='Not (isteğe bağlı)'
        value={note}
        onChange={(e) => setNote(e.target.value)}
        maxLength={500}
      />
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel={
          valid
            ? `${formatMoney(amount)} ${target.payLabel.toLocaleLowerCase('tr')}`
            : target.payLabel
        }
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}

/** Yanlış girilen ödeme için. Ödeme silinmez, borç geri gelir ve özet toplamından çıkar. */
export function CancelPaymentForm({
  target,
  payment,
  onClose,
}: Omit<Props, 'balance'> & { payment: { id: string; amount: number } }) {
  const [note, setNote] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const save = useAddTransaction(
    target,
    `payments/${payment.id}/cancellation`,
    onClose
  )

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (note.trim()) save.mutate({ note })
  }

  return (
    <form onSubmit={submit} noValidate className='space-y-4 pt-3'>
      <p>
        {formatMoney(-payment.amount)} {target.cancelText} Bu işlem geri
        alınamaz.
      </p>
      <TextField
        label='İptal nedeni'
        placeholder={target.cancelExample}
        value={note}
        onChange={(e) => setNote(e.target.value)}
        maxLength={500}
        autoFocus
        error={showErrors && !note.trim() && 'İptalin nedenini yaz.'}
      />
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Ödemeyi iptal et'
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}

/** Defterden aktarılan eski borç veya indirim gibi durumlar için. */
export function CorrectionForm({ target, onClose }: Omit<Props, 'balance'>) {
  const [direction, setDirection] = useState<'up' | 'down'>('up')
  const [amountText, setAmountText] = useState('')
  const [note, setNote] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const save = useAddTransaction(target, 'corrections', onClose)
  const amount = parseNumber(amountText, 2)
  const valid = amount !== null && amount > 0 && amount <= 9_999_999

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!valid || !note.trim()) return
    save.mutate({ amount: direction === 'up' ? amount : -amount, note })
  }

  return (
    <form onSubmit={submit} noValidate className={formClass}>
      <h2 className='text-lg font-semibold'>Hesap düzeltme</h2>
      <ChoiceField
        label='Borç'
        choices={[
          { value: 'up', label: 'Artsın' },
          { value: 'down', label: 'Azalsın' },
        ]}
        value={direction}
        onChange={setDirection}
      />
      <NumberField
        label='Tutar'
        suffix='TL'
        value={amountText}
        onChange={setAmountText}
        error={showErrors && !valid && 'Tutarı rakamla yaz, örnek: 1250,50'}
      />
      <TextField
        label='Nedeni'
        placeholder='Örnek: defterden aktarılan borç'
        value={note}
        onChange={(e) => setNote(e.target.value)}
        maxLength={500}
        error={showErrors && !note.trim() && 'Düzeltmenin nedenini yaz.'}
      />
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Hesabı düzelt'
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}
