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
  label = 'WhatsApp ile haber ver',
  recipient = 'Müşterinin',
}: {
  phone: string | null
  message: string
  className?: string
  label?: string
  /** Numara eksikse gösterilen açıklama için: kimin telefonu */
  recipient?: string
}) {
  const number = phone && whatsappNumber(phone)

  if (!number)
    return (
      <p className='text-sm text-muted-foreground'>
        {phone
          ? `WhatsApp ile haber vermek için ${recipient.toLocaleLowerCase('tr')} cep telefonu gerekli. Kayıtlı numara cep telefonu değil veya eksik.`
          : `${recipient} telefonu kayıtlı değil, WhatsApp ile haber verilemez.`}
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
        {label}
      </a>
    </Button>
  )
}
