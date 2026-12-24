import { useDeferredValue, useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute, useNavigate } from '@tanstack/react-router'
import { ChevronRight, Plus } from 'lucide-react'
import { formatMoney, formatNumber } from '@/lib/format'
import { meQuery, partsQuery } from '@/lib/queries'
import { type Part } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { ChoiceField, TextField, type Choice } from '@/components/field'
import { PartForm } from '@/features/parts/part-form'

export const Route = createFileRoute('/_authenticated/parts/')({
  component: PartsPage,
})

type Filter = 'active' | 'low' | 'all'

function PartsPage() {
  const { data: me } = useSuspenseQuery(meQuery)
  const [adding, setAdding] = useState(false)
  const [search, setSearch] = useState('')
  const [filter, setFilter] = useState<Filter>('active')
  const navigate = useNavigate()
  const {
    data: parts,
    error,
    refetch,
  } = useQuery(
    partsQuery({
      search: useDeferredValue(search.trim()),
      low: filter === 'low',
      includeInactive: filter === 'all',
    })
  )

  const filters: Choice<Filter>[] = [
    { value: 'active', label: 'Kullanımda' },
    { value: 'low', label: 'Azalanlar' },
  ]
  // Kaldırılan parçayı yalnızca patron geri getirebilir.
  if (me.role === 'owner')
    filters.push({ value: 'all', label: 'Kaldırılanlar dahil' })

  return (
    <div className='space-y-6'>
      <div className='flex items-center justify-between gap-3'>
        <h1 className='text-2xl font-semibold tracking-tight'>Stok</h1>
        {me.role !== 'mechanic' && !adding && (
          <Button className='h-11 text-base' onClick={() => setAdding(true)}>
            <Plus />
            Yeni parça
          </Button>
        )}
      </div>
      {adding && (
        <PartForm
          onDone={(part) =>
            navigate({ to: '/parts/$id', params: { id: part.id } })
          }
          onCancel={() => setAdding(false)}
        />
      )}
      {me.role !== 'mechanic' && (
        <nav aria-label='Satın alma' className='-mt-2 mb-4 flex gap-6'>
          <Link
            to='/purchase-orders'
            className='inline-flex h-11 items-center gap-1 font-medium text-primary'
          >
            Siparişler
            <ChevronRight className='size-4' />
          </Link>
          <Link
            to='/suppliers'
            className='inline-flex h-11 items-center gap-1 font-medium text-primary'
          >
            Tedarikçiler
            <ChevronRight className='size-4' />
          </Link>
        </nav>
      )}
      <TextField
        label='Parça ara'
        placeholder='Ad veya kod'
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />
      <ChoiceField
        label='Göster'
        choices={filters}
        value={filter}
        onChange={setFilter}
      />
      {error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : !parts ? (
        <Skeleton className='h-40 w-full' />
      ) : parts.length === 0 ? (
        <p className='text-muted-foreground'>
          {search.trim()
            ? 'Aramaya uyan parça yok.'
            : filter === 'low'
              ? 'Azalan parça yok.'
              : 'Henüz parça eklenmemiş.'}
        </p>
      ) : (
        <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
          {parts.map((part) => (
            <li key={part.id}>
              <PartRow part={part} />
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

function PartRow({ part }: { part: Part }) {
  return (
    <Link
      to='/parts/$id'
      params={{ id: part.id }}
      className='flex items-center justify-between gap-3 p-4 outline-none hover:bg-accent focus-visible:bg-accent'
    >
      <span className='min-w-0'>
        <span className='block font-medium break-words'>{part.name}</span>
        <span className='block text-sm text-muted-foreground tabular-nums'>
          {[
            part.code,
            formatMoney(part.salePrice),
            !part.isActive && 'Kaldırıldı',
          ]
            .filter(Boolean)
            .join(', ')}
        </span>
      </span>
      <span className='shrink-0 text-right'>
        <span className='block font-semibold tabular-nums'>
          {formatNumber(part.quantityOnHand)} {part.unit}
        </span>
        {part.isLow && (
          <span className='block text-sm font-medium text-in-progress'>
            Azaldı
          </span>
        )}
      </span>
    </Link>
  )
}
