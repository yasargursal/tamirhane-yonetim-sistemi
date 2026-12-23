import { formatPlate } from '@/lib/format'
import { cn } from '@/lib/utils'

/** Plakanın sol kenarındaki mavi TR şeridi. */
export function PlateBand({ className }: { className?: string }) {
  return (
    <span
      aria-hidden
      className={cn(
        'flex shrink-0 items-end justify-center self-stretch bg-[#1d4fc4] font-semibold text-white',
        className
      )}
    >
      TR
    </span>
  )
}

/** Gerçek plaka gibi: koyu temada da beyaz kalır. */
export function Plate({
  plate,
  size = 'sm',
}: {
  plate: string
  size?: 'sm' | 'lg'
}) {
  const large = size === 'lg'
  return (
    <span
      className={cn(
        'inline-flex items-center overflow-hidden rounded-md border-[#1b2430] bg-white font-bold whitespace-nowrap text-[#1b2430] tabular-nums',
        large ? 'h-14 border-2 text-3xl' : 'h-7 border text-sm'
      )}
    >
      <PlateBand
        className={large ? 'w-7 pb-1 text-xs' : 'w-4 pb-0.5 text-[8px]'}
      />
      <span className={large ? 'px-3' : 'px-2'}>{formatPlate(plate)}</span>
    </span>
  )
}
