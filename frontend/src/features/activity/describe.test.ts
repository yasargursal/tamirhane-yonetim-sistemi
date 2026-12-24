import { expect, it } from 'vitest'
import { type AuditEntry } from '@/lib/types'
import { changeLines, describe } from './describe'

const entry = (
  entity: string,
  action: AuditEntry['action'],
  changes: AuditEntry['changes']
): AuditEntry => ({
  id: '1',
  entity,
  action,
  changes,
  subjectId: '2',
  subject: '',
  userName: '',
  createdAt: '2026-12-24T10:00:00Z',
})
const change = (
  field: string,
  old: string | number | boolean | null,
  next: string | number | boolean | null
) => ({ field, old, new: next })

it.each([
  [
    entry('part', 'updated', [change('isActive', true, false)]),
    'Parça kaldırıldı',
  ],
  [
    entry('part', 'updated', [change('salePrice', 1, 2)]),
    'Parçanın fiyatı değişti',
  ],
  [
    entry('work_order', 'updated', [change('status', 'ready', 'delivered')]),
    'Araç teslim edildi',
  ],
  [
    entry('work_order_item', 'removed', [change('type', 'labor', null)]),
    'İş emrindeki işçilik kaldırıldı',
  ],
  [
    entry('appointment', 'updated', [change('status', 'expected', 'arrived')]),
    'Randevulu araç geldi',
  ],
  [
    entry('user', 'updated', [
      change('isActive', true, false),
      change('password', null, null),
    ]),
    'Kullanıcının hesabı kapatıldı, şifresi değişti',
  ],
])('%o anlatılır', (value, expected) => {
  expect(describe(value)).toBe(expected)
})

it('ödeme artı tutarla ve Türkçe yazılır', () => {
  const lines = changeLines(
    entry('account_transaction', 'created', [
      change('type', null, 'payment'),
      change('amount', null, -1250.5),
      change('paymentMethod', null, 'cash'),
    ])
  )
  expect(lines.map((l) => `${l.label}: ${l.new}`)).toEqual([
    'Tutar: ₺1.250,50',
    'Ödeme yöntemi: Nakit',
  ])
})

it('bilinmeyen alan ekranı bozmaz', () => {
  expect(changeLines(entry('yeni', 'updated', [change('x', 1, null)]))).toEqual(
    [{ field: 'x', label: 'x', old: '1', new: null }]
  )
})

it('bağlantıda yazan ad bir daha yazılmaz', () => {
  const created = entry('customer', 'created', [
    change('fullName', null, 'Ali Örnek'),
    change('phone', null, '0500'),
  ])
  const labels = (value: AuditEntry) => changeLines(value).map((l) => l.label)
  expect(labels({ ...created, subject: 'Ali Örnek' })).toEqual(['Telefon'])
  // Adı sonradan değiştiyse ilk adı görünür.
  expect(labels({ ...created, subject: 'Ali Yeni' })).toHaveLength(2)
})
