import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ChevronRight } from 'lucide-react'
import { formatMoney, formatNumber } from '@/lib/format'
import {
  collectionsQuery,
  debtorsQuery,
  partsQuery,
  profitQuery,
} from '@/lib/queries'
import { type CollectionTotals } from '@/lib/types'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { paymentMethods } from '@/features/accounts/payment-methods'
import { ProfitBreakdown } from '@/features/profit/profit-breakdown'

/** Yalnızca patron. Menüde başkasına görünmez, adresi yazana da API ödemeleri vermez. */
export const Route = createFileRoute('/_authenticated/summary')({
  component: SummaryPage,
})

function SummaryPage() {
  const { data, error, refetch } = useQuery(collectionsQuery)

  if (error) return <LoadError error={error} onRetry={refetch} />
  return (
    <div className='space-y-8'>
      <h1 className='text-2xl font-semibold tracking-tight'>Özet</h1>
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>Alınan ödemeler</h2>
        {data ? (
          <div className='grid gap-3 md:grid-cols-2'>
            <Collected label='Bugün' totals={data.today} />
            <Collected label='Bu ay' totals={data.month} />
          </div>
        ) : (
          <Skeleton className='h-48 w-full' />
        )}
      </section>
      <section className='space-y-3'>
        <div>
          <h2 className='text-lg font-semibold'>Kâr</h2>
          <p className='text-sm text-muted-foreground'>
            Teslim edilen işlerden, ödemesi alınmamış olsa da. Kira ve maaş gibi
            giderler ile hesap düzeltmeleri düşülmez.
          </p>
        </div>
        <ProfitSection />
      </section>
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>Alacaklar</h2>
        <Receivables />
      </section>
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>Azalan parçalar</h2>
        <LowParts />
      </section>
    </div>
  )
}

function ProfitSection() {
  const { data, error, refetch } = useQuery(profitQuery)

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!data) return <Skeleton className='h-48 w-full' />
  return (
    <div className='grid gap-3 md:grid-cols-2'>
      <ProfitBreakdown label='Bugün' totals={data.today} />
      <ProfitBreakdown label='Bu ay' totals={data.month} />
    </div>
  )
}

function Collected({
  label,
  totals,
}: {
  label: string
  totals: CollectionTotals
}) {
  return (
    <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
      <h3 className='text-sm text-muted-foreground'>{label}</h3>
      <p className='text-2xl font-bold tabular-nums'>
        {formatMoney(totals.total)}
      </p>
      <dl className='mt-3 space-y-1.5 border-t pt-3'>
        {paymentMethods.map((method) => (
          <div key={method.value} className='flex justify-between gap-3'>
            <dt className='text-muted-foreground'>{method.label}</dt>
            <dd className='tabular-nums'>
              {formatMoney(totals[method.value])}
            </dd>
          </div>
        ))}
      </dl>
    </div>
  )
}

function Receivables() {
  const { data: debtors, error, refetch } = useQuery(debtorsQuery)

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!debtors) return <Skeleton className='h-20 w-full' />
  if (debtors.length === 0)
    return <p className='text-muted-foreground'>Borcu olan müşteri yok.</p>
  return (
    <Link
      to='/accounts'
      className='flex items-center justify-between gap-3 rounded-xl border bg-card p-4 shadow-xs outline-none hover:bg-accent focus-visible:bg-accent sm:p-5'
    >
      <span>
        <span className='block text-sm text-muted-foreground'>
          {debtors.length} müşterinin toplam borcu
        </span>
        <span className='block text-2xl font-bold tabular-nums'>
          {formatMoney(debtors.reduce((sum, d) => sum + d.balance, 0))}
        </span>
      </span>
      <ChevronRight className='size-5 shrink-0 text-muted-foreground' />
    </Link>
  )
}

function LowParts() {
  const {
    data: parts,
    error,
    refetch,
  } = useQuery(partsQuery({ search: '', low: true }))

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!parts) return <Skeleton className='h-20 w-full' />
  if (parts.length === 0)
    return <p className='text-muted-foreground'>Azalan parça yok.</p>
  return (
    <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
      {parts.map((part) => (
        <li key={part.id}>
          <Link
            to='/parts/$id'
            params={{ id: part.id }}
            className='flex min-h-14 items-center justify-between gap-3 px-4 py-3 outline-none hover:bg-accent focus-visible:bg-accent'
          >
            <span className='min-w-0 font-medium break-words'>{part.name}</span>
            <span className='shrink-0 text-right'>
              <span className='block font-semibold tabular-nums'>
                {formatNumber(part.quantityOnHand)} {part.unit}
              </span>
              <span className='block text-sm text-muted-foreground tabular-nums'>
                En az {formatNumber(part.minQuantity)} olmalı
              </span>
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
