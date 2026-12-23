import { Phone } from 'lucide-react'
import { Button } from '@/components/ui/button'

/** Telefonda basınca arama ekranını açar. */
export function PhoneButton({ phone }: { phone: string }) {
  return (
    <Button asChild variant='outline' className='h-11 bg-card text-base'>
      <a href={`tel:${phone.replace(/\s/g, '')}`}>
        <Phone />
        {phone}
      </a>
    </Button>
  )
}
