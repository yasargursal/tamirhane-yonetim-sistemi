import { type WorkOrderStatus } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Badge } from '@/components/ui/badge'

const statuses: Record<WorkOrderStatus, { label: string; className: string }> =
  {
    waiting: { label: 'Bekliyor', className: 'border-waiting text-waiting' },
    in_progress: {
      label: 'Yapılıyor',
      className: 'border-in-progress text-in-progress',
    },
    ready: { label: 'Hazır', className: 'border-ready text-ready' },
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
    <Badge variant='outline' className={cn('shrink-0', className)}>
      {label}
    </Badge>
  )
}
