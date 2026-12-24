import {
  formatChange,
  formatDate,
  formatMoney,
  formatNumber,
} from '@/lib/format'
import { roleNames } from '@/lib/roles'
import { type AuditEntry, type AuditValue } from '@/lib/types'

/** Ekrandaki konu filtresi. Bir konu birden çok tabloyu kapsayabilir. */
export const topics = {
  work_orders: {
    label: 'İş emirleri',
    entities: ['work_order', 'work_order_item'],
  },
  appointments: { label: 'Randevular', entities: ['appointment'] },
  customers: {
    label: 'Müşteri ve araç',
    entities: ['customer', 'vehicle'],
  },
  stock: { label: 'Stok ve fiyat', entities: ['part', 'stock_movement'] },
  suppliers: {
    label: 'Tedarikçiler',
    entities: ['supplier', 'supplier_transaction'],
  },
  accounts: { label: 'Ödeme ve borç', entities: ['account_transaction'] },
  purchasing: { label: 'Siparişler', entities: ['purchase_order'] },
  users: { label: 'Kullanıcılar', entities: ['user'] },
} as const
export type Topic = keyof typeof topics

const statusNames: Record<string, string> = {
  waiting: 'Bekliyor',
  in_progress: 'Yapılıyor',
  ready: 'Hazır',
  delivered: 'Teslim edildi',
  cancelled: 'İptal',
  expected: 'Bekleniyor',
  arrived: 'Geldi',
  open: 'Açık',
  received: 'Teslim alındı',
}
const methodNames: Record<string, string> = {
  cash: 'Nakit',
  card: 'Kart',
  transfer: 'Havale',
}

const money = (value: AuditValue) => formatMoney(Number(value))
const amount = (value: AuditValue) => formatNumber(Number(value))
const named = (names: Record<string, string>) => (value: AuditValue) =>
  names[String(value)] ?? String(value)

/** Alanın ekrandaki adı ve değerinin nasıl yazılacağı. */
const fields: Record<
  string,
  { label: string; format?: (value: AuditValue) => string }
> = {
  fullName: { label: 'Ad soyad' },
  phone: { label: 'Telefon' },
  note: { label: 'Not' },
  plate: { label: 'Plaka' },
  customerId: { label: 'Sahibi' },
  brand: { label: 'Marka' },
  model: { label: 'Model' },
  year: { label: 'Yıl' },
  nextServiceOn: {
    label: 'Sonraki bakım',
    format: (v) => formatDate(String(v)),
  },
  nextServiceKm: {
    label: 'Bakım kilometresi',
    format: (v) => `${amount(v)} km`,
  },
  serviceRemindedOn: {
    label: 'Haber verilen gün',
    format: (v) => formatDate(String(v)),
  },
  status: { label: 'Durum', format: named(statusNames) },
  scheduledOn: { label: 'Gün', format: (v) => formatDate(String(v)) },
  scheduledTime: { label: 'Saat', format: (v) => String(v).slice(0, 5) },
  complaint: { label: 'Şikayet' },
  cancelReason: { label: 'İptal nedeni' },
  diagnosis: { label: 'Arıza tespiti' },
  odometerKm: { label: 'Kilometre', format: (v) => `${amount(v)} km` },
  estimatedDeliveryOn: {
    label: 'Tahmini teslim',
    format: (v) => formatDate(String(v)),
  },
  assignedUserId: { label: 'İşi yapacak kişi' },
  description: { label: 'Açıklama' },
  quantity: { label: 'Miktar', format: amount },
  unitPrice: { label: 'Birim fiyat', format: money },
  name: { label: 'Ad' },
  contactName: { label: 'Yetkili' },
  supplierId: { label: 'Tedarikçi' },
  code: { label: 'Kod' },
  unit: { label: 'Birim' },
  salePrice: { label: 'Satış fiyatı', format: money },
  purchasePrice: { label: 'Alış fiyatı', format: money },
  minQuantity: { label: 'En az olması gereken', format: amount },
  quantityChange: {
    label: 'Miktar',
    format: (v) => formatChange(Number(v)),
  },
  unitCost: { label: 'Alış fiyatı', format: money },
  amount: { label: 'Tutar', format: money },
  paymentMethod: { label: 'Ödeme yöntemi', format: named(methodNames) },
  username: { label: 'Kullanıcı adı' },
  role: { label: 'Rol', format: named(roleNames) },
}

/** Başlıkta zaten anlatıldığı için satır olarak yazılmayanlar. */
const inTitle = ['type', 'reason', 'isActive', 'password']

export type ChangeLine = {
  field: string
  label: string
  old: string | null
  new: string | null
}

