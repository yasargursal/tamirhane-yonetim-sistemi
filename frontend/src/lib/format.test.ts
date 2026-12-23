import { describe, expect, it } from 'vitest'
import { formatDate, formatPlate, normalizePlate } from './format'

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

it('tarihi Türkiye saatiyle gösterir', () => {
  // UTC 22:30, Türkiye'de ertesi gün 01:30
  expect(formatDate('2026-12-22T22:30:00Z')).toBe('23 Aralık 2026')
})
