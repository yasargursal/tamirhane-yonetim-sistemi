import { useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { formatPlate, today } from '@/lib/format'
import { appointmentsQuery } from '@/lib/queries'
import { type Appointment } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, TextAreaField, TextField } from '@/components/field'
import { useChangeAppointment } from './use-change-appointment'

/** initial verilirse var olan randevuyu düzeltir, yoksa araca yeni randevu verir. */
export function AppointmentForm({
  vehicleId,
  day: initialDay,
  initial,
  onDone,
  onCancel,
}: {
  vehicleId: string
  day: string
  initial?: Appointment
  onDone: (appointment: Appointment) => void
  onCancel: () => void
}) {
  const [day, setDay] = useState(initialDay)
  const [time, setTime] = useState(initial?.scheduledTime.slice(0, 5) ?? '')
  const [complaint, setComplaint] = useState(initial?.complaint ?? '')
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangeAppointment(
    initial ? `/${initial.id}` : '',
    initial ? 'PUT' : 'POST',
    onDone
  )
  const { data: sameDay = [] } = useQuery({
    ...appointmentsQuery(day),
    enabled: day !== '',
  })

  const dayError =
    day === ''
      ? 'Günü seç.'
      : day < today() && day !== initial?.scheduledOn
        ? 'Geçmiş bir güne randevu verilemez.'
        : false
  // Engellenmez: dükkanda aynı anda birden çok araca bakılabilir.
  const sameTime = sameDay.filter(
    (other) =>
      other.status === 'expected' &&
      other.id !== initial?.id &&
      other.scheduledTime.slice(0, 5) === time
  )

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (dayError || !time || !complaint.trim()) return
    save.mutate({
      ...(!initial && { vehicleId }),
      scheduledOn: day,
      scheduledTime: `${time}:00`,
      complaint,
    })
  }

  return (
    <form onSubmit={submit} noValidate className='space-y-5'>
      <div className='grid gap-5 sm:grid-cols-2'>
        <TextField
          label='Gün'
          type='date'
          min={today()}
          value={day}
          onChange={(e) => setDay(e.target.value)}
          error={showErrors && dayError}
        />
        <TextField
          label='Saat'
          type='time'
          value={time}
          onChange={(e) => setTime(e.target.value)}
          error={showErrors && !time && 'Saati seç.'}
        />
      </div>
      {sameTime.length > 0 && (
        <p
          role='status'
          className='rounded-lg border border-in-progress/40 bg-in-progress/10 p-3'
        >
          Bu saatte {sameTime.length} randevu daha var:{' '}
          {sameTime.map((other) => formatPlate(other.plate)).join(', ')}.
          Uygunsa yine de kaydedebilirsin.
        </p>
      )}
      <TextAreaField
        label='Müşterinin şikayeti veya yapılacak iş'
        value={complaint}
        onChange={(e) => setComplaint(e.target.value)}
        maxLength={1000}
      />
      {showErrors && !complaint.trim() && (
        <ErrorMessage>Yapılacak işi yaz.</ErrorMessage>
      )}
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel={initial ? 'Kaydet' : 'Randevuyu kaydet'}
        pending={save.isPending}
        onCancel={onCancel}
      />
    </form>
  )
}
