import { useState } from 'react'
import { addMonths, formatNumber, parseNumber, today } from '@/lib/format'
import { type ServicePlan } from '@/lib/service'

export type When = 'keep' | 'half' | 'year' | 'date'

/** Teslim formu ve araç sayfası aynı alanları kullanır. body null ise kayıtlı plan değişmez. */
export function useNextService(initialWhen: When, plan?: ServicePlan | null) {
  const [when, setWhen] = useState<When>(initialWhen)
  const [day, setDay] = useState(plan?.nextServiceOn ?? '')
  const [kmText, setKmText] = useState(
    plan?.nextServiceKm ? formatNumber(plan.nextServiceKm) : ''
  )

  const date =
    when === 'half'
      ? addMonths(today(), 6)
      : when === 'year'
        ? addMonths(today(), 12)
        : day
  const km = kmText === '' ? null : parseNumber(kmText, 0)
  const dateError =
    when !== 'date'
      ? false
      : day === ''
        ? 'Bakım tarihini seç.'
        : day === plan?.nextServiceOn
          ? false
          : (day < today() && 'Geçmiş bir tarih seçilemez.') ||
            (day > addMonths(today(), 60) &&
              'En fazla 5 yıl sonrası seçilebilir.')
  const kmError = when !== 'keep' && km === 0 && 'Sıfırdan büyük bir sayı yaz.'

  return {
    when,
    setWhen,
    day,
    setDay,
    kmText,
    setKmText,
    date,
    km,
    dateError,
    kmError,
    error: dateError || kmError,
    body: when === 'keep' ? null : { date, km },
  }
}
