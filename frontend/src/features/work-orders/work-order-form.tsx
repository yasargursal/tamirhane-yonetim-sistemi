import { useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { parseNumber } from '@/lib/format'
import { assigneesQuery } from '@/lib/queries'
import { type WorkOrder } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import {
  FormActions,
  SelectField,
  TextAreaField,
  TextField,
} from '@/components/field'

export type WorkOrderValues = {
  complaint: string
  odometerKm: number | null
  assignedUserId: string | null
}

/** Hem yeni iş emri açarken hem de bilgileri düzeltirken kullanılır. */
export function WorkOrderForm({
  initial,
  submitLabel,
  pending,
  error,
  onSubmit,
  onCancel,
}: {
  initial?: WorkOrder
  submitLabel: string
  pending: boolean
  error: Error | null
  onSubmit: (values: WorkOrderValues) => void
  onCancel: () => void
}) {
  const [complaint, setComplaint] = useState(initial?.complaint ?? '')
  const [odometer, setOdometer] = useState(
    initial?.odometerKm?.toString() ?? ''
  )
  const [assignedUserId, setAssignedUserId] = useState(
    initial?.assignedUserId ?? ''
  )
  const [showErrors, setShowErrors] = useState(false)
  const { data: assignees = [] } = useQuery(assigneesQuery)

  const odometerKm = odometer.trim() === '' ? null : parseNumber(odometer, 0)
  const odometerInvalid =
    odometer.trim() !== '' && (odometerKm === null || odometerKm > 9_999_999)
  // İşi yapan kişi sonradan ayrılmışsa listede olmaz, yine de seçili görünmeli.
  const missingAssignee =
    initial?.assignedUserId &&
    !assignees.some((user) => user.id === initial.assignedUserId)

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!complaint.trim() || odometerInvalid) return
    onSubmit({ complaint, odometerKm, assignedUserId: assignedUserId || null })
  }

  return (
    <form
      onSubmit={submit}
      noValidate
      className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'
    >
      <TextAreaField
        label='Müşterinin şikayeti veya yapılacak iş'
        value={complaint}
        onChange={(e) => setComplaint(e.target.value)}
        maxLength={1000}
        autoFocus
      />
      {showErrors && !complaint.trim() && (
        <ErrorMessage>Yapılacak işi yaz.</ErrorMessage>
      )}
      <div className='grid gap-5 sm:grid-cols-2'>
        <TextField
          label='Kilometre (isteğe bağlı)'
          inputMode='numeric'
          value={odometer}
          onChange={(e) => setOdometer(e.target.value)}
          error={showErrors && odometerInvalid && 'Kilometreyi rakamla yaz.'}
        />
        <SelectField
          label='İşi yapacak kişi'
          value={assignedUserId}
          onChange={(e) => setAssignedUserId(e.target.value)}
        >
          <option value=''>Henüz belli değil</option>
          {missingAssignee && (
            <option value={initial.assignedUserId!}>
              {initial.assignedUserName}
            </option>
          )}
          {assignees.map((user) => (
            <option key={user.id} value={user.id}>
              {user.fullName}
            </option>
          ))}
        </SelectField>
      </div>
      {error && <ErrorMessage>{error.message}</ErrorMessage>}
      <FormActions
        submitLabel={submitLabel}
        pending={pending}
        onCancel={onCancel}
      />
    </form>
  )
}
