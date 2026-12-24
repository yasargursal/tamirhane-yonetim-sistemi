import { parseNumber } from '@/lib/format'

/** İsteğe bağlı alış fiyatı: boşsa null (bilinmiyor), hatalıysa undefined. */
export function parseCost(text: string): number | null | undefined {
  if (text.trim() === '') return null
  const value = parseNumber(text, 2)
  return value === null || value > 9_999_999 ? undefined : value
}
