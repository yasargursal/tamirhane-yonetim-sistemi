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
const number = new Intl.NumberFormat('tr-TR', { maximumFractionDigits: 3 })
// Zamanlar veritabanında UTC, ekranda Türkiye saatiyle.
const date = new Intl.DateTimeFormat('tr-TR', {
  dateStyle: 'long',
  timeZone: 'Europe/Istanbul',
})

export const formatMoney = (value: number) => money.format(value)
export const formatNumber = (value: number) => number.format(value)
export const formatDate = (iso: string) => date.format(new Date(iso))
