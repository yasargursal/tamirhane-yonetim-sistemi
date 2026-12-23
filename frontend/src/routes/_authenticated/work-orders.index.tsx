import { useEffect, useState } from 'react'
import { useInfiniteQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft } from 'lucide-react'
import { workOrderListQuery, type OrderFilter } from '@/lib/queries'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { ChoiceField, TextField, type Choice } from '@/components/field'
import { OrderList } from '@/features/work-orders/order-list'

const statuses: Choice<NonNullable<OrderFilter['status']> | 'all'>[] = [
  { value: 'all', label: 'Hepsi' },
  { value: 'open', label: 'Açık' },
  { value: 'delivered', label: 'Teslim' },
  { value: 'cancelled', label: 'İptal' },
]

const isoDate = (value: unknown) =>
  typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value)
    ? value
    : undefined

// Filtreler adreste durur: iş emrine girip geri dönünce kaybolmaz.
export const Route = createFileRoute('/_authenticated/work-orders/')({
  component: WorkOrdersPage,
  validateSearch: (search): OrderFilter => ({
    q: search.q ? String(search.q) : undefined,
    status: (['open', 'delivered', 'cancelled'] as const).find(
      (status) => status === search.status
    ),
    from: isoDate(search.from),
    to: isoDate(search.to),
  }),
})

function WorkOrdersPage() {
  const filter = Route.useSearch()
  const navigate = Route.useNavigate()
  const [text, setText] = useState(filter.q ?? '')
  const query = useInfiniteQuery(workOrderListQuery(filter))
  const orders = query.data?.pages.flat()

  // Her harfte değil, yazmaya kısa bir ara verilince aranır.
  useEffect(() => {
    const timer = setTimeout(() => {
      const q = text.trim() || undefined
      if (q !== filter.q)
        navigate({ search: (prev) => ({ ...prev, q }), replace: true })
    }, 300)
    return () => clearTimeout(timer)
  }, [text, filter.q, navigate])

  const change = (values: Partial<OrderFilter>) =>
    navigate({ search: (prev) => ({ ...prev, ...values }), replace: true })

  return (
    <div className='space-y-6'>
      <Link
        to='/'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Dükkandaki araçlar
      </Link>
      <h1 className='text-2xl font-semibold tracking-tight'>
        Bütün iş emirleri
      </h1>
      <TextField
        label='İş emri ara'
        placeholder='Plaka, müşteri veya iş emri numarası'
        value={text}
        onChange={(e) => setText(e.target.value)}
        maxLength={100}
      />
      <ChoiceField
        label='Durum'
        choices={statuses}
        value={filter.status ?? 'all'}
        onChange={(status) =>
          change({ status: status === 'all' ? undefined : status })
        }
      />
      <div className='grid grid-cols-2 gap-3 sm:max-w-md'>
        <TextField
          label='İlk gün'
          type='date'
          value={filter.from ?? ''}
          max={filter.to}
          onChange={(e) => change({ from: e.target.value || undefined })}
        />
        <TextField
          label='Son gün'
          type='date'
          value={filter.to ?? ''}
          min={filter.from}
          onChange={(e) => change({ to: e.target.value || undefined })}
        />
      </div>
      {!orders && query.error ? (
        <LoadError error={query.error} onRetry={query.refetch} />
      ) : !orders ? (
        <Skeleton className='h-40 w-full' />
      ) : orders.length === 0 ? (
        <p className='text-muted-foreground'>
          {Object.values(filter).some(Boolean)
            ? 'Aramaya uyan iş emri yok.'
            : 'Henüz iş emri açılmamış.'}
        </p>
      ) : (
        <>
          <OrderList orders={orders} detailed />
          {query.isFetchNextPageError && (
            <ErrorMessage>{query.error?.message}</ErrorMessage>
          )}
          {query.hasNextPage && (
            <Button
              variant='outline'
              className='h-12 w-full bg-card text-base'
              disabled={query.isFetchingNextPage}
              onClick={() => query.fetchNextPage()}
            >
              {query.isFetchingNextPage
                ? 'Yükleniyor…'
                : 'Daha eskileri göster'}
            </Button>
          )}
        </>
      )}
    </div>
  )
}
