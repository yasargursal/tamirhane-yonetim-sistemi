import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { ArrowLeft, CalendarPlus, Check, Undo2 } from 'lucide-react'
import { formatDate, formatNumber, today } from '@/lib/format'
import { meQuery, serviceRemindersQuery } from '@/lib/queries'
import { formatService, isKmReached } from '@/lib/service'
import { type ServiceReminder } from '@/lib/types'
import { serviceMessage } from '@/lib/whatsapp'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { Plate } from '@/components/plate'
import { WhatsAppButton } from '@/components/whatsapp-button'
import { needsNotice } from '@/features/reminders/needs-notice'
import { useChangeService } from '@/features/reminders/use-change-service'

export const Route = createFileRoute('/_authenticated/reminders')({
  component: RemindersPage,
})

function RemindersPage() {
  const { data, error, refetch } = useQuery(serviceRemindersQuery)
  const waiting = data?.filter(needsNotice) ?? []
  const handled = data?.filter((r) => !needsNotice(r)) ?? []

  return (
    <div className='space-y-6'>
      <Link
        to='/'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary md:hidden'
      >
        <ArrowLeft className='size-4' />
        Araçlar
      </Link>
      <div>
        <h1 className='text-2xl font-semibold tracking-tight'>
          Bakım hatırlatma
        </h1>
        <p className='text-muted-foreground'>
          Bakımına en fazla 30 gün kalan veya kilometresi dolan araçlar. Sonraki
          bakım, aracı teslim ederken veya araç sayfasında yazılır.
        </p>
      </div>
      {error && !data ? (
        <LoadError error={error} onRetry={refetch} />
      ) : !data ? (
        <Skeleton className='h-40 w-full' />
      ) : (
        <>
          <section className='space-y-3'>
            <h2 className='text-lg font-semibold'>Haber verilecekler</h2>
            {waiting.length === 0 ? (
              <p className='text-muted-foreground'>Haber verilecek araç yok.</p>
            ) : (
              <List reminders={waiting} />
            )}
          </section>
          {handled.length > 0 && (
            <section className='space-y-3'>
              <h2 className='text-lg font-semibold'>
                Haber verilenler ve randevusu olanlar
              </h2>
              <List reminders={handled} />
            </section>
          )}
        </>
      )}
    </div>
  )
}

const List = ({ reminders }: { reminders: ServiceReminder[] }) => (
  <ul className='grid gap-3 lg:grid-cols-2'>
    {reminders.map((reminder) => (
      <Reminder key={reminder.vehicleId} reminder={reminder} />
    ))}
  </ul>
)

function Reminder({ reminder }: { reminder: ServiceReminder }) {
  const { data: me } = useSuspenseQuery(meQuery)
  const mark = useChangeService(reminder.vehicleId, 'service-reminder')
  const vehicleName = [reminder.brand, reminder.model].filter(Boolean).join(' ')
  const warning =
    reminder.nextServiceOn < today()
      ? 'Bakım günü geçti'
      : reminder.nextServiceOn === today()
        ? 'Bakım günü bugün'
        : isKmReached(reminder, reminder.lastOdometerKm) &&
          `Son gelişinde ${formatNumber(reminder.lastOdometerKm!)} km'deydi, kilometresi doldu`

  return (
    <li className='space-y-3 rounded-xl border bg-card p-4 shadow-xs'>
      <div className='flex items-start justify-between gap-3'>
        <div className='min-w-0'>
          <p className='font-semibold break-words'>{reminder.customerName}</p>
          {vehicleName && (
            <p className='text-sm text-muted-foreground'>{vehicleName}</p>
          )}
        </div>
        <Link
          to='/vehicles/$plate'
          params={{ plate: reminder.plate }}
          aria-label={`${reminder.plate} aracını aç`}
          className='-my-2 inline-flex h-11 shrink-0 items-center'
        >
          <Plate plate={reminder.plate} />
        </Link>
      </div>
      <div>
        <p>{formatService(reminder)}</p>
        {warning && (
          <p className='text-sm font-medium text-destructive'>{warning}</p>
        )}
        {reminder.remindedOn && (
          <p className='text-sm text-muted-foreground'>
            Haber verildi: {formatDate(reminder.remindedOn)}
          </p>
        )}
        {reminder.appointmentOn && (
          <p className='text-sm text-muted-foreground'>
            Randevusu var: {formatDate(reminder.appointmentOn)}
          </p>
        )}
      </div>
      {needsNotice(reminder) && (
        <WhatsAppButton
          phone={reminder.customerPhone}
          message={serviceMessage(reminder, me)}
          className='w-full'
        />
      )}
      <div className='flex flex-wrap gap-3'>
        {(reminder.remindedOn || !reminder.appointmentOn) && (
          <Button
            variant='outline'
            className='h-11 grow bg-card'
            disabled={mark.isPending}
            onClick={() => mark.mutate({ reminded: !reminder.remindedOn })}
          >
            {reminder.remindedOn ? <Undo2 /> : <Check />}
            {reminder.remindedOn ? 'Haberi geri al' : 'Haber verildi'}
          </Button>
        )}
        {!reminder.appointmentOn && (
          <Button asChild variant='outline' className='h-11 grow bg-card'>
            <Link
              to='/vehicles/$plate'
              params={{ plate: reminder.plate }}
              search={{ appointment: today() }}
            >
              <CalendarPlus />
              Randevu ver
            </Link>
          </Button>
        )}
      </div>
      {mark.error && <ErrorMessage>{mark.error.message}</ErrorMessage>}
    </li>
  )
}
