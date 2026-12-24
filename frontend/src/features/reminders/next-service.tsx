import { useState, type FormEvent } from 'react'
import { BellRing } from 'lucide-react'
import { formatDate } from '@/lib/format'
import { formatService, isServiceDue, type ServicePlan } from '@/lib/service'
import { type VehicleHistory } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { ConfirmAction } from '@/components/confirm-action'
import { ErrorMessage } from '@/components/error-message'
import { FormActions } from '@/components/field'
import { NextServiceFields } from './next-service-fields'
import { useChangeService } from './use-change-service'
import { useNextService } from './use-next-service'

type Vehicle = VehicleHistory['vehicle']

/** Araç sayfasındaki sonraki bakım bölümü. */
export function NextService({
  vehicle,
  lastOdometerKm,
}: {
  vehicle: Vehicle
  lastOdometerKm: number | null
}) {
  const [editing, setEditing] = useState(false)
  const plan: ServicePlan | null = vehicle.nextServiceOn
    ? {
        nextServiceOn: vehicle.nextServiceOn,
        nextServiceKm: vehicle.nextServiceKm,
      }
    : null

  if (editing)
    return (
      <EditPlan
        vehicleId={vehicle.id}
        plan={plan}
        lastOdometerKm={lastOdometerKm}
        onClose={() => setEditing(false)}
      />
    )

  if (!plan)
    return (
      <Button
        variant='outline'
        className='h-11 w-full bg-card sm:w-auto'
        onClick={() => setEditing(true)}
      >
        <BellRing />
        Bakım hatırlatması ekle
      </Button>
    )

  return (
    <section className='flex flex-wrap items-center justify-between gap-3 rounded-xl border bg-card p-4 shadow-xs'>
      <div className='min-w-0'>
        <h2 className='text-sm text-muted-foreground'>Sonraki bakım</h2>
        <p className='font-semibold'>{formatService(plan)}</p>
        {isServiceDue({ ...plan, lastOdometerKm }) && (
          <p className='text-sm font-medium text-destructive'>
            Bakım zamanı geldi
          </p>
        )}
        {vehicle.serviceRemindedOn && (
          <p className='text-sm text-muted-foreground'>
            Haber verildi: {formatDate(vehicle.serviceRemindedOn)}
          </p>
        )}
      </div>
      <Button
        variant='outline'
        className='h-11 bg-card'
        onClick={() => setEditing(true)}
      >
        Bakımı değiştir
      </Button>
    </section>
  )
}

function EditPlan({
  vehicleId,
  plan,
  lastOdometerKm,
  onClose,
}: {
  vehicleId: string
  plan: ServicePlan | null
  lastOdometerKm: number | null
  onClose: () => void
}) {
  const form = useNextService(plan ? 'date' : 'half', plan)
  const [showErrors, setShowErrors] = useState(false)
  const save = useChangeService(vehicleId, 'next-service', onClose)
  const remove = useChangeService(vehicleId, 'next-service', onClose)

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!form.error) save.mutate(form.body)
  }

  return (
    <section className='space-y-4 rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
      <h2 className='text-lg font-semibold'>Bakım hatırlatması</h2>
      <form onSubmit={submit} noValidate className='space-y-5'>
        <NextServiceFields
          form={form}
          plan={plan}
          odometerKm={lastOdometerKm}
          showErrors={showErrors}
        />
        {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
        <FormActions
          submitLabel='Kaydet'
          pending={save.isPending}
          onCancel={onClose}
        />
      </form>
      {plan && (
        <ConfirmAction
          label='Hatırlatmayı kaldır'
          question='Bu aracın bakım hatırlatması kaldırılsın mı? Araç bakım listesinde artık görünmez.'
          confirmLabel='Evet, kaldır'
          pending={remove.isPending}
          error={remove.error}
          onConfirm={() => remove.mutate({ date: null, km: null })}
        />
      )}
    </section>
  )
}