export function changeLines({ entity, action, subject, changes }: AuditEntry) {
  return changes
    .filter(
      ({ field, new: next }) =>
        !inTitle.includes(field) &&
        // Yeni kaydın ilk durumu hep aynıdır, bilgi vermez.
        !(action === 'created' && field === 'status') &&
        // Müşteri adı veya plaka, üstteki bağlantıda zaten yazıyor.
        !(action === 'created' && next === subject)
    )
    .map(({ field, old, new: next }): ChangeLine => {
      const { label, format = String } = fields[field] ?? { label: field }
      // Ödeme borcu azalttığı için eksi saklanır. "Ödeme alındı" yazarken eksi kafa karıştırır.
      const isPayment =
        ['account_transaction', 'supplier_transaction'].includes(entity) &&
        field === 'amount' &&
        changes.some((c) => c.field === 'type' && c.new === 'payment')
      const show = (value: AuditValue) =>
        value === null
          ? null
          : format(isPayment ? Math.abs(Number(value)) : value)
      return { field, label, old: show(old), new: show(next) }
    })
}

export function describe({ entity, action, changes }: AuditEntry): string {
  const find = (field: string) => changes.find((c) => c.field === field)
  const created = action === 'created'

  switch (entity) {
    case 'customer':
      return created ? 'Müşteri eklendi' : 'Müşteri bilgisi değişti'
    case 'vehicle': {
      if (created) return 'Araç eklendi'
      if (find('customerId')) return 'Aracın sahibi değişti'
      const service = find('nextServiceOn')
      if (service)
        return service.new
          ? 'Sonraki bakım yazıldı'
          : 'Bakım hatırlatması kaldırıldı'
      if (find('nextServiceKm')) return 'Bakım kilometresi değişti'
      const reminded = find('serviceRemindedOn')
      if (reminded)
        return reminded.new
          ? 'Bakım için haber verildi'
          : 'Bakım haberi geri alındı'
      return 'Araç bilgisi değişti'
    }
    case 'appointment': {
      if (created) return 'Randevu verildi'
      const status = find('status')?.new
      if (status === 'arrived') return 'Randevulu araç geldi'
      if (status === 'cancelled') return 'Randevu iptal edildi'
      return 'Randevu değişti'
    }
    case 'work_order': {
      if (created) return 'İş emri açıldı'
      const status = find('status')?.new
      if (status === 'delivered') return 'Araç teslim edildi'
      if (status === 'cancelled') return 'İş emri iptal edildi'
      return status ? 'İş emrinin durumu değişti' : 'İş emri bilgisi değişti'
    }
    case 'work_order_item': {
      const type = find('type')
      const what =
        (type?.new ?? type?.old) === 'labor'
          ? 'İş emrindeki işçilik'
          : 'İş emrindeki parça'
      if (action === 'removed') return `${what} kaldırıldı`
      return type?.new === 'labor'
        ? 'İş emrine işçilik eklendi'
        : 'İş emrine parça eklendi'
    }
    case 'part': {
      if (created) return 'Yeni parça eklendi'
      const active = find('isActive')
      if (active)
        return active.new ? 'Parça geri getirildi' : 'Parça kaldırıldı'
      return find('salePrice') || find('purchasePrice')
        ? 'Parçanın fiyatı değişti'
        : 'Parça bilgisi değişti'
    }
    case 'supplier': {
      if (created) return 'Tedarikçi eklendi'
      const active = find('isActive')
      if (active)
        return active.new ? 'Tedarikçi geri getirildi' : 'Tedarikçi kaldırıldı'
      return 'Tedarikçi bilgisi değişti'
    }
    case 'purchase_order': {
      if (created) return 'Tedarikçiye sipariş verildi'
      return find('status')?.new === 'received'
        ? 'Sipariş teslim alındı'
        : 'Sipariş iptal edildi'
    }
    case 'stock_movement':
      switch (find('reason')?.new) {
        case 'purchase':
          return 'Stok girişi yapıldı'
        case 'purchase_cancellation':
          return 'Stok girişi iptal edildi'
        default:
          return 'Stok düzeltildi'
      }
    case 'supplier_transaction': {
      const type = find('type')?.new
      if (type === 'payment') return 'Tedarikçiye ödeme yapıldı'
      return type === 'cancellation'
        ? 'Tedarikçi ödemesi iptal edildi'
        : 'Tedarikçi hesabı düzeltildi'
    }
    case 'account_transaction': {
      const type = find('type')?.new
      if (type === 'payment') return 'Ödeme alındı'
      return type === 'cancellation' ? 'Ödeme iptal edildi' : 'Hesap düzeltildi'
    }
    case 'user': {
      if (created) return 'Kullanıcı eklendi'
      const active = find('isActive')
      const parts = [
        active && (active.new ? 'hesabı açıldı' : 'hesabı kapatıldı'),
        find('password') && 'şifresi değişti',
        find('role') && 'rolü değişti',
      ].filter(Boolean)
      return parts.length > 0
        ? `Kullanıcının ${parts.join(', ')}`
        : 'Kullanıcı bilgisi değişti'
    }
    default:
      return 'Kayıt değişti'
  }
}
