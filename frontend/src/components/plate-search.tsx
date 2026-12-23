import { useState, type FormEvent } from 'react'
import { useNavigate } from '@tanstack/react-router'
import { normalizePlate } from '@/lib/format'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'
import { PlateBand } from '@/components/plate'

export function PlateSearch() {
  const [value, setValue] = useState('')
  const [showError, setShowError] = useState(false)
  const navigate = useNavigate()

  function submit(event: FormEvent) {
    event.preventDefault()
    const plate = normalizePlate(value)
    if (!plate) return setShowError(true)
    navigate({ to: '/vehicles/$plate', params: { plate } })
  }

  return (
    <form onSubmit={submit} className='space-y-3'>
      <label htmlFor='plate' className='block text-lg font-semibold'>
        Hangi araç geldi?
      </label>
      <div className='flex flex-col gap-3 sm:flex-row'>
        <div className='flex h-16 min-w-0 shrink-0 overflow-hidden rounded-lg border-2 border-[#1b2430] bg-white focus-within:ring-4 focus-within:ring-ring/50 sm:flex-1'>
          <PlateBand className='w-9 pb-1.5 text-sm' />
          <input
            id='plate'
            value={value}
            onChange={(event) => {
              setValue(event.target.value)
              setShowError(false)
            }}
            placeholder='34 ABC 123'
            autoComplete='off'
            autoCapitalize='characters'
            autoCorrect='off'
            spellCheck={false}
            enterKeyHint='search'
            maxLength={20}
            aria-invalid={showError}
            aria-describedby={showError ? 'plate-error' : undefined}
            // lang=en: Türkçede küçük "i" büyüyünce "İ" olur, plakada "I" olmalı
            lang='en'
            className='w-full min-w-0 bg-white px-4 text-3xl font-bold text-[#1b2430] uppercase tabular-nums outline-none placeholder:text-[#a3acb8]'
          />
        </div>
        <Button type='submit' className='h-14 px-8 text-lg sm:h-16'>
          Geçmişi göster
        </Button>
      </div>
      {showError && (
        <div id='plate-error'>
          <ErrorMessage>Önce plakayı yaz.</ErrorMessage>
        </div>
      )}
    </form>
  )
}
