import { type ChangeEvent, type ComponentProps } from 'react'
import { cleanDecimal, groupDigits } from '@/lib/format'
import { TextField } from '@/components/field'

type Props = Omit<ComponentProps<typeof TextField>, 'value' | 'onChange'> & {
  value: string
  onChange: (value: string) => void
  /** Tam sayıyı yazarken noktayla ayırır: 125000 → 125.000 */
  grouped?: boolean
}

/** Yalnızca sayı yazılabilen alan. Harf yazılırsa veya yapıştırılırsa alana girmez. */
export function NumberField({ value, onChange, grouped, ...props }: Props) {
  function change({ target }: ChangeEvent<HTMLInputElement>) {
    const clean = grouped ? groupDigits : cleanDecimal
    const skipped = grouped ? /\D/g : /[^\d.,]/g
    const caret = target.selectionStart ?? target.value.length
    let before = target.value.slice(0, caret).replace(skipped, '').length
    const next = clean(target.value)
    onChange(next)

    // Metin değişince tarayıcı imleci sona atar. Ortadan düzeltirken imleç yerinde kalsın.
    let position = 0
    while (position < next.length && before > 0)
      if (!next[position++].match(skipped)) before--
    requestAnimationFrame(() => {
      if (document.activeElement === target)
        target.setSelectionRange(position, position)
    })
  }

  return (
    <TextField
      inputMode={grouped ? 'numeric' : 'decimal'}
      value={value}
      onChange={change}
      {...props}
    />
  )
}
