import { type PurchaseOrderStatus } from '@/lib/types'
import { cn } from '@/lib/utils'

const statuses: Record<
  PurchaseOrderStatus,
  { label: string; className: string }
> = {
  open: {
    label: 'Bekleniyor',
    className: 'bg-in-progress/12 text-in-progress',
  },
  received: { label: 'Teslim alındı', className: 'bg-ready/12 text-ready' },
  cancelled: { label: 'İptal', className: 'bg-muted text-muted-foreground' },
}

export function OrderStatus({ status }: { status: PurchaseOrderStatus }) {
  const { label, className } = statuses[status]
  return (
    <span
      className={cn(
        'shrink-0 rounded-full px-2.5 py-1 text-sm font-medium',
        className
      )}
    >
      {label}
    </span>
  )
}
