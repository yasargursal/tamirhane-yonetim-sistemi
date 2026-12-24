import { formatDate, formatNumber, today } from '@/lib/format'
import { formatService, isKmReached, type ServicePlan } from '@/lib/service'
import { ChoiceField, TextField } from '@/components/field'
import { NumberField } from '@/components/number-field'
import { type useNextService, type When } from './use-next-service'

export function NextServiceFields({
  form,
  plan,
  odometerKm,
  keepLabel,
  showErrors,
}: {
  form: ReturnType<typeof useNextService>
  plan: ServicePlan | null
  odometerKm: number | null
  /** Verilmezse "değiştirme" seçeneği çıkmaz. */
  keepLabel?: string
  showErrors: boolean
}) {
  const { when, date, km } = form
  const reached =
    when !== 'keep' &&
    isKmReached({ nextServiceOn: date, nextServiceKm: km }, odometerKm)

  return (
    <div className='space-y-4'>
      <ChoiceField<When>
        label='Sonraki bakım ne zaman?'
        choices={[
          ...(keepLabel ? [{ value: 'keep' as const, label: keepLabel }] : []),
          { value: 'half', label: '6 ay' },
          { value: 'year', label: '1 yıl' },
          { value: 'date', label: 'Tarih seç' },
        ]}
        value={when}
        onChange={form.setWhen}
      />
      {when === 'keep' && plan && (
        <p className='text-sm text-muted-foreground'>
          Kayıtlı bakım: {formatService(plan)}. Bu bakım şimdi yapıldıysa
          yenisini seç.
        </p>
      )}
      {when === 'date' && (
        <TextField
          label='Bakım tarihi'
          type='date'
          min={today()}
          value={form.day}
          onChange={(e) => form.setDay(e.target.value)}
          error={showErrors && form.dateError}
        />
      )}
      {(when === 'half' || when === 'year') && (
        <p className='text-sm text-muted-foreground'>{formatDate(date)}</p>
      )}
      {when !== 'keep' && (
        <div className='space-y-2'>
          <NumberField
            label='Bakım kilometresi (isteğe bağlı)'
            suffix='km'
            grouped
            value={form.kmText}
            onChange={form.setKmText}
            error={showErrors && form.kmError}
          />
          {odometerKm !== null && (
            <p className='text-sm text-muted-foreground'>
              Aracın son kilometresi {formatNumber(odometerKm)} km.
              {reached &&
                ' Yazdığın kilometre bunu geçmiyor, bakım zamanı gelmiş sayılır.'}
            </p>
          )}
        </div>
      )}
    </div>
  )
}
