import { formatMoney } from '@/lib/format'
import { type ProfitTotals } from '@/lib/types'

/** Kârın nasıl hesaplandığını satır satır gösterir. */
export function ProfitBreakdown({
  label,
  totals,
}: {
  label: string
  totals: ProfitTotals
}) {
  const rows = [
    ['Parça satışı', totals.partSales],
    ['Parça alışı', -totals.partCost],
    ['İşçilik', totals.labor],
  ] as const
  return (
    <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
      <h3 className='text-sm text-muted-foreground'>{label}</h3>
      <p className='text-2xl font-bold tabular-nums'>
        {formatMoney(totals.total)}
      </p>
      <dl className='mt-3 space-y-1.5 border-t pt-3'>
        {rows.map(([name, amount]) => (
          <div key={name} className='flex justify-between gap-3'>
            <dt className='text-muted-foreground'>{name}</dt>
            {/* 0 eksiyle çarpılınca "-₺0,00" görünmesin. */}
            <dd className='tabular-nums'>{formatMoney(amount || 0)}</dd>
          </div>
        ))}
      </dl>
      {totals.unknownCostSales > 0 && (
        <p className='mt-3 text-sm text-in-progress'>
          {formatMoney(totals.unknownCostSales)} tutarındaki parçanın alış
          fiyatı yazılmamış, kâra katılmadı.
        </p>
      )}
    </div>
  )
}
