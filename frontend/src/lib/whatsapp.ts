import { formatMoney, formatPlate } from './format'
import { type Me, type WorkOrder } from './types'

/**
 * WhatsApp numarayı ülke koduyla ve yalnızca rakamla ister: "0532 123 45 67" → "905321234567".
 * Sabit hat veya eksik numaraysa null döner. Yabancı numara + veya 00 ile yazılmış olmalı.
 */
export function whatsappNumber(phone: string): string | null {
  const text = phone.trim()
  const digits = text.replace(/\D/g, '')
  const mobile = /^(?:0090|90)?0?(5\d{9})$/.exec(digits)
  if (mobile) return `90${mobile[1]}`

  const foreign = text.startsWith('+')
    ? digits
    : digits.startsWith('00')
      ? digits.slice(2)
      : ''
  return /^(?!90)[1-9]\d{7,14}$/.test(foreign) ? foreign : null
}

export function readyMessage(
  order: Pick<WorkOrder, 'customerName' | 'plate' | 'total'>,
  shop: Pick<Me, 'shopName' | 'shopPhone'>
): string {
  return [
    `Merhaba ${order.customerName},`,
    `${formatPlate(order.plate)} plakalı aracınız hazır, teslim alabilirsiniz.`,
    // Garanti kapsamındaki ücretsiz işte tutar yazılmaz.
    order.total > 0 && `Tutar: ${formatMoney(order.total)}`,
    [shop.shopName, shop.shopPhone].filter(Boolean).join(', '),
  ]
    .filter(Boolean)
    .join('\n')
}

export const whatsappLink = (number: string, message: string) =>
  `https://wa.me/${number}?text=${encodeURIComponent(message)}`
