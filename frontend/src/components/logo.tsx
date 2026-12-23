import { Wrench } from 'lucide-react'
import { cn } from '@/lib/utils'

export function Logo({ className }: { className?: string }) {
  return (
    <span
      aria-hidden
      className={cn(
        'flex size-9 shrink-0 items-center justify-center rounded-lg bg-brand text-white',
        className
      )}
    >
      <Wrench className='size-[55%]' strokeWidth={2.25} />
    </span>
  )
}
