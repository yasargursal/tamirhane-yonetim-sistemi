import { useState, type FormEvent } from 'react'
import { Link } from '@tanstack/react-router'
import { today } from '@/lib/format'
import { type Appointment } from '@/lib/types'
import { cn } from '@/lib/utils'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, TextField } from '@/components/field'
import { PhoneButton } from '@/components/phone-button'
import { Plate } from '@/components/plate'
import { AppointmentForm } from './appointment-form'
import { ArrivedButton } from './arrived-button'
import { useChangeAppointment } from './use-change-appointment'

/** Bir günün randevuları, saat sırasıyla. */
export function AppointmentList({
  appointments,
  onMoved,
}: {
  appointments: Appointment[]
  /** Randevu başka güne alınınca o güne geçmek için. */
  onMoved: (day: string) => void
}) {
  return (
    <ul className='divide-y rounded-xl border bg-card shadow-xs'>
      {appointments.map((appointment) => (
        <AppointmentRow
          key={appointment.id}
          appointment={appointment}
          onMoved={onMoved}
        />
      ))}
    </ul>
  )
}

function AppointmentRow({
  appointment,
  onMoved,
}: {
  appointment: Appointment
  onMoved: (day: string) => void
}) {
  const [form, setForm] = useState<'edit' | 'cancel' | null>(null)
  const close = () => setForm(null)
  const { status, brand, model } = appointment
  const expected = status === 'expected'

  return (
    <li className='space-y-3 p-4 lg:px-5'>
      <div className='flex items-start gap-4'>
        <span
          className={cn(
            'w-14 shrink-0 text-xl font-semibold tabular-nums',
            !expected && 'text-muted-foreground'
          )}
        >
          {appointment.scheduledTime.slice(0, 5)}
        </span>
        <div className='min-w-0 flex-1 space-y-1.5'>
          <div className='flex flex-wrap items-center justify-between gap-2'>
            <Link
              to='/vehicles/$plate'
              params={{ plate: appointment.plate }}
              className='-my-2 inline-flex h-11 items-center'
            >
              <Plate plate={appointment.plate} />
            </Link>
            <AppointmentBadge appointment={appointment} />
          </div>
          <p className='font-medium break-words whitespace-pre-line'>
            {appointment.complaint}
          </p>
          <p className='text-sm break-words text-muted-foreground'>
            {[
              appointment.customerName,
              [brand, model].filter(Boolean).join(' '),
            ]
              .filter(Boolean)
              .join(', ')}
          </p>
          {appointment.cancelReason && (
            <p className='text-sm break-words'>
              İptal nedeni: {appointment.cancelReason}
            </p>
          )}
        </div>
      </div>
      {appointment.workOrderId && (
        <Link
          to='/work-orders/$id'
          params={{ id: appointment.workOrderId }}
          className='inline-flex h-11 items-center font-medium text-primary underline underline-offset-4'
        >
          İş emrini gör
        </Link>
      )}
      {/* İleri tarihli randevuda çıkmaz, yanlışlıkla basılmasın. Araç erken geldiyse gün düzeltilir. */}
      {expected && form === null && appointment.scheduledOn <= today() && (
        <ArrivedButton appointment={appointment} />
      )}
      {expected && form === null && (
        <div className='flex flex-wrap gap-3'>
          {appointment.customerPhone && (
            <PhoneButton phone={appointment.customerPhone} />
          )}
          <Button
            variant='outline'
            className='h-11 bg-card'
            onClick={() => setForm('edit')}
          >
            Düzenle
          </Button>
          <Button
            variant='outline'
            className='h-11 bg-card'
            onClick={() => setForm('cancel')}
          >
            İptal et
          </Button>
        </div>
      )}
      {expected && form === 'edit' && (
        <AppointmentForm
          vehicleId={appointment.vehicleId}
          day={appointment.scheduledOn}
          initial={appointment}
          onDone={(saved) => {
            close()
            if (saved.scheduledOn !== appointment.scheduledOn)
              onMoved(saved.scheduledOn)
          }}
          onCancel={close}
        />
      )}
      {expected && form === 'cancel' && (
        <CancelForm appointment={appointment} onClose={close} />
      )}
    </li>
  )
}

function CancelForm({
  appointment,
  onClose,
}: {
  appointment: Appointment
  onClose: () => void
}) {
  const [reason, setReason] = useState('')
  const cancel = useChangeAppointment(
    `/${appointment.id}/cancellation`,
    'POST',
    onClose
  )

  function submit(event: FormEvent) {
    event.preventDefault()
    cancel.mutate({ reason: reason.trim() || null })
  }

  return (
    <form onSubmit={submit} noValidate className='space-y-4'>
      <TextField
        label='İptal nedeni (isteğe bağlı)'
        placeholder='Örnek: müşteri gelmedi'
        value={reason}
        onChange={(e) => setReason(e.target.value)}
        maxLength={500}
        autoFocus
      />
      {cancel.error && <ErrorMessage>{cancel.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Randevuyu iptal et'
        pending={cancel.isPending}
        onCancel={onClose}
      />
    </form>
  )
}

function AppointmentBadge({
  appointment: { status, scheduledOn },
}: {
  appointment: Appointment
}) {
  // Günü geçtiği halde "bekleniyor" kalan randevunun aracı gelmemiştir.
  const missed = status === 'expected' && scheduledOn < today()
  const label = missed
    ? 'Gelmedi'
    : { expected: 'Bekleniyor', arrived: 'Geldi', cancelled: 'İptal' }[status]
  return (
    <Badge
      variant='outline'
      className={cn(
        'shrink-0 rounded-full border-transparent px-2.5 py-1 text-xs font-semibold',
        missed && 'bg-in-progress/15 text-in-progress',
        status === 'expected' && !missed && 'bg-waiting/12 text-waiting',
        status === 'arrived' && 'bg-ready/15 text-ready',
        status === 'cancelled' && 'bg-muted text-muted-foreground line-through'
      )}
    >
      {label}
    </Badge>
  )
}
