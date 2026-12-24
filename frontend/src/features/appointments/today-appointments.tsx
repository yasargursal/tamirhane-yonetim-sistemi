import { useQuery } from '@tanstack/react-query'
import { Link } from '@tanstack/react-router'
import { ChevronRight } from 'lucide-react'
import { today } from '@/lib/format'
import { appointmentsQuery } from '@/lib/queries'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { Plate } from '@/components/plate'

/** Yalnızca telefonda: alt menüde yer olmadığı için randevulara buradan ulaşılır. */
export function TodayAppointments() {
  return (
    <section className='space-y-3 md:hidden'>
      <div className='flex items-center justify-between gap-3'>
        <h2 className='text-lg font-semibold'>Bugün beklenenler</h2>
        <Link
          to='/appointments'
          className='inline-flex h-11 items-center gap-1 font-medium text-primary'
        >
          Randevular
          <ChevronRight className='size-4' />
        </Link>
      </div>
      <ExpectedToday />
    </section>
  )
}

function ExpectedToday() {
  const { data, error, refetch } = useQuery(appointmentsQuery(today()))

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!data) return <Skeleton className='h-16 w-full' />
  const expected = data.filter((a) => a.status === 'expected')
  if (expected.length === 0)
    return <p className='text-muted-foreground'>Bugün beklenen araç yok.</p>
  return (
    <ul className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs'>
      {expected.map((appointment) => (
        <li key={appointment.id}>
          <Link
            to='/appointments'
            className='flex min-h-16 items-center gap-3 p-4 outline-none hover:bg-accent/60 focus-visible:bg-accent'
          >
            <span className='shrink-0 font-semibold tabular-nums'>
              {appointment.scheduledTime.slice(0, 5)}
            </span>
            <Plate plate={appointment.plate} />
            <span className='min-w-0 flex-1 truncate text-sm text-muted-foreground'>
              {appointment.complaint}
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
