import { useDeferredValue, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { formatMoney, formatNumber } from '@/lib/format'
import { partsQuery } from '@/lib/queries'
import { type Part } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { TextField } from '@/components/field'

export function PartPicker({
  onPick,
  onClose,
  inStockOnly = false,
}: {
  onPick: (part: Part) => void
  onClose: () => void
  /** İş emrinde stokta olmayan parça seçilemez, siparişte seçilebilir. */
  inStockOnly?: boolean
}) {
  const [search, setSearch] = useState('')
  const { data: parts, error } = useQuery(
    partsQuery({ search: useDeferredValue(search.trim()) })
  )

  return (
    <div className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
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
                disabled={inStockOnly && part.quantityOnHand <= 0}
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

export function PartInfo({ part }: { part: Part }) {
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
