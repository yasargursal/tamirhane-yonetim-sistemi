import { useSuspenseQuery } from '@tanstack/react-query'
import { MessageCircle } from 'lucide-react'
import { meQuery } from '@/lib/queries'
import { type WorkOrder } from '@/lib/types'
import { readyMessage, whatsappLink, whatsappNumber } from '@/lib/whatsapp'
import { Button } from '@/components/ui/button'

/**
 * WhatsApp'ı hazır mesajla açar, göndere kullanıcı basar. Uygulama mesajın gönderilip
 * gönderilmediğini bilemez, bu yüzden "haber verildi" diye bir kayıt tutulmaz.
 */
export function NotifyCustomer({ order }: { order: WorkOrder }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const number = order.customerPhone && whatsappNumber(order.customerPhone)

  if (!number)
    return (
      <p className='text-sm text-muted-foreground'>
        {order.customerPhone
          ? 'WhatsApp ile haber vermek için müşterinin cep telefonu gerekli. Kayıtlı numara cep telefonu değil veya eksik.'
          : 'Müşterinin telefonu kayıtlı değil, WhatsApp ile haber verilemez.'}
      </p>
    )

  return (
    <Button asChild variant='outline' className='h-12 w-full bg-card text-base'>
      <a
        href={whatsappLink(number, readyMessage(order, me))}
        target='_blank'
        rel='noopener noreferrer'
      >
        <MessageCircle />
        WhatsApp ile haber ver
      </a>
    </Button>
  )
}
