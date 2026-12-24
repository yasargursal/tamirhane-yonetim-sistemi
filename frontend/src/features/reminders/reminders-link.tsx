import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { BellRing, ChevronRight } from 'lucide-react'
import { serviceRemindersQuery } from '@/lib/queries'
import { needsNotice } from './needs-notice'

/** Yalnızca telefonda: alt menüde yer olmadığı için bakım listesine buradan ulaşılır. */
export function RemindersLink() {
  // Hata olursa sayı yazılmaz, asıl hata listenin kendisinde gösterilir.
  const { data } = useQuery(serviceRemindersQuery)
  const count = data?.filter(needsNotice).length

  return (
    <Link
      to='/reminders'
      className='flex min-h-14 items-center gap-3 rounded-xl border bg-card p-4 shadow-xs outline-none hover:bg-accent/60 focus-visible:ring-[3px] focus-visible:ring-ring/50 md:hidden'
    >
      <BellRing className='size-5 shrink-0 text-primary' />
      <span className='flex-1 font-medium'>
        {count === undefined
          ? 'Bakım hatırlatma'
          : count > 0
            ? `Bakımı yaklaşan ${count} araç var`
            : 'Bakımı yaklaşan araç yok'}
      </span>
      <ChevronRight className='size-4 text-muted-foreground' />
    </Link>
  )
}
