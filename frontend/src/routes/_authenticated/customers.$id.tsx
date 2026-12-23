import { useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute, useNavigate } from '@tanstack/react-router'
import { ArrowLeft, ChevronRight, Pencil, Plus } from 'lucide-react'
import { ApiError } from '@/lib/api'
import { formatMoney } from '@/lib/format'
import { accountQuery, customerQuery, meQuery } from '@/lib/queries'
import { type CustomerDetail } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { PhoneButton } from '@/components/phone-button'
import { Plate } from '@/components/plate'
import { CustomerForm } from '@/features/customers/customer-form'
import { VehicleForm } from '@/features/vehicles/vehicle-form'
import { OrderList } from '@/features/work-orders/order-list'

export const Route = createFileRoute('/_authenticated/customers/$id')({
  component: CustomerPage,
})

function CustomerPage() {
  const { id } = Route.useParams()
  const { data: customer, error, refetch } = useQuery(customerQuery(id))

  return (
    <div className='space-y-6'>
      <Link
        to='/customers'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Bütün müşteriler
      </Link>
      {customer ? (
        <Detail key={customer.id} customer={customer} />
      ) : error instanceof ApiError && error.status === 404 ? (
        <p>Bu müşteri bulunamadı.</p>
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-48 w-full' />
      )}
    </div>
  )
}

function Detail({ customer }: { customer: CustomerDetail }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const [form, setForm] = useState<'customer' | 'vehicle' | null>(null)
  const navigate = useNavigate()
  const close = () => setForm(null)

  return (
    <>
      <header className='flex flex-wrap items-center justify-between gap-3'>
        <h1 className='min-w-0 text-2xl font-semibold tracking-tight break-words'>
          {customer.fullName}
        </h1>
        {customer.phone && <PhoneButton phone={customer.phone} />}
      </header>
      {customer.note && (
        <p className='break-words whitespace-pre-line'>{customer.note}</p>
      )}
      {form === 'customer' ? (
        <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
          <CustomerForm customer={customer} onDone={close} onCancel={close} />
        </div>
      ) : (
        <Button
          variant='outline'
          className='h-11 bg-card'
          onClick={() => setForm('customer')}
        >
          <Pencil />
          Müşteriyi düzelt
        </Button>
      )}
      {/* Usta borçları göremez, API de reddeder. */}
      {me.role !== 'mechanic' && <Balance customerId={customer.id} />}
      <section className='space-y-3'>
        <div className='flex items-center justify-between gap-3'>
          <h2 className='text-lg font-semibold'>Araçları</h2>
          {form !== 'vehicle' && (
            <Button
              variant='outline'
              className='h-11 bg-card'
              onClick={() => setForm('vehicle')}
            >
              <Plus />
              Araç ekle
            </Button>
          )}
        </div>
        {form === 'vehicle' && (
          <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
            <VehicleForm
              plate=''
              owner={customer}
              submitLabel='Aracı kaydet'
              // Sıradaki iş genelde iş emri açmak, o da aracın sayfasında.
              onDone={(vehicle) =>
                navigate({
                  to: '/vehicles/$plate',
                  params: { plate: vehicle.plate },
                })
              }
              onCancel={close}
            />
          </div>
        )}
        {customer.vehicles.length === 0 ? (
          <p className='text-muted-foreground'>Kayıtlı aracı yok.</p>
        ) : (
          <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
            {customer.vehicles.map((vehicle) => (
              <li key={vehicle.id}>
                <Link
                  to='/vehicles/$plate'
                  params={{ plate: vehicle.plate }}
                  className='flex min-h-14 flex-wrap items-center gap-x-4 gap-y-1.5 px-4 py-3 outline-none hover:bg-accent focus-visible:bg-accent'
                >
                  <Plate plate={vehicle.plate} />
                  <span className='min-w-0 break-words text-muted-foreground'>
                    {[vehicle.brand, vehicle.model, vehicle.year]
                      .filter(Boolean)
                      .join(' ')}
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </section>
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>İş emirleri</h2>
        {customer.workOrders.length === 0 ? (
          <p className='text-muted-foreground'>Henüz iş emri açılmamış.</p>
        ) : (
          <OrderList orders={customer.workOrders} hideCustomer />
        )}
      </section>
    </>
  )
}

function Balance({ customerId }: { customerId: string }) {
  const { data: account, error, refetch } = useQuery(accountQuery(customerId))

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!account) return <Skeleton className='h-20 w-full' />
  return (
    <Link
      to='/accounts/$customerId'
      params={{ customerId }}
      className='flex items-center justify-between gap-3 rounded-xl border bg-card p-4 shadow-xs outline-none hover:bg-accent focus-visible:bg-accent sm:p-5'
    >
      <span>
        <span className='block text-sm text-muted-foreground'>
          {account.balance < 0 ? 'Dükkanın müşteriye borcu' : 'Güncel borç'}
        </span>
        <span className='block text-2xl font-bold tabular-nums'>
          {formatMoney(Math.abs(account.balance))}
        </span>
      </span>
      <span className='flex items-center gap-1 font-medium text-primary'>
        Hesabını gör
        <ChevronRight className='size-4' />
      </span>
    </Link>
  )
}
