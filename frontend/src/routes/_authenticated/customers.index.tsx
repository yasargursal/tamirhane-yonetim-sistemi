import { useDeferredValue, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute, useNavigate } from '@tanstack/react-router'
import { Plus } from 'lucide-react'
import { customersQuery } from '@/lib/queries'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { TextField } from '@/components/field'
import { CustomerForm } from '@/features/customers/customer-form'

export const Route = createFileRoute('/_authenticated/customers/')({
  component: CustomersPage,
})

/** API bir seferde en çok bu kadar müşteri döner (CustomerEndpoints.MaxResults). */
const MAX_RESULTS = 50

function CustomersPage() {
  const [adding, setAdding] = useState(false)
  const [search, setSearch] = useState('')
  const term = useDeferredValue(search.trim())
  const { data: customers, error, refetch } = useQuery(customersQuery(term))
  const navigate = useNavigate()

  return (
    <div className='space-y-6'>
      <div className='flex items-center justify-between gap-3'>
        <h1 className='text-2xl font-semibold tracking-tight'>Müşteriler</h1>
        {!adding && (
          <Button className='h-11 text-base' onClick={() => setAdding(true)}>
            <Plus />
            Yeni müşteri
          </Button>
        )}
      </div>
      {adding && (
        <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
          <CustomerForm
            onDone={(customer) =>
              navigate({ to: '/customers/$id', params: { id: customer.id } })
            }
            onCancel={() => setAdding(false)}
          />
        </div>
      )}
      <TextField
        label='Müşteri ara'
        placeholder='Ad veya telefon'
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />
      {error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : !customers ? (
        <Skeleton className='h-40 w-full' />
      ) : customers.length === 0 ? (
        <p className='text-muted-foreground'>
          {term ? 'Aramaya uyan müşteri yok.' : 'Henüz müşteri eklenmemiş.'}
        </p>
      ) : (
        <>
          <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
            {customers.map((customer) => (
              <li key={customer.id}>
                <Link
                  to='/customers/$id'
                  params={{ id: customer.id }}
                  className='flex min-h-16 flex-col justify-center px-4 py-3 outline-none hover:bg-accent focus-visible:bg-accent'
                >
                  <span className='font-medium break-words'>
                    {customer.fullName}
                  </span>
                  {customer.phone && (
                    <span className='text-sm text-muted-foreground'>
                      {customer.phone}
                    </span>
                  )}
                </Link>
              </li>
            ))}
          </ul>
          {customers.length === MAX_RESULTS && (
            <p className='text-sm text-muted-foreground'>
              İlk {MAX_RESULTS} müşteri gösteriliyor. Aradığın yoksa adını veya
              telefonunu yaz.
            </p>
          )}
        </>
      )}
    </div>
  )
}
