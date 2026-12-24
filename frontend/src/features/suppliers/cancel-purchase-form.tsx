import { useState, type FormEvent } from 'react'
import { formatNumber } from '@/lib/format'
import { type SupplierPurchase } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, TextField } from '@/components/field'
import { useChangePart } from '@/features/parts/use-change-part'

/** Yanlış girilen alım için. Kayıt silinmez, stok ve hesap ters kayıtla geri alınır. */
export function CancelPurchaseForm({
  purchase,
  onClose,
}: {
  purchase: SupplierPurchase
  onClose: () => void
}) {
  const [note, setNote] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangePart(purchase.partId, onClose)

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (note.trim())
      save.mutate({
        path: `/purchases/${purchase.id}/cancellation`,
        method: 'POST',
        body: { note },
      })
  }

  return (
    <form onSubmit={submit} noValidate className='space-y-4 pt-3'>
      <p>
        {formatNumber(purchase.quantity)} {purchase.unit} stoktan düşecek. Bu
        alımla yazılan borç ve peşin ödeme de geri alınacak. Parçanın son alış
        fiyatı değişmez. Bu işlem geri alınamaz.
      </p>
      <TextField
        label='İptal nedeni'
        placeholder='Örnek: yanlış tedarikçi seçildi'
        value={note}
        onChange={(e) => setNote(e.target.value)}
        maxLength={500}
        autoFocus
        error={showErrors && !note.trim() && 'İptalin nedenini yaz.'}
      />
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Alımı iptal et'
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}
