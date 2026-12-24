/** "34 abc 123" → "34ABC123". Backend'deki Vehicle.NormalizePlate ile aynı sonucu verir. */
export function normalizePlate(plate: string): string {
  return plate
    .replace(/[ıİ]/g, 'I')
    .toUpperCase()
    .replace(/[^A-Z0-9]/g, '')
}

/** "34ABC123" → "34 ABC 123". Türk plakası biçiminde değilse olduğu gibi bırakır. */
export function formatPlate(plate: string): string {
  const match = /^(\d{2})([A-Z]{1,3})(\d{2,5})$/.exec(plate)
  return match ? match.slice(1).join(' ') : plate
}

const money = new Intl.NumberFormat('tr-TR', {
  style: 'currency',
  currency: 'TRY',
})
const signedMoney = new Intl.NumberFormat('tr-TR', {
  style: 'currency',
  currency: 'TRY',
  signDisplay: 'exceptZero',
})
const signedNumber = new Intl.NumberFormat('tr-TR', {
  maximumFractionDigits: 3,
  signDisplay: 'exceptZero',
})
const number = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 3 })
// Zamanlar veritabanında UTC, ekranda Türkiye saatiyle.
const date = new Intl.DateTimeFormat('tr-TR', {
  dateStyle: 'long',
  timeZone: 'Europe/Istanbul',
})
const dateTime = new Intl.DateTimeFormat('tr-TR', {
  day: 'numeric',
  month: 'long',
  hour: '2-digit',
  minute: '2-digit',
  timeZone: 'Europe/Istanbul',
})

/**
 * Türkçe yazılmış sayıyı okur: "1.250,50" → 1250.5, "4,5" ve "4.5" → 4.5, "1.250" → 1250.
 * Sayı değilse veya fazla ondalık basamak varsa null döner.
 */
export function parseNumber(text: string, maxDecimals: number): number | null {
  let value = text.trim()
  if (value.includes(',') || /^\d{1,3}(\.\d{3})+$/.test(value))
    value = value.replace(/\./g, '').replace(',', '.')
  const match = /^\d+(?:\.(\d+))?$/.exec(value)
  if (!match || (match[1]?.length ?? 0) > maxDecimals) return null
  return Number(value)
}

/** Yazarken harfleri ve ikinci virgülü atar: "12a5,5,0" → "125,50" */
export function cleanDecimal(text: string): string {
  const [whole, ...rest] = text.replace(/[^\d.,]/g, '').split(',')
  return rest.length > 0 ? `${whole},${rest.join('')}` : whole
}

/** Yazarken binlikleri noktayla ayırır: "125000" → "125.000". Rakam olmayanı atar. */
export const groupDigits = (text: string): string =>
  text
    .replace(/\D/g, '')
    .slice(0, 7)
    .replace(/\B(?=(\d{3})+$)/g, '.')

export const formatMoney = (value: number) => money.format(value)
export const formatNumber = (value: number) => number.format(value)
/** Artışı da işaretiyle gösterir: +5, -4,5 */
export const formatChange = (value: number) => signedNumber.format(value)
/** Hesap hareketi için: +₺900,00, -₺200,00 */
export const formatMoneyChange = (value: number) => signedMoney.format(value)
export const formatDate = (iso: string) => date.format(new Date(iso))
const isoDay = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Istanbul' })
const weekday = new Intl.DateTimeFormat('tr-TR', {
  day: 'numeric',
  month: 'long',
  weekday: 'long',
  timeZone: 'UTC',
})
/** Yalnızca gün taşıyan tarih için: "2026-12-25" → "25 Aralık Cuma" */
export const formatWeekday = (day: string) => weekday.format(new Date(day))
/** "2026-12-31" ve 1 → "2027-01-01" */
export function addDays(day: string, days: number): string {
  const result = new Date(day)
  result.setUTCDate(result.getUTCDate() + days)
  return result.toISOString().slice(0, 10)
}
/** Ayın son günü taşmaz: "2026-08-31" ve 6 → "2027-02-28" */
export function addMonths(day: string, months: number): string {
  const [year, month, date] = day.split('-').map(Number)
  const lastDay = new Date(Date.UTC(year, month + months, 0)).getUTCDate()
  return new Date(Date.UTC(year, month - 1 + months, Math.min(date, lastDay)))
    .toISOString()
    .slice(0, 10)
}
/** Günün haftasının pazartesisi. */
export function startOfWeek(day: string): string {
  const daysSinceMonday = (new Date(day).getUTCDay() + 6) % 7
  return addDays(day, -daysSinceMonday)
}
const dayAndMonth = new Intl.DateTimeFormat('tr-TR', {
  day: 'numeric',
  month: 'long',
  timeZone: 'UTC',
})
/** Pazartesiden pazara: "21–27 Aralık" */
export const formatWeek = (monday: string) =>
  dayAndMonth.formatRange(new Date(monday), new Date(addDays(monday, 6)))
/** Adresten gelen değer gerçek bir gün değilse undefined döner. */
export const isoDate = (value: unknown): string | undefined =>
  typeof value === 'string' &&
  /^\d{4}-\d{2}-\d{2}$/.test(value) &&
  !Number.isNaN(Date.parse(value))
    ? value
    : undefined
/** Türkiye'deki bugünün tarihi: 2026-12-25 */
export const today = () => isoDay.format(new Date())
/** Yakın zamandaki olaylar için: 23 Aralık 14:05 */
export const formatDateTime = (iso: string) => dateTime.format(new Date(iso))
