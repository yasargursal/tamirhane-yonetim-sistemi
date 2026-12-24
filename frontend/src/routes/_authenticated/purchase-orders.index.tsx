import { useState } from 'react'
import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, Plus } from 'lucide-react'
import { formatDate, formatNumber } from '@/lib/format'
import { purchaseNeedsQuery, purchaseOrdersQuery } from '@/lib/queries'
import { type PurchaseNeed } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { ChoiceField } from '@/components/field'
import { OrderForm } from '@/features/purchasing/order-form'
import { OrderStatus } from '@/features/purchasing/order-status'

export const Route = createFileRoute('/_authenticated/purchase-orders/')({
  component: PurchaseOrdersPage,
})

type Draft = { supplierId: string; needs: PurchaseNeed[] }

function PurchaseOrdersPage() {
  const [draft, setDraft] = useState<Draft | null>(null)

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
        <h1 className='text-2xl font-semibold tracking-tight'>Siparişler</h1>
        {!draft && (
          <Button
            className='h-11 text-base'
            onClick={() => setDraft({ supplierId: '', needs: [] })}
          >
            <Plus />
            Yeni sipariş
          </Button>
        )}
      </div>
      {draft ? (
        <OrderForm {...draft} onCancel={() => setDraft(null)} />
      ) : (
        <>
          <Needs onOrder={setDraft} />
          <Orders />
        </>
      )}
    </div>
  )
}

/** Azalan parçalar, en son alındıkları tedarikçiye göre gruplanır. */
function Needs({ onOrder }: { onOrder: (draft: Draft) => void }) {
  const { data: needs, error, refetch } = useQuery(purchaseNeedsQuery)
  const groups = new Map<string, PurchaseNeed[]>()
  for (const need of needs ?? []) {
    const key = need.supplierId ?? ''
    groups.set(key, [...(groups.get(key) ?? []), need])
  }

  return (
    <section className='space-y-3'>
      <h2 className='text-lg font-semibold'>Sipariş verilmesi gerekenler</h2>
      {error && !needs ? (
        <LoadError error={error} onRetry={refetch} />
      ) : !needs ? (
        <Skeleton className='h-24 w-full' />
      ) : needs.length === 0 ? (
        <p className='text-muted-foreground'>
          Azalan parçaların hepsi sipariş edilmiş veya azalan parça yok.
        </p>
      ) : (
        [...groups].map(([supplierId, items]) => (
          <div
            key={supplierId}
            className='space-y-3 rounded-xl border bg-card p-4 shadow-xs'
          >
            <h3 className='font-semibold break-words'>
              {items[0].supplierName ?? 'Tedarikçisi belli olmayanlar'}
            </h3>
            <ul className='divide-y border-y'>
              {items.map((need) => (
                <li
                  key={need.partId}
                  className='flex items-start justify-between gap-3 py-3'
                >
                  <span className='min-w-0'>
                    <span className='block break-words'>{need.partName}</span>
                    <span className='block text-sm text-muted-foreground tabular-nums'>
                      {formatNumber(need.quantityOnHand)} {need.unit} var, en az{' '}
                      {formatNumber(need.minQuantity)} olmalı
                      {need.onOrder > 0 &&
                        `, ${formatNumber(need.onOrder)} yolda`}
                    </span>
                  </span>
                  <span className='shrink-0 font-semibold tabular-nums'>
                    {formatNumber(need.suggestedQuantity)} {need.unit}
                  </span>
                </li>
              ))}
            </ul>
            <Button
              className='h-11 w-full sm:w-auto'
              onClick={() => onOrder({ supplierId, needs: items })}
            >
              Sipariş hazırla
            </Button>
          </div>
        ))
      )}
    </section>
  )
}

function Orders() {
  const [show, setShow] = useState<'open' | 'all'>('open')
  const query = useInfiniteQuery(purchaseOrdersQuery(show === 'open'))
  const orders = query.data?.pages.flat()

  return (
    <section className='space-y-3'>
      <h2 className='text-lg font-semibold'>Verilen siparişler</h2>
      <ChoiceField
        label='Göster'
        choices={[
          { value: 'open', label: 'Beklenenler' },
          { value: 'all', label: 'Hepsi' },
        ]}
        value={show}
        onChange={setShow}
      />
      {!orders && query.error ? (
        <LoadError error={query.error} onRetry={query.refetch} />
      ) : !orders ? (
        <Skeleton className='h-24 w-full' />
      ) : orders.length === 0 ? (
        <p className='text-muted-foreground'>
          {show === 'open'
            ? 'Beklenen sipariş yok.'
            : 'Henüz sipariş verilmemiş.'}
        </p>
      ) : (
        <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
          {orders.map((order) => (
            <li key={order.id}>
              <Link
                to='/purchase-orders/$id'
                params={{ id: order.id }}
                className='flex min-h-16 items-center justify-between gap-3 px-4 py-3 outline-none hover:bg-accent focus-visible:bg-accent'
              >
                <span className='min-w-0'>
                  <span className='block font-medium break-words'>
                    {order.supplierName}
                  </span>
                  <span className='block text-sm text-muted-foreground'>
                    Sipariş {order.number}, {order.itemCount} parça,{' '}
                    {formatDate(order.createdAt)}
                  </span>
                </span>
                <OrderStatus status={order.status} />
              </Link>
            </li>
          ))}
        </ul>
      )}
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
          {query.isFetchingNextPage ? 'Yükleniyor…' : 'Daha eskileri göster'}
        </Button>
      )}
    </section>
  )
}
