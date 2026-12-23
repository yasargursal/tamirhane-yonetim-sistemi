import { type PaymentMethod } from '@/lib/types'
import { type Choice } from '@/components/field'

export const paymentMethods: Choice<PaymentMethod>[] = [
  { value: 'cash', label: 'Nakit' },
  { value: 'card', label: 'Kart' },
  { value: 'transfer', label: 'Havale' },
]
