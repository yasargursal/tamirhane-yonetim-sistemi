import { useSuspenseQuery } from '@tanstack/react-query'
import { meQuery } from '@/lib/queries'
import { type WorkOrder } from '@/lib/types'
import { readyMessage } from '@/lib/whatsapp'
import { WhatsAppButton } from '@/components/whatsapp-button'

/** "Aracınız hazır" mesajı. Gönderildiği bilinemediği için kaydı tutulmaz. */
export function NotifyCustomer({ order }: { order: WorkOrder }) {
  const { data: me } = useSuspenseQuery(meQuery)
  return (
    <WhatsAppButton
      phone={order.customerPhone}
      message={readyMessage(order, me)}
      className='w-full'
    />
  )
}
