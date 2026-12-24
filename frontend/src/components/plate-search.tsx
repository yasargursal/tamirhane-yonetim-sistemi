import { useState, type FormEvent } from 'react'
import { useNavigate } from '@tanstack/react-router'
import { emptyPlate, joinPlate, plateError } from '@/lib/plate'
import { Button } from '@/components/ui/button'
import { PlateField } from '@/components/plate-field'

export function PlateSearch() {
  const [value, setValue] = useState(emptyPlate)
  const [showErrors, setShowErrors] = useState(false)
  const navigate = useNavigate()

  function submit(event: FormEvent) {
    event.preventDefault()
    if (plateError(value)) return setShowErrors(true)
    navigate({ to: '/vehicles/$plate', params: { plate: joinPlate(value) } })
  }

  return (
    <form onSubmit={submit} noValidate className='space-y-3'>
      <PlateField
        label='Hangi araç geldi?'
        labelClassName='text-lg font-semibold'
        value={value}
        onChange={(next) => {
          setValue(next)
          setShowErrors(false)
        }}
        showErrors={showErrors}
      />
      <Button
        type='submit'
        className='h-14 w-full max-w-md text-base font-semibold'
      >
        Geçmişi göster
      </Button>
    </form>
  )
}
