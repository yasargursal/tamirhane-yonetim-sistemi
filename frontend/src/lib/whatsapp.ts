import { formatMoney, formatNumber, formatPlate } from './format'
import { formatService, isServiceDue } from './service'
import {
  type Me,
  type PurchaseOrder,
  type ServiceReminder,
  type WorkOrder,
} from './types'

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

const signature = (shop: Pick<Me, 'shopName' | 'shopPhone'>) =>
  [shop.shopName, shop.shopPhone].filter(Boolean).join(', ')

export function readyMessage(
  order: Pick<WorkOrder, 'customerName' | 'plate' | 'total'>,
  shop: Pick<Me, 'shopName' | 'shopPhone'>
): string {
  return [
    `Merhaba ${order.customerName},`,
    `${formatPlate(order.plate)} plakalı aracınız hazır, teslim alabilirsiniz.`,
    // Garanti kapsamındaki ücretsiz işte tutar yazılmaz.
    order.total > 0 && `Tutar: ${formatMoney(order.total)}`,
    signature(shop),
  ]
    .filter(Boolean)
    .join('\n')
}

export const serviceMessage = (
  reminder: ServiceReminder,
  shop: Pick<Me, 'shopName' | 'shopPhone'>
): string =>
  [
    `Merhaba ${reminder.customerName},`,
    `${formatPlate(reminder.plate)} plakalı aracınızın bakım zamanı ${isServiceDue(reminder) ? 'geldi' : 'yaklaşıyor'}.`,
    `Planlanan bakım: ${formatService(reminder)}`,
    'Uygun olduğunuz günü yazarsanız randevu verelim.',
    signature(shop),
  ].join('\n')

export const purchaseMessage = (
  order: Pick<PurchaseOrder, 'number' | 'supplier' | 'items' | 'note'>,
  shop: Pick<Me, 'shopName' | 'shopPhone'>
): string =>
  [
    `Merhaba ${order.supplier.contactName ?? order.supplier.name},`,
    `${order.number} numaralı siparişimiz:`,
    ...order.items.map(
      (item) =>
        `- ${item.partName}${item.code ? ` (${item.code})` : ''}: ${formatNumber(item.quantity)} ${item.unit}`
    ),
    order.note && `Not: ${order.note}`,
    signature(shop),
  ]
    .filter(Boolean)
    .join('\n')

export const whatsappLink = (number: string, message: string) =>
  `https://wa.me/${number}?text=${encodeURIComponent(message)}`
