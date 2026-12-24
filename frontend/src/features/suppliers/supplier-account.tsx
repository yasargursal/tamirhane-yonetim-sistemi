import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { formatDate, formatMoney, formatMoneyChange } from '@/lib/format'
import { supplierAccountQuery } from '@/lib/queries'
import { type SupplierTransaction } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import {
  CancelPaymentForm,
  CorrectionForm,
  PaymentForm,
} from '@/features/accounts/account-forms'
import { supplierAccount } from '@/features/accounts/account-target'
import { paymentMethods } from '@/features/accounts/payment-methods'

/** Dükkanın tedarikçiye borcu. Yalnızca patrona gösterilir, API de başkasına vermez. */
export function SupplierAccountSection({ id }: { id: string }) {
  const { data: account, error, refetch } = useQuery(supplierAccountQuery(id))
  const [form, setForm] = useState<'payment' | 'correction' | null>(null)
  const [cancellingId, setCancellingId] = useState<string | null>(null)
  const target = supplierAccount(id)
  const close = () => setForm(null)

  if (!account)
    return error ? (
      <LoadError error={error} onRetry={refetch} />
    ) : (
      <Skeleton className='h-40 w-full' />
    )
  const { balance, transactions } = account
  const paying = form === 'payment' && balance > 0

  return (
    <>
      <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
        <p className='text-sm text-muted-foreground'>
          {balance < 0
            ? 'Tedarikçinin dükkana borcu'
            : 'Dükkanın tedarikçiye borcu'}
        </p>
        <p className='text-3xl font-bold tabular-nums'>
          {formatMoney(Math.abs(balance))}
        </p>
      </div>
      {paying && (
        <PaymentForm target={target} balance={balance} onClose={close} />
      )}
      {form === 'correction' && (
        <CorrectionForm target={target} onClose={close} />
      )}
      {form !== 'correction' && !paying && (
        <div className='flex flex-wrap gap-3'>
          {balance > 0 && (
            <Button
              className='h-12 grow text-base sm:grow-0 sm:px-8'
              onClick={() => setForm('payment')}
            >
              {target.payLabel}
            </Button>
          )}
          <Button
            variant='outline'
            className='h-12 grow bg-card text-base sm:grow-0'
            onClick={() => setForm('correction')}
          >
            Hesabı düzelt
          </Button>
        </div>
      )}
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>Hesap hareketleri</h2>
        {transactions.length === 0 ? (
          <p className='text-muted-foreground'>Henüz hareket yok.</p>
        ) : (
          <ul className='divide-y rounded-xl border bg-card px-4 shadow-xs'>
            {transactions.map((transaction) => (
              <li key={transaction.id} className='py-3'>
                <div className='flex items-start justify-between gap-3'>
                  <span className='min-w-0'>
                    <span className='block font-medium break-words'>
                      {describe(transaction)}
                      {transaction.isCancelled && ' (iptal edildi)'}
                    </span>
                    {transaction.note && (
                      <span className='block break-words'>
                        {transaction.note}
                      </span>
                    )}
                    <span className='block text-sm text-muted-foreground'>
                      {formatDate(transaction.createdAt)},{' '}
                      {transaction.userName}
                    </span>
                  </span>
                  <span
                    className={cn(
                      'shrink-0 font-semibold tabular-nums',
                      transaction.isCancelled &&
                        'text-muted-foreground line-through'
                    )}
                  >
                    {formatMoneyChange(transaction.amount)}
                  </span>
                </div>
                {transaction.type === 'payment' &&
                  !transaction.isCancelled &&
                  (cancellingId === transaction.id ? (
                    <CancelPaymentForm
                      target={target}
                      payment={transaction}
                      onClose={() => setCancellingId(null)}
                    />
                  ) : (
                    <Button
                      variant='outline'
                      className='mt-2 h-11 bg-card'
                      onClick={() => setCancellingId(transaction.id)}
                    >
                      Ödemeyi geri al
                    </Button>
                  ))}
              </li>
            ))}
          </ul>
        )}
      </section>
    </>
  )
}

function describe({
  type,
  partName,
  paymentMethod,
}: SupplierTransaction): string {
  switch (type) {
    case 'purchase':
      return `Alım, ${partName}`
    case 'payment': {
      const method = paymentMethods.find((m) => m.value === paymentMethod)
      return method ? `Ödeme, ${method.label.toLowerCase()}` : 'Ödeme'
    }
    case 'cancellation':
      // Alım iptaliyle geri alınanda parça adı dolu gelir.
      return partName ? `Alım iptali, ${partName}` : 'Ödeme iptali'
    case 'correction':
      return 'Düzeltme'
  }
}
