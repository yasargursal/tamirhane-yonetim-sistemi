import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { addMonths } from './format'
import { formatService, isServiceDue } from './service'
import { serviceMessage } from './whatsapp'

beforeEach(() => vi.useFakeTimers({ now: new Date('2027-06-10T09:00:00Z') }))
afterEach(() => vi.useRealTimers())

it.each([
  ['2026-12-24', 6, '2027-06-24'],
  ['2026-12-24', 12, '2027-12-24'],
  ['2026-08-31', 6, '2027-02-28'],
  ['2028-02-29', 12, '2029-02-28'],
])('%s + %i ay = %s', (day, months, expected) => {
  expect(addMonths(day, months)).toBe(expected)
})

const reminder = {
  vehicleId: '1',
  plate: '34ABC123',
  brand: null,
  model: null,
  customerName: 'Ali Örnek',
  customerPhone: null,
  nextServiceOn: '2027-06-24',
  nextServiceKm: 130_000 as number | null,
  lastOdometerKm: 120_000 as number | null,
  remindedOn: null,
  appointmentOn: null,
}

it('planı tarih ve varsa kilometreyle yazar', () => {
  expect(formatService(reminder)).toBe('24 Haziran 2027 veya 130.000 km')
  expect(formatService({ ...reminder, nextServiceKm: null })).toBe(
    '24 Haziran 2027'
  )
})

it('günü gelince veya kilometresi dolunca zamanı gelmiştir', () => {
  expect(isServiceDue(reminder)).toBe(false)
  expect(isServiceDue({ ...reminder, nextServiceOn: '2027-06-10' })).toBe(true)
  expect(isServiceDue({ ...reminder, lastOdometerKm: 130_000 })).toBe(true)
  expect(isServiceDue({ ...reminder, nextServiceKm: null })).toBe(false)
  expect(isServiceDue({ ...reminder, lastOdometerKm: null })).toBe(false)
})

it('mesaj bakımın yaklaştığını veya geldiğini söyler', () => {
  const shop = { shopName: 'Örnek Oto Tamir', shopPhone: null }
  expect(serviceMessage(reminder, shop)).toBe(
    'Merhaba Ali Örnek,\n34 ABC 123 plakalı aracınızın bakım zamanı yaklaşıyor.\nPlanlanan bakım: 24 Haziran 2027 veya 130.000 km\nUygun olduğunuz günü yazarsanız randevu verelim.\nÖrnek Oto Tamir'
  )
  expect(
    serviceMessage({ ...reminder, nextServiceOn: '2027-06-01' }, shop)
  ).toContain('zamanı geldi.')
})
