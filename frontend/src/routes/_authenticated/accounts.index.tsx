import { useDeferredValue, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { formatMoney } from '@/lib/format'
import { customersQuery, debtorsQuery } from '@/lib/queries'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { TextField } from '@/components/field'

export const Route = createFileRoute('/_authenticated/accounts/')({
  component: AccountsPage,
})

function AccountsPage() {
  const [search, setSearch] = useState('')
  const term = useDeferredValue(search.trim())

  return (
    <div className='space-y-6'>
      <h1 className='text-2xl font-semibold tracking-tight'>Borçlar</h1>
      <TextField
        label='Müşteri ara'
        placeholder='Ad veya telefon'
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />
      {/* Arama bütün müşterilerde yapılır: borcu olmayanın hesabına da bakılabilir. */}
      {term.length >= 2 ? <SearchResults term={term} /> : <Debtors />}
    </div>
  )
}

function Debtors() {
  const { data: debtors, error, refetch } = useQuery(debtorsQuery)

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!debtors) return <Skeleton className='h-40 w-full' />
  if (debtors.length === 0)
    return <p className='text-muted-foreground'>Borcu olan müşteri yok.</p>

  const total = debtors.reduce((sum, debtor) => sum + debtor.balance, 0)
  return (
    <>
      <p className='flex items-baseline justify-between gap-3'>
        <span>{debtors.length} müşterinin toplam borcu</span>
        <span className='text-xl font-bold tabular-nums'>
          {formatMoney(total)}
        </span>
      </p>
      <CustomerList
        customers={debtors.map((debtor) => ({
          ...debtor,
          id: debtor.customerId,
        }))}
      />
    </>
  )
}

function SearchResults({ term }: { term: string }) {
  const { data: customers, error, refetch } = useQuery(customersQuery(term))

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!customers) return <Skeleton className='h-40 w-full' />
  if (customers.length === 0)
    return <p className='text-muted-foreground'>Müşteri bulunamadı.</p>
  return <CustomerList customers={customers} />
}

type Row = {
  id: string
  fullName: string
  phone: string | null
  balance?: number
}

function CustomerList({ customers }: { customers: Row[] }) {
  return (
    <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
      {customers.map((customer) => (
        <li key={customer.id}>
          <Link
            to='/accounts/$customerId'
            params={{ customerId: customer.id }}
            className='flex min-h-16 items-center justify-between gap-3 px-4 py-3 outline-none hover:bg-accent focus-visible:bg-accent'
          >
            <span className='min-w-0'>
              <span className='block font-medium break-words'>
                {customer.fullName}
              </span>
              {customer.phone && (
                <span className='block text-sm text-muted-foreground'>
                  {customer.phone}
                </span>
              )}
            </span>
            {customer.balance !== undefined && (
              <span className='shrink-0 font-semibold tabular-nums'>
                {formatMoney(customer.balance)}
              </span>
            )}
          </Link>
        </li>
      ))}
    </ul>
  )
}
