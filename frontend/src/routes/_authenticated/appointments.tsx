import { useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, createFileRoute, useNavigate } from '@tanstack/react-router'
import { ArrowLeft, ChevronLeft, ChevronRight, Plus } from 'lucide-react'
import {
  addDays,
  formatWeekday,
  isoDate,
  normalizePlate,
  today,
} from '@/lib/format'
import { appointmentsQuery } from '@/lib/queries'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { FormActions, TextField } from '@/components/field'
import { AppointmentList } from '@/features/appointments/appointment-list'

// Gün adreste durur: araca girip geri dönünce kaybolmaz. Boşsa bugündür.
export const Route = createFileRoute('/_authenticated/appointments')({
  component: AppointmentsPage,
  validateSearch: (search): { day?: string } => ({ day: isoDate(search.day) }),
})

function AppointmentsPage() {
  const { day = today() } = Route.useSearch()
  const navigate = Route.useNavigate()
  const [creating, setCreating] = useState(false)
  const {
    data: appointments,
    error,
    refetch,
  } = useQuery(appointmentsQuery(day))
  const goTo = (next: string) =>
    navigate({
      search: { day: next === today() ? undefined : next },
      replace: true,
    })

  return (
    <div className='space-y-6'>
      <Link
        to='/'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary md:hidden'
      >
        <ArrowLeft className='size-4' />
        Araçlar
      </Link>
      <div className='flex flex-wrap items-center justify-between gap-3'>
        <h1 className='text-2xl font-semibold tracking-tight'>Randevular</h1>
        {!creating && (
          <Button className='h-11' onClick={() => setCreating(true)}>
            <Plus />
            Yeni randevu
          </Button>
        )}
      </div>
      {creating && (
        <PlateForm
          // Geçmiş bir güne bakılırken açılan randevu bugünden başlar.
          day={day < today() ? today() : day}
          onCancel={() => setCreating(false)}
        />
      )}
      <div className='flex flex-wrap items-end justify-between gap-3'>
        <div className='flex w-full items-center justify-between gap-2 sm:w-auto'>
          <Button
            variant='outline'
            size='icon'
            className='size-11 bg-card'
            aria-label='Önceki gün'
            onClick={() => goTo(addDays(day, -1))}
          >
            <ChevronLeft />
          </Button>
          <h2
            className='text-center font-semibold sm:min-w-56'
            aria-live='polite'
          >
            {day === today() && 'Bugün, '}
            {formatWeekday(day)}
          </h2>
          <Button
            variant='outline'
            size='icon'
            className='size-11 bg-card'
            aria-label='Sonraki gün'
            onClick={() => goTo(addDays(day, 1))}
          >
            <ChevronRight />
          </Button>
        </div>
        <div className='flex w-full items-end gap-3 sm:w-auto'>
          <TextField
            label='Güne git'
            type='date'
            className='flex-1'
            value={day}
            onChange={(e) => e.target.value && goTo(e.target.value)}
          />
          {day !== today() && (
            <Button
              variant='outline'
              className='h-12 bg-card'
              onClick={() => goTo(today())}
            >
              Bugüne dön
            </Button>
          )}
        </div>
      </div>
      {appointments ? (
        appointments.length === 0 ? (
          <p className='text-muted-foreground'>Bu güne randevu yok.</p>
        ) : (
          <AppointmentList appointments={appointments} onMoved={goTo} />
        )
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-40 w-full' />
      )}
    </div>
  )
}

/** Randevu araca verilir. Plaka kayıtlı değilse araç sayfası önce müşteriyi ve aracı kaydettirir. */
function PlateForm({ day, onCancel }: { day: string; onCancel: () => void }) {
  const [value, setValue] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const navigate = useNavigate()
  const plate = normalizePlate(value)

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (plate)
      navigate({
        to: '/vehicles/$plate',
        params: { plate },
        search: { appointment: day },
      })
  }

  return (
    <form
      onSubmit={submit}
      noValidate
      className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'
    >
      <TextField
        label='Hangi araç gelecek?'
        placeholder='34 ABC 123'
        value={value}
        onChange={(e) => setValue(e.target.value)}
        maxLength={20}
        autoCapitalize='characters'
        autoFocus
        error={showErrors && !plate && 'Plakayı yaz.'}
      />
      <FormActions submitLabel='Devam' pending={false} onCancel={onCancel} />
    </form>
  )
}
