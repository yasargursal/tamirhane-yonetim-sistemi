import { expect, it } from 'vitest'
import {
  purchaseMessage,
  readyMessage,
  whatsappLink,
  whatsappNumber,
} from './whatsapp'

it.each([
  ['0500 000 00 01', '905000000001'],
  ['500 000 00 01', '905000000001'],
  ['+90 (500) 000-00-01', '905000000001'],
  ['+90 0500 000 00 01', '905000000001'],
  ['0090 500 000 00 01', '905000000001'],
  ['905000000001', '905000000001'],
  ['+49 1500 0000000', '4915000000000'],
  ['0212 000 00 00', null], // sabit hat
  ['+90 212 000 00 00', null],
  ['0500 000 00', null], // eksik
  ['1500 0000000', null], // ülke kodu yok
  ['', null],
])('%s numarası %s olur', (phone, expected) => {
  expect(whatsappNumber(phone)).toBe(expected)
})

const order = { customerName: 'Ali Örnek', plate: '34ABC123', total: 2900 }
const shop = { shopName: 'Örnek Oto Tamir', shopPhone: '0500 000 00 00' }

it('mesajda plaka, tutar ve dükkan yazar', () => {
  expect(readyMessage(order, shop)).toBe(
    'Merhaba Ali Örnek,\n34 ABC 123 plakalı aracınız hazır, teslim alabilirsiniz.\nTutar: ₺2.900,00\nÖrnek Oto Tamir, 0500 000 00 00'
  )
})

it('ücretsiz işte tutar, telefonsuz dükkanda numara yazmaz', () => {
  const text = readyMessage(
    { ...order, total: 0 },
    { ...shop, shopPhone: null }
  )
  expect(text).not.toContain('Tutar')
  expect(text.endsWith('\nÖrnek Oto Tamir')).toBe(true)
})

it('özel karakterler bağlantıyı bozmaz', () => {
  const text = 'A & B?\n#1 ığüşöç'
  const url = new URL(whatsappLink('905000000001', text))
  expect(url.pathname).toBe('/905000000001')
  expect(url.searchParams.get('text')).toBe(text)
})

it('sipariş mesajında her parça ayrı satırdadır', () => {
  const item = {
    id: '1',
    partId: '1',
    partName: 'Motor yağı',
    code: 'YAG-1' as string | null,
    unit: 'litre',
    quantity: 4.5,
    receivedQuantity: null,
    isCancelled: false,
  }
  const supplier = {
    id: '1',
    name: 'Uydurma Yedek Parça',
    contactName: null,
    phone: null,
    note: null,
    isActive: true,
  }
  const items = [
    item,
    { ...item, partName: 'Balata', code: null, unit: 'takım', quantity: 2 },
  ]
  expect(
    purchaseMessage({ number: 7, supplier, items, note: null }, shop)
  ).toBe(
    'Merhaba Uydurma Yedek Parça,\n7 numaralı siparişimiz:\n- Motor yağı (YAG-1): 4,5 litre\n- Balata: 2 takım\nÖrnek Oto Tamir, 0500 000 00 00'
  )
})
