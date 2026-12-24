import { MessageCircle } from 'lucide-react'
import { cn } from '@/lib/utils'
import { whatsappLink, whatsappNumber } from '@/lib/whatsapp'
import { Button } from '@/components/ui/button'

/**
 * WhatsApp'ı hazır mesajla açar, göndere kullanıcı basar. Uygulama mesajın
 * gönderilip gönderilmediğini bilemez.
 */
export function WhatsAppButton({
  phone,
  message,
  className,
}: {
  phone: string | null
  message: string
  className?: string
}) {
  const number = phone && whatsappNumber(phone)

  if (!number)
    return (
      <p className='text-sm text-muted-foreground'>
        {phone
          ? 'WhatsApp ile haber vermek için müşterinin cep telefonu gerekli. Kayıtlı numara cep telefonu değil veya eksik.'
          : 'Müşterinin telefonu kayıtlı değil, WhatsApp ile haber verilemez.'}
      </p>
    )

  return (
    <Button
      asChild
      variant='outline'
      className={cn('h-12 bg-card text-base', className)}
    >
      <a
        href={whatsappLink(number, message)}
        target='_blank'
        rel='noopener noreferrer'
      >
        <MessageCircle />
        WhatsApp ile haber ver
      </a>
    </Button>
  )
}
