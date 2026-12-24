import { useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { formatNumber, parseNumber } from '@/lib/format'
import { assigneesQuery } from '@/lib/queries'
import { type WorkOrder } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import {
  FormActions,
  SelectField,
  TextAreaField,
  TextField,
} from '@/components/field'
import { NumberField } from '@/components/number-field'

export type WorkOrderValues = {
  complaint: string
  diagnosis: string | null
  odometerKm: number | null
  estimatedDeliveryOn: string | null
  assignedUserId: string | null
}

/** Uyarı çıkınca altındaki düğme telefonda alt menünün arkasında kalmasın. */
function scrollToCenter(element: HTMLElement | null) {
  element?.scrollIntoView({ block: 'center' })
}

/** Hem yeni iş emri açarken hem de bilgileri düzeltirken kullanılır. */
export function WorkOrderForm({
  initial,
  previousOdometerKm,
  focusDiagnosis = false,
  submitLabel,
  pending,
  error,
  onSubmit,
  onCancel,
}: {
  initial?: WorkOrder
  /** Aracın bundan önceki son kilometresi. */
  previousOdometerKm: number | null
  focusDiagnosis?: boolean
  submitLabel: string
  pending: boolean
  error: Error | null
  onSubmit: (values: WorkOrderValues) => void
  onCancel: () => void
}) {
  const [complaint, setComplaint] = useState(initial?.complaint ?? '')
  const [diagnosis, setDiagnosis] = useState(initial?.diagnosis ?? '')
  const [odometer, setOdometer] = useState(
    initial?.odometerKm == null ? '' : formatNumber(initial.odometerKm)
  )
  const [estimatedDeliveryOn, setEstimatedDeliveryOn] = useState(
    initial?.estimatedDeliveryOn ?? ''
  )
  const [assignedUserId, setAssignedUserId] = useState(
    initial?.assignedUserId ?? ''
  )
  // Uyarı gösterilen kilometre. Kullanıcı aynı sayıyla ikinci kez kaydederse onaylamış sayılır.
  const [warnedKm, setWarnedKm] = useState<number | null>(null)
  const [showErrors, setShowErrors] = useState(false)
  const { data: assignees = [] } = useQuery(assigneesQuery)

  const odometerKm = odometer.trim() === '' ? null : parseNumber(odometer, 0)
  const odometerInvalid =
    odometer.trim() !== '' && (odometerKm === null || odometerKm > 9_999_999)
  // Engellenmez: önceki kayıt yanlış olabilir veya gösterge değişmiş olabilir.
  const odometerIsLow =
    odometerKm !== null &&
    previousOdometerKm !== null &&
    odometerKm < previousOdometerKm &&
    odometerKm !== initial?.odometerKm
  const showWarning = odometerIsLow && warnedKm === odometerKm
  // İşi yapan kişi sonradan ayrılmışsa listede olmaz, yine de seçili görünmeli.
  const missingAssignee =
    initial?.assignedUserId &&
    !assignees.some((user) => user.id === initial.assignedUserId)

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!complaint.trim() || odometerInvalid) return
    if (odometerIsLow && !showWarning) return setWarnedKm(odometerKm)
    onSubmit({
      complaint,
      diagnosis: diagnosis.trim() || null,
      odometerKm,
      estimatedDeliveryOn: estimatedDeliveryOn || null,
      assignedUserId: assignedUserId || null,
    })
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
        autoFocus={!focusDiagnosis}
      />
      {showErrors && !complaint.trim() && (
        <ErrorMessage>Yapılacak işi yaz.</ErrorMessage>
      )}
      {/* Araç daha yeni gelirken tespit olmaz, bu yüzden yalnızca düzeltirken sorulur. */}
      {initial && (
        <TextAreaField
          label='Arıza tespiti (isteğe bağlı)'
          placeholder='Örnek: ön balata bitmiş, disk çizik'
          value={diagnosis}
          onChange={(e) => setDiagnosis(e.target.value)}
          maxLength={1000}
          autoFocus={focusDiagnosis}
        />
      )}
      <div className='grid gap-5 sm:grid-cols-2'>
        <NumberField
          label='Kilometre (isteğe bağlı)'
          suffix='km'
          grouped
          value={odometer}
          onChange={setOdometer}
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
        <TextField
          label='Tahmini teslim tarihi (isteğe bağlı)'
          type='date'
          value={estimatedDeliveryOn}
          onChange={(e) => setEstimatedDeliveryOn(e.target.value)}
        />
      </div>
      {showWarning && (
        <p
          ref={scrollToCenter}
          role='alert'
          className='rounded-lg border border-in-progress/40 bg-in-progress/10 p-3'
        >
          Bu aracın önceki kaydında {formatNumber(previousOdometerKm!)} km
          yazıyor, sen {formatNumber(odometerKm!)} km yazdın. Doğruysa yine de
          kaydedebilirsin.
        </p>
      )}
      {error && <ErrorMessage>{error.message}</ErrorMessage>}
      <FormActions
        submitLabel={showWarning ? 'Yine de kaydet' : submitLabel}
        pending={pending}
        onCancel={onCancel}
      />
    </form>
  )
}
