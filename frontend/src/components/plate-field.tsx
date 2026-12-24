import { useId, useRef, type KeyboardEvent } from 'react'
import {
  isCity,
  padCity,
  plateError,
  typePlate,
  type PlateParts,
} from '@/lib/plate'
import { cn } from '@/lib/utils'
import { ErrorMessage } from '@/components/error-message'
import { PlateBand } from '@/components/plate'

const boxes = [
  { name: 'city', label: 'İl kodu', placeholder: '34', width: 'flex-[2]' },
  { name: 'letters', label: 'Harfler', placeholder: 'ABC', width: 'flex-[3]' },
  { name: 'digits', label: 'Rakamlar', placeholder: '123', width: 'flex-[4]' },
] as const

/** Plaka üç kutuya yazılır: il kodu (01-81), yalnızca harf, yalnızca rakam. */
export function PlateField({
  label,
  labelClassName = 'text-sm font-medium',
  value,
  onChange,
  showErrors,
  autoFocus,
}: {
  label: string
  labelClassName?: string
  value: PlateParts
  onChange: (value: PlateParts) => void
  showErrors: boolean
  autoFocus?: boolean
}) {
  const errorId = useId()
  const inputs = useRef<(HTMLInputElement | null)[]>([])
  // Olmayan il kodu hemen söylenir, eksik plaka ise ancak form gönderilince.
  const wrongCity = value.city.length === 2 && !isCity(value.city)
  const error = (showErrors || wrongCity) && plateError(value)

  function type(index: number, text: string) {
    const { name } = boxes[index]
    const next = typePlate(value, name, text)
    onChange(next)

    // Kutu dolunca sıradakine geçilir. Silerken geçilmez.
    const grew = next[name].length > value[name].length
    if (index < 2 && next.digits !== value.digits) inputs.current[2]?.focus()
    else if (index === 0 && next.letters !== value.letters)
      inputs.current[1]?.focus()
    else if (index === 0 && grew && isCity(next.city))
      inputs.current[1]?.focus()
    else if (index === 1 && grew && next.letters.length === 3)
      inputs.current[2]?.focus()
  }

  function handleKey(index: number, event: KeyboardEvent<HTMLInputElement>) {
    const empty = event.currentTarget.value === ''
    if (event.key === 'Backspace' && empty && index > 0) {
      event.preventDefault()
      inputs.current[index - 1]?.focus()
    }
    // Plaka bitmeden Enter ve boşluk formu göndermez, sonraki kutuya geçer.
    const goesOn = event.key === ' ' || (event.key === 'Enter' && !value.digits)
    if (goesOn && index < 2 && !empty) {
      event.preventDefault()
      inputs.current[index + 1]?.focus()
    }
  }

  return (
    <fieldset
      className='min-w-0 space-y-3'
      aria-describedby={error ? errorId : undefined}
    >
      <legend className={cn('mb-2', labelClassName)}>{label}</legend>
      <div className='flex h-16 max-w-md overflow-hidden rounded-lg border-2 border-[#1b2430] bg-white focus-within:ring-4 focus-within:ring-ring/50'>
        <PlateBand className='w-9 pb-1.5 text-sm' />
        {boxes.map(({ name, label, placeholder, width }, index) => (
          <input
            key={name}
            ref={(element) => {
              inputs.current[index] = element
            }}
            aria-label={label}
            aria-invalid={!!error}
            value={value[name]}
            onChange={(event) => type(index, event.target.value)}
            onKeyDown={(event) => handleKey(index, event)}
            onBlur={({ target }) => {
              // Ekrandaki metne bakılır: kutu değişirken value bir tuş geride kalabilir.
              const city = padCity(target.value)
              if (name === 'city' && city !== target.value)
                onChange({ ...value, city })
            }}
            placeholder={placeholder}
            inputMode={name === 'letters' ? 'text' : 'numeric'}
            autoFocus={autoFocus && index === 0}
            autoComplete='off'
            autoCapitalize='characters'
            autoCorrect='off'
            spellCheck={false}
            enterKeyHint={index < 2 ? 'next' : 'go'}
            className={cn(
              'min-w-0 border-l border-[#1b2430]/20 bg-white px-1 text-center text-2xl font-bold text-[#1b2430] tabular-nums outline-none placeholder:text-[#a3acb8] first-of-type:border-l-0 focus:bg-[#eaf1ff] sm:text-3xl',
              width
            )}
          />
        ))}
      </div>
      {error && (
        <div id={errorId}>
          <ErrorMessage>{error}</ErrorMessage>
        </div>
      )}
    </fieldset>
  )
}
