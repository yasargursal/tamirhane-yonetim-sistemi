import { CircleCheck } from 'lucide-react'
import { Toaster as Sonner, type ToasterProps } from 'sonner'

export function Toaster(props: ToasterProps) {
  return (
    <Sonner
      theme='light' // renkler aşağıda bizim değişkenlerimizden gelir, koyu temaya da uyar
      position='top-center'
      containerAriaLabel='Bildirimler'
      duration={2500}
      icons={{ success: <CircleCheck className='size-5 text-ready' /> }}
      // Bildirim kısa süreliğine üst menünün önüne gelir, altındaki düğmelere basmayı engellemesin.
      toastOptions={{ className: 'pointer-events-none! text-base!' }}
      style={
        {
          '--normal-bg': 'var(--popover)',
          '--normal-text': 'var(--popover-foreground)',
          '--normal-border': 'var(--border)',
          fontFamily: 'inherit',
        } as React.CSSProperties
      }
      {...props}
    />
  )
}
