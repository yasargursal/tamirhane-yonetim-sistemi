import { describe, expect, it } from 'vitest'
import {
  addDays,
  cleanDecimal,
  formatDate,
  formatNumber,
  formatPlate,
  formatWeek,
  formatWeekday,
  groupDigits,
  isoDate,
  normalizePlate,
  parseNumber,
  startOfWeek,
} from './format'

describe('plaka', () => {
  it.each([
    ['34 abc 123', '34ABC123'],
    ['34-Abc-123', '34ABC123'],
    ['06 ıi 45', '06II45'],
    ['  ', ''],
  ])('%s normalleşir', (input, expected) => {
    expect(normalizePlate(input)).toBe(expected)
  })

  it.each([
    ['34ABC123', '34 ABC 123'],
    ['06A1234', '06 A 1234'],
    ['BXY123', 'BXY123'],
  ])('%s boşluklu gösterilir', (input, expected) => {
    expect(formatPlate(input)).toBe(expected)
  })
})

it.each([
  ['1250', 1250],
  ['1.250', 1250],
  ['1.250,50', 1250.5],
  ['4,5', 4.5],
  ['4.5', 4.5],
  [' 0 ', 0],
  ['', null],
  ['-5', null],
  ['1,2,3', null],
  ['1,555', null],
  ['abc', null],
])('"%s" sayı olarak okunur', (text, expected) => {
  expect(parseNumber(text, 2)).toBe(expected)
})

it('tarihi Türkiye saatiyle gösterir', () => {
  // UTC 22:30, Türkiye'de ertesi gün 01:30
  expect(formatDate('2026-12-22T22:30:00Z')).toBe('23 Aralık 2026')
})

it('güne gün ekler, ay ve yıl sonunu geçer', () => {
  expect(addDays('2026-12-31', 1)).toBe('2027-01-01')
  expect(addDays('2028-03-01', -1)).toBe('2028-02-29')
  expect(formatWeekday('2026-12-25')).toBe('25 Aralık Cuma')
})

it('hafta pazartesi başlar, pazar biter', () => {
  expect(startOfWeek('2026-12-21')).toBe('2026-12-21')
  expect(startOfWeek('2026-12-27')).toBe('2026-12-21')
  expect(startOfWeek('2027-01-01')).toBe('2026-12-28')
  expect(formatWeek('2026-12-21').replace(/\s/g, ' ')).toMatch(
    /^21 ?– ?27 Aralık$/
  )
})

it.each([
  ['2026-12-25', '2026-12-25'],
  ['2026-13-45', undefined],
  ['yarın', undefined],
  [5, undefined],
])('adresteki gün %s okunur', (value, expected) => {
  expect(isoDate(value)).toBe(expected)
})

it.each([0, 4.5, 1250, 1234.567, 15000])(
  '%s forma yazılıp geri okununca değişmez',
  (value) => {
    expect(parseNumber(formatNumber(value), 3)).toBe(value)
  }
)

it.each([
  ['12abc', '12'],
  ['1.250,50', '1.250,50'],
  ['4,5,5', '4,55'],
  ['₺900', '900'],
  ['abc', ''],
])('fiyat alanına "%s" yazılınca "%s" kalır', (text, expected) => {
  expect(cleanDecimal(text)).toBe(expected)
})

it.each([
  ['125', '125'],
  ['1250', '1.250'],
  ['125.0004', '1.250.004'],
  ['85 bin', '85'],
  ['', ''],
])('kilometre alanına "%s" yazılınca "%s" görünür', (text, expected) => {
  expect(groupDigits(text)).toBe(expected)
})
