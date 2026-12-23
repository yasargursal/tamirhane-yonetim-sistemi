import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { History } from 'lucide-react'
import { formatDateTime } from '@/lib/format'
import { statusHistoryQuery } from '@/lib/queries'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { StatusBadge } from '@/components/status-badge'

/** Her gün bakılan bir bilgi değil, bu yüzden istenince açılır ve o zaman yüklenir. */
export function StatusHistory({ orderId }: { orderId: string }) {
  const [open, setOpen] = useState(false)

  return (
    <section className='space-y-3'>
      <Button
        variant='outline'
        className='h-11 bg-card'
        aria-expanded={open}
        onClick={() => setOpen(!open)}
      >
        <History />
        {open ? 'Durum geçmişini gizle' : 'Durum geçmişini göster'}
      </Button>
      {open && <Changes orderId={orderId} />}
    </section>
  )
}

function Changes({ orderId }: { orderId: string }) {
  const { data, error, refetch } = useQuery(statusHistoryQuery(orderId))

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!data) return <Skeleton className='h-24 w-full' />
  if (data.length === 0)
    return (
      <p className='text-muted-foreground'>
        Bu iş emri, geçmiş tutulmaya başlamadan önce açılmış.
      </p>
    )

  return (
    <ul className='divide-y rounded-xl border bg-card px-4 shadow-xs'>
      {data.map((change) => (
        <li
          key={change.id}
          className='flex flex-wrap items-center justify-between gap-x-4 gap-y-1 py-3'
        >
          <StatusBadge status={change.newStatus} />
          <span className='text-sm text-muted-foreground'>
            {formatDateTime(change.createdAt)}, {change.userName}
          </span>
        </li>
      ))}
    </ul>
  )
}
