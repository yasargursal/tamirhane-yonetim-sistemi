import { useState, type ReactNode } from 'react'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'

/** Önce soran düğme: ilk basışta ne olacağını anlatır, ikinci basışta yapar. */
export function ConfirmAction({
  label,
  question,
  confirmLabel,
  pending,
  error,
  onConfirm,
}: {
  label: string
  question: ReactNode
  confirmLabel: string
  pending: boolean
  error: Error | null
  onConfirm: () => void
}) {
  const [asking, setAsking] = useState(false)

  if (!asking)
    return (
      <Button
        variant='ghost'
        className='-ml-3 h-11 text-destructive hover:text-destructive'
        onClick={() => setAsking(true)}
      >
        {label}
      </Button>
    )

  return (
    <div className='space-y-3 rounded-lg border border-destructive p-4'>
      <p>{question}</p>
      {error && <ErrorMessage>{error.message}</ErrorMessage>}
      <div className='flex flex-wrap gap-3'>
        <Button
          variant='destructive'
          className='h-11'
          disabled={pending}
          onClick={onConfirm}
        >
          {confirmLabel}
        </Button>
        <Button
          variant='outline'
          className='h-11 bg-card'
          onClick={() => setAsking(false)}
        >
          Vazgeç
        </Button>
      </div>
    </div>
  )
}
