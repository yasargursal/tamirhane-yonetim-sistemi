import { useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useNavigate } from '@tanstack/react-router'
import { Plus, X } from 'lucide-react'
import { formatNumber, parseNumber } from '@/lib/format'
import { suppliersQuery } from '@/lib/queries'
import { type PurchaseNeed } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, SelectField, TextField } from '@/components/field'
import { NumberField } from '@/components/number-field'
import { PartPicker } from '@/features/parts/part-picker'
import { useChangePurchase } from './use-change-purchase'

type Row = { partId: string; name: string; unit: string; quantity: string }

const readQuantity = (row: Row) => {
  const value = parseNumber(row.quantity, 3)
  return value !== null && value > 0 && value <= 99_999 ? value : null
}

/** needs verilirse azalan parçalar önerilen miktarla hazır gelir. */
export function OrderForm({
  supplierId: initialSupplier,
  needs,
  onCancel,
}: {
  supplierId: string
  needs: PurchaseNeed[]
  onCancel: () => void
}) {
  const [supplierId, setSupplierId] = useState(initialSupplier)
  const [rows, setRows] = useState<Row[]>(() =>
    needs.map((need) => ({
      partId: need.partId,
      name: need.partName,
      unit: need.unit,
      quantity: formatNumber(need.suggestedQuantity),
    }))
  )
  const [picking, setPicking] = useState(needs.length === 0)
  const [note, setNote] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const { data: suppliers, error: suppliersError } = useQuery(suppliersQuery())
  const navigate = useNavigate()
  const save = useChangePurchase('', ({ id }) =>
    navigate({ to: '/purchase-orders/$id', params: { id } })
  )

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!supplierId || rows.length === 0 || rows.some((r) => !readQuantity(r)))
      return
    save.mutate({
      supplierId,
      items: rows.map((row) => ({
        partId: row.partId,
        quantity: readQuantity(row),
      })),
      note: note.trim() || null,
    })
  }

  return (
    <section className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
      <h2 className='text-lg font-semibold'>Yeni sipariş</h2>
      {suppliers?.length === 0 && (
        <p>
          Sipariş vermek için önce tedarikçi eklemelisin.{' '}
          <Link
            to='/suppliers'
            className='font-medium text-primary underline underline-offset-4'
          >
            Tedarikçilere git
          </Link>
        </p>
      )}
      <div className='space-y-2'>
        <SelectField
          label='Tedarikçi'
          value={supplierId}
          onChange={(e) => setSupplierId(e.target.value)}
        >
          <option value=''>Seç</option>
          {suppliers?.map((supplier) => (
            <option key={supplier.id} value={supplier.id}>
              {supplier.name}
            </option>
          ))}
        </SelectField>
        {showErrors && !supplierId && (
          <ErrorMessage>Tedarikçiyi seç.</ErrorMessage>
        )}
        {suppliersError && (
          <ErrorMessage>{suppliersError.message}</ErrorMessage>
        )}
      </div>
      {rows.length > 0 && (
        <ul className='divide-y border-y'>
          {rows.map((row) => (
            <li key={row.partId} className='flex items-end gap-2 py-3'>
              <NumberField
                className='min-w-0 flex-1'
                label={row.name}
                suffix={row.unit}
                value={row.quantity}
                onChange={(quantity) =>
                  setRows((all) =>
                    all.map((r) =>
                      r.partId === row.partId ? { ...r, quantity } : r
                    )
                  )
                }
                error={showErrors && !readQuantity(row) && 'Miktarı yaz.'}
              />
              <Button
                type='button'
                variant='ghost'
                className='size-12 text-muted-foreground'
                aria-label={`${row.name} parçasını siparişten çıkar`}
                onClick={() =>
                  setRows((all) => all.filter((r) => r.partId !== row.partId))
                }
              >
                <X />
              </Button>
            </li>
          ))}
        </ul>
      )}
      {picking ? (
        <PartPicker
          onPick={(part) => {
            setRows((all) =>
              all.some((r) => r.partId === part.id)
                ? all
                : [
                    ...all,
                    {
                      partId: part.id,
                      name: part.name,
                      unit: part.unit,
                      quantity: '',
                    },
                  ]
            )
            setPicking(false)
          }}
          onClose={() => setPicking(false)}
        />
      ) : (
        <Button
          type='button'
          variant='outline'
          className='h-11 w-full bg-card'
          onClick={() => setPicking(true)}
        >
          <Plus />
          Parça ekle
        </Button>
      )}
      <form onSubmit={submit} noValidate className='space-y-5'>
        <TextField
          label='Not (isteğe bağlı)'
          placeholder='Örnek: sabah gelsin'
          value={note}
          onChange={(e) => setNote(e.target.value)}
          maxLength={500}
        />
        {showErrors && rows.length === 0 && (
          <ErrorMessage>En az bir parça ekle.</ErrorMessage>
        )}
        {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
        <FormActions
          submitLabel='Siparişi kaydet'
          pending={save.isPending}
          onCancel={onCancel}
        />
      </form>
    </section>
  )
}
