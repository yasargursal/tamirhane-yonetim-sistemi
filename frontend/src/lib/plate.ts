import { normalizePlate } from './format'

/** Plakanın üç bölümü: 34 / ABC / 123 */
export type PlateParts = { city: string; letters: string; digits: string }

export const emptyPlate: PlateParts = { city: '', letters: '', digits: '' }

/** Backend'deki Vehicle.TurkishPlatePattern ile aynı: il kodu 01-81, 1-3 harf, 2-5 rakam. */
const turkishPlate = /^(0[1-9]|[1-7]\d|8[01])([A-Z]{1,3})(\d{2,5})$/

export const isPlate = (plate: string) => turkishPlate.test(plate)
export const isCity = (city: string) => /^(0[1-9]|[1-7]\d|8[01])$/.test(city)

export function splitPlate(plate: string): PlateParts {
  const match = turkishPlate.exec(normalizePlate(plate))
  return match
    ? { city: match[1], letters: match[2], digits: match[3] }
    : emptyPlate
}

/** "6" yazan 06 demek ister. */
export const padCity = (city: string) =>
  /^[1-9]$/.test(city) ? `0${city}` : city

export const joinPlate = ({ city, letters, digits }: PlateParts) =>
  padCity(city) + letters + digits

export function plateError(parts: PlateParts): string | false {
  const plate = joinPlate(parts)
  if (isPlate(plate)) return false
  if (!plate) return 'Plakayı yaz, örnek: 34 ABC 123'
  if (parts.city && !isCity(padCity(parts.city)))
    return 'İl kodu 01 ile 81 arasında olmalı.'
  return 'Plaka eksik, örnek: 34 ABC 123'
}

/**
 * Bir kutuya yazılanı temizler: harf kutusunda rakam, rakam kutusunda harf kalmaz.
 * Plakanın tamamı yapıştırılırsa üç kutuya dağıtır. Taşan karakter, boşsa sonraki kutuya geçer.
 */
export function typePlate(
  parts: PlateParts,
  box: keyof PlateParts,
  text: string
): PlateParts {
  const value = normalizePlate(text)
  const whole = /^(\d{1,2})([A-Z]{1,3})(\d{2,5})$/.exec(value)
  // Tek tuşla gelen metin yapıştırma değildir: "1001" içine yanlışlıkla yazılan harf plakayı bozmasın.
  if (whole && value.length - parts[box].length > 1)
    return { city: padCity(whole[1]), letters: whole[2], digits: whole[3] }

  if (box === 'digits')
    return { ...parts, digits: value.replace(/\D/g, '').slice(0, 5) }
  if (box === 'letters') {
    const letters = value.replace(/\d/g, '').slice(0, 3)
    const extra = /^[A-Z]+(\d+)$/.exec(value)?.[1]
    return { ...parts, letters, digits: parts.digits || (extra ?? '') }
  }
  const city = value.replace(/\D/g, '').slice(0, 2)
  const extra = /^\d+([A-Z]+)$/.exec(value)?.[1]
  return extra && !parts.letters
    ? { ...parts, city: padCity(city), letters: extra.slice(0, 3) }
    : { ...parts, city }
}
