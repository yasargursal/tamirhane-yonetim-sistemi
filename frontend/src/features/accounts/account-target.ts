/** Hesap formlarının müşteri ve tedarikçi arasındaki farkları. */
export type AccountTarget = {
  url: string
  /** Hesabın sorgu anahtarı. İlk parçasıyla ilgili bütün ekranlar yenilenir. */
  queryKey: [string, ...string[]]
  payLabel: string
  amountLabel: string
  cancelText: string
  cancelExample: string
}

export const customerAccount = (id: string): AccountTarget => ({
  url: `/customers/${id}`,
  queryKey: ['accounts', 'detail', id],
  payLabel: 'Ödeme al',
  amountLabel: 'Alınan tutar',
  cancelText:
    'müşterinin borcuna geri eklenecek ve alınan ödemelerden çıkacak.',
  cancelExample: 'Örnek: yanlış müşteriye yazıldı',
})

export const supplierAccount = (id: string): AccountTarget => ({
  url: `/suppliers/${id}`,
  queryKey: ['suppliers', 'account', id],
  payLabel: 'Ödeme yap',
  amountLabel: 'Ödenen tutar',
  cancelText: 'tedarikçiye olan borca geri eklenecek.',
  cancelExample: 'Örnek: yanlış tedarikçiye yazıldı',
})
