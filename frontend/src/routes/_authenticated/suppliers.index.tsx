import { useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute, useNavigate } from '@tanstack/react-router'
import { ArrowLeft, Plus } from 'lucide-react'
import { formatMoney } from '@/lib/format'
import { meQuery, supplierBalancesQuery, suppliersQuery } from '@/lib/queries'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { ChoiceField } from '@/components/field'
import { SupplierForm } from '@/features/suppliers/supplier-form'

export const Route = createFileRoute('/_authenticated/suppliers/')({
  component: SuppliersPage,
})

function SuppliersPage() {
  const { data: me } = useSuspenseQuery(meQuery)
  const [adding, setAdding] = useState(false)
  const [show, setShow] = useState<'active' | 'all'>('active')
  const {
    data: suppliers,
    error,
    refetch,
  } = useQuery(suppliersQuery(show === 'all'))
  // Borç alış fiyatını ele verdiği için yalnızca patron görür, API de başkasına vermez.
  const balances = useQuery({
    ...supplierBalancesQuery,
    enabled: me.role === 'owner',
  })
  const balanceOf = (id: string) =>
    balances.data?.find((b) => b.supplierId === id)?.balance ?? 0
  const totalDebt = (balances.data ?? [])
    .filter((b) => b.balance > 0)
    .reduce((sum, b) => sum + b.balance, 0)
  const navigate = useNavigate()

  return (
    <div className='space-y-6'>
      <Link
        to='/parts'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Stok
      </Link>
      <div className='flex items-center justify-between gap-3'>
        <h1 className='text-2xl font-semibold tracking-tight'>Tedarikçiler</h1>
        {!adding && (
          <Button className='h-11 text-base' onClick={() => setAdding(true)}>
            <Plus />
            Yeni tedarikçi
          </Button>
        )}
      </div>
      {adding && (
        <SupplierForm
          onDone={({ id }) =>
            navigate({ to: '/suppliers/$id', params: { id } })
          }
          onCancel={() => setAdding(false)}
        />
      )}
      {/* Kaldırılanı yalnızca patron geri getirebilir. */}
      {me.role === 'owner' && (
        <ChoiceField
          label='Göster'
          choices={[
            { value: 'active', label: 'Kullanımda' },
            { value: 'all', label: 'Kaldırılanlar dahil' },
          ]}
          value={show}
          onChange={setShow}
        />
      )}
      {balances.error && (
        <LoadError error={balances.error} onRetry={balances.refetch} />
      )}
      {totalDebt > 0 && (
        <p className='flex items-baseline justify-between gap-3'>
          <span>Tedarikçilere toplam borç</span>
          <span className='text-xl font-bold tabular-nums'>
            {formatMoney(totalDebt)}
          </span>
        </p>
      )}
      {error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : !suppliers ? (
        <Skeleton className='h-40 w-full' />
      ) : suppliers.length === 0 ? (
        <p className='text-muted-foreground'>
          Henüz tedarikçi eklenmemiş. Eklersen stok girişinde parçanın kimden
          alındığını seçebilirsin.
        </p>
      ) : (
        <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
          {suppliers.map((supplier) => (
            <li key={supplier.id}>
              <Link
                to='/suppliers/$id'
                params={{ id: supplier.id }}
                className='flex min-h-16 items-center justify-between gap-3 px-4 py-3 outline-none hover:bg-accent focus-visible:bg-accent'
              >
                <span className='min-w-0'>
                  <span className='block font-medium break-words'>
                    {supplier.name}
                  </span>
                  <span className='block text-sm break-words text-muted-foreground'>
                    {[
                      supplier.contactName,
                      supplier.phone,
                      !supplier.isActive && 'Kaldırıldı',
                    ]
                      .filter(Boolean)
                      .join(', ')}
                  </span>
                </span>
                {balanceOf(supplier.id) !== 0 && (
                  <span className='shrink-0 text-right font-semibold tabular-nums'>
                    {formatMoney(Math.abs(balanceOf(supplier.id)))}
                    {balanceOf(supplier.id) < 0 && (
                      <span className='block text-sm font-normal text-muted-foreground'>
                        Alacak
                      </span>
                    )}
                  </span>
                )}
              </Link>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
