import { type ReactNode } from 'react'
import { ApiError } from '@/lib/api'
import { Button } from '@/components/ui/button'

export function ErrorMessage({ children }: { children: ReactNode }) {
  return (
    <p role='alert' className='text-sm font-medium text-destructive'>
      {children}
    </p>
  )
}

export function LoadError({
  error,
  onRetry,
}: {
  error: unknown
  onRetry: () => void
}) {
  return (
    <div className='space-y-3'>
      <ErrorMessage>
        {error instanceof ApiError ? error.message : 'Bir şeyler ters gitti.'}
      </ErrorMessage>
      <Button variant='outline' onClick={onRetry}>
        Yeniden dene
      </Button>
    </div>
  )
}
