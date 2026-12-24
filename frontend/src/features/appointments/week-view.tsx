import { Link } from '@tanstack/react-router'
import { addDays, formatPlate, formatWeekday, today } from '@/lib/format'
import { type Appointment } from '@/lib/types'
import { cn } from '@/lib/utils'

/**
 * Haftaya genel bakış: geniş ekranda yan yana 7 gün, telefonda alt alta.
 * İşlemler günlük listede yapılır, bu yüzden her gün ve randevu o güne götürür. İptal edilenler gösterilmez.
 */
export function WeekView({
  monday,
  appointments,
}: {
  monday: string
  appointments: Appointment[]
}) {
  const days = Array.from({ length: 7 }, (_, i) => addDays(monday, i))
  return (
    <ol className='divide-y overflow-hidden rounded-xl border bg-card shadow-xs lg:grid lg:grid-cols-7 lg:divide-x lg:divide-y-0'>
      {days.map((day) => (
        <Day
          key={day}
          day={day}
          appointments={appointments.filter(
            (a) => a.scheduledOn === day && a.status !== 'cancelled'
          )}
        />
      ))}
    </ol>
  )
}

function Day({
  day,
  appointments,
}: {
  day: string
  appointments: Appointment[]
}) {
  const isToday = day === today()
  const search = { day: isToday ? undefined : day }
  return (
    <li className={cn('min-w-0 lg:min-h-64', isToday && 'bg-primary/5')}>
      <Link
        to='/appointments'
        search={search}
        className={cn(
          'flex min-h-11 items-center justify-between gap-2 px-4 py-2 font-medium outline-none hover:bg-accent/60 focus-visible:bg-accent lg:h-18 lg:border-b lg:px-2.5 lg:text-sm',
          isToday && 'text-primary'
        )}
      >
        <span>
          {formatWeekday(day)}
          {isToday && ', bugün'}
        </span>
        <span className='text-sm font-normal text-muted-foreground tabular-nums'>
          {appointments.length > 0 ? (
            <>
              {appointments.length}
              <span className='sr-only'> randevu</span>
            </>
          ) : (
            <span className='lg:sr-only'>Randevu yok</span>
          )}
        </span>
      </Link>
      {appointments.length > 0 && (
        <ul className='pb-2 lg:pt-1'>
          {appointments.map((appointment) => (
            <li key={appointment.id}>
              <Link
                to='/appointments'
                search={search}
                className='flex min-h-11 items-center gap-3 px-4 py-1.5 text-sm outline-none hover:bg-accent/60 focus-visible:bg-accent lg:block lg:px-2.5'
              >
                <span
                  className={cn(
                    'font-semibold tabular-nums',
                    appointment.status === 'arrived' && 'text-ready',
                    appointment.status === 'expected' &&
                      day < today() &&
                      'text-in-progress'
                  )}
                >
                  {appointment.scheduledTime.slice(0, 5)}
                  {/* Renk tek başına yetmez, durum yazıyla da belirtilir. */}
                  {appointment.status === 'arrived' && ' Geldi'}
                  {appointment.status === 'expected' &&
                    day < today() &&
                    ' Gelmedi'}
                </span>
                <span className='block shrink-0 font-medium tabular-nums'>
                  {formatPlate(appointment.plate)}
                </span>
                <span className='block min-w-0 truncate text-muted-foreground'>
                  {appointment.complaint}
                </span>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </li>
  )
}
