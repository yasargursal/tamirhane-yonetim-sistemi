import { type WorkOrderStatus } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Badge } from '@/components/ui/badge'

const statuses: Record<WorkOrderStatus, { label: string; className: string }> =
  {
    waiting: { label: 'Bekliyor', className: 'bg-waiting/12 text-waiting' },
    in_progress: {
      label: 'Yapılıyor',
      className: 'bg-in-progress/15 text-in-progress',
    },
    ready: { label: 'Hazır', className: 'bg-ready/15 text-ready' },
    delivered: {
      label: 'Teslim edildi',
      className: 'border-transparent bg-muted text-muted-foreground',
    },
    cancelled: {
      label: 'İptal',
      className:
        'border-transparent bg-muted text-muted-foreground line-through',
    },
  }

export function StatusBadge({ status }: { status: WorkOrderStatus }) {
  const { label, className } = statuses[status]
  return (
    <Badge
      variant='outline'
      className={cn(
        'shrink-0 gap-1.5 rounded-full border-transparent px-2.5 py-1 text-xs font-semibold',
        className
      )}
    >
      <span aria-hidden className='size-1.5 rounded-full bg-current' />
      {label}
    </Badge>
  )
}
