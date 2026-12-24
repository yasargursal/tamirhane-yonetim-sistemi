import { useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft } from 'lucide-react'
import { ApiError } from '@/lib/api'
import { formatDate, formatMoney, formatMoneyChange } from '@/lib/format'
import { accountQuery, meQuery } from '@/lib/queries'
import { type Account, type AccountTransaction } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { PhoneButton } from '@/components/phone-button'
import {
  CancelPaymentForm,
  CorrectionForm,
  PaymentForm,
} from '@/features/accounts/account-forms'
import { customerAccount } from '@/features/accounts/account-target'
import { paymentMethods } from '@/features/accounts/payment-methods'

export const Route = createFileRoute('/_authenticated/accounts/$customerId')({
  component: AccountPage,
})

function AccountPage() {
  const { customerId } = Route.useParams()
  const { data: account, error, refetch } = useQuery(accountQuery(customerId))

  return (
    <div className='space-y-6'>
      <Link
        to='/accounts'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Bütün borçlar
      </Link>
      {account ? (
        <AccountDetail key={account.customerId} account={account} />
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

function AccountDetail({ account }: { account: Account }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const [form, setForm] = useState<'payment' | 'correction' | null>(null)
  const [cancellingId, setCancellingId] = useState<string | null>(null)
  const close = () => setForm(null)
  const hasDebt = account.balance > 0
  const target = customerAccount(account.customerId)

  return (
    <>
      <header className='flex flex-wrap items-center justify-between gap-3'>
        <h1 className='min-w-0 text-2xl font-semibold tracking-tight break-words'>
          {account.fullName}
        </h1>
        {account.phone && <PhoneButton phone={account.phone} />}
      </header>
      <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
        <p className='text-sm text-muted-foreground'>
          {account.balance < 0 ? 'Dükkanın müşteriye borcu' : 'Güncel borç'}
        </p>
        <p className='text-3xl font-bold tabular-nums'>
          {formatMoney(Math.abs(account.balance))}
        </p>
      </div>
      {form === 'payment' && hasDebt && (
        <PaymentForm
          target={target}
          balance={account.balance}
          onClose={close}
        />
      )}
      {form === 'correction' && (
        <CorrectionForm target={target} onClose={close} />
      )}
      {form !== 'correction' && !(form === 'payment' && hasDebt) && (
        <div className='flex flex-wrap gap-3'>
          {hasDebt && (
            <Button
              className='h-12 grow text-base sm:grow-0 sm:px-8'
              onClick={() => setForm('payment')}
            >
              Ödeme al
            </Button>
          )}
          {me.role === 'owner' && (
            <Button
              variant='outline'
              className='h-12 grow bg-card text-base sm:grow-0'
              onClick={() => setForm('correction')}
            >
              Hesabı düzelt
            </Button>
          )}
        </div>
      )}
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>Hesap hareketleri</h2>
        {account.transactions.length === 0 ? (
          <p className='text-muted-foreground'>Henüz hareket yok.</p>
        ) : (
          <ul className='divide-y rounded-xl border bg-card px-4 shadow-xs'>
            {account.transactions.map((transaction) => (
              <li key={transaction.id} className='py-3'>
                <div className='flex items-start justify-between gap-3'>
                  <span className='min-w-0'>
                    <span className='block font-medium'>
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
                {me.role === 'owner' &&
                  transaction.type === 'payment' &&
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
                      İptal et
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
  paymentMethod,
  workOrderNumber,
}: AccountTransaction): string {
  switch (type) {
    case 'charge':
      return `İş emri ${workOrderNumber}`
    case 'payment': {
      const method = paymentMethods.find((m) => m.value === paymentMethod)
      return method ? `Ödeme, ${method.label.toLowerCase()}` : 'Ödeme'
    }
    case 'cancellation':
      return 'Ödeme iptali'
    case 'correction':
      return 'Düzeltme'
  }
}
