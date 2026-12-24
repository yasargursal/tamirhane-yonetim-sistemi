import { expect, it } from 'vitest'
import {
  emptyPlate,
  joinPlate,
  plateError,
  splitPlate,
  typePlate,
  type PlateParts,
} from './plate'

const parts = (city = '', letters = '', digits = ''): PlateParts => ({
  city,
  letters,
  digits,
})

it.each([
  [parts('34', 'TR', '1001'), false],
  [parts('6', 'A', '1234'), false],
  [parts('81', 'ABC', '12'), false],
  [emptyPlate, 'Plakayı yaz'],
  [parts('82', 'TR', '1001'), 'İl kodu'],
  [parts('00', 'TR', '1001'), 'İl kodu'],
  [parts('34', '', '1001'), 'eksik'],
  [parts('34', 'TR', '1'), 'eksik'],
  [parts('', 'TR', '1001'), 'eksik'],
])('%o denetlenir', (value, expected) => {
  const error = plateError(value)
  if (expected === false) expect(error).toBe(false)
  else expect(error).toContain(expected)
})

it.each([
  ['city', '3a', parts('03', 'A')],
  ['city', '345', parts('34')],
  ['letters', '1', parts()],
  ['letters', 'tıi', parts('', 'TII')],
  ['letters', 'ab1', parts('', 'AB', '1')],
  ['letters', 'abcd', parts('', 'ABC')],
  ['city', '34 tr 1001', parts('34', 'TR', '1001')],
  ['digits', '06-abc-12', parts('06', 'ABC', '12')],
] as const)('%s kutusuna "%s" yazılır', (box, text, expected) => {
  expect(typePlate(emptyPlate, box, text)).toEqual(expected)
})

it('rakamların arasına yazılan harf atılır', () => {
  const full = parts('34', 'TR', '1001')
  expect(typePlate(full, 'digits', '10x01')).toEqual(full)
})

it('dolu kutunun üstüne taşmaz', () => {
  const full = parts('34', 'TR', '1001')
  expect(typePlate(full, 'city', '34X')).toEqual(full)
  expect(typePlate(full, 'letters', 'TR5')).toEqual(full)
})

it('bölünen plaka birleşince aynı kalır', () => {
  expect(joinPlate(splitPlate('34 tr 1001'))).toBe('34TR1001')
  expect(splitPlate('BOZUK')).toEqual(emptyPlate)
})
