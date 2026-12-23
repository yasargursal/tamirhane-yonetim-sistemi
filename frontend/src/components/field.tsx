import { useId, type ComponentProps } from 'react'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ErrorMessage } from '@/components/error-message'

type FieldProps = { label: string; error?: string | false }

const controlClass =
  'w-full rounded-md border border-input bg-card px-3 text-base shadow-xs outline-none focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50'

export function TextField({
  label,
  error,
  className,
  ...props
}: FieldProps & ComponentProps<'input'>) {
  const id = useId()
  return (
    <div className={cn('space-y-2', className)}>
      <Label htmlFor={id}>{label}</Label>
      <Input
        id={id}
        className='h-12 bg-card md:text-base'
        autoComplete='off'
        aria-invalid={!!error}
        aria-describedby={error ? `${id}-error` : undefined}
        {...props}
      />
      {error && (
        <div id={`${id}-error`}>
          <ErrorMessage>{error}</ErrorMessage>
        </div>
      )}
    </div>
  )
}

export function TextAreaField({
  label,
  ...props
}: FieldProps & ComponentProps<'textarea'>) {
  const id = useId()
  return (
    <div className='space-y-2'>
      <Label htmlFor={id}>{label}</Label>
      <textarea
        id={id}
        rows={3}
        className={cn(controlClass, 'py-2')}
        {...props}
      />
    </div>
  )
}

export function SelectField({
  label,
  ...props
}: FieldProps & ComponentProps<'select'>) {
  const id = useId()
  return (
    <div className='space-y-2'>
      <Label htmlFor={id}>{label}</Label>
      <select id={id} className={cn(controlClass, 'h-12')} {...props} />
    </div>
  )
}

export type Choice<T extends string> = {
  value: T
  label: string
}

/** Birkaç seçenekten birini seçmek için yan yana düğmeler. Altta gerçek radio olduğu için klavyeyle de çalışır. */
export function ChoiceField<T extends string>({
  label,
  choices,
  value,
  onChange,
  disabled,
}: {
  label: string
  choices: Choice<T>[]
  value: T
  onChange: (value: T) => void
  disabled?: boolean
}) {
  const name = useId()
  return (
    <fieldset disabled={disabled} className='space-y-2'>
      <legend className='text-sm font-medium'>{label}</legend>
      <div className='flex gap-1 rounded-lg border bg-muted p-1'>
        {choices.map((choice) => (
          <label
            key={choice.value}
            className='flex min-h-11 flex-1 cursor-pointer items-center justify-center rounded-md px-1 text-center text-sm font-medium text-muted-foreground hover:text-foreground has-checked:bg-card has-checked:font-semibold has-checked:text-primary has-checked:shadow-sm has-focus-visible:ring-[3px] has-focus-visible:ring-ring/50 has-disabled:cursor-default dark:has-checked:bg-input dark:has-checked:text-foreground'
          >
            <input
              type='radio'
              name={name}
              className='sr-only'
              checked={value === choice.value}
              onChange={() => onChange(choice.value)}
            />
            {choice.label}
          </label>
        ))}
      </div>
    </fieldset>
  )
}

export function FormActions({
  submitLabel,
  pending,
  onCancel,
}: {
  submitLabel: string
  pending: boolean
  onCancel?: () => void
}) {
  return (
    <div className='flex gap-3'>
      <Button
        type='submit'
        className='h-12 flex-1 text-base'
        disabled={pending}
      >
        {pending ? 'Kaydediliyor…' : submitLabel}
      </Button>
      {onCancel && (
        <Button
          type='button'
          variant='outline'
          className='h-12 bg-card text-base'
          onClick={onCancel}
        >
          Vazgeç
        </Button>
      )}
    </div>
  )
}
