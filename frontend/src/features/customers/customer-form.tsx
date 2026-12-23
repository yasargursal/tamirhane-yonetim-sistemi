import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { type Customer } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, TextAreaField, TextField } from '@/components/field'

export function CustomerForm({
  customer,
  onClose,
}: {
  customer: Customer
  onClose: () => void
}) {
  const [fullName, setFullName] = useState(customer.fullName)
  const [phone, setPhone] = useState(customer.phone ?? '')
  const [note, setNote] = useState(customer.note ?? '')
  const [showErrors, setShowErrors] = useState(false)
  const queryClient = useQueryClient()

  const save = useMutation({
    mutationFn: () =>
      api<Customer>(`/customers/${customer.id}`, {
        method: 'PUT',
        body: {
          fullName,
          phone: phone.trim() || null,
          note: note.trim() || null,
        },
      }),
    onSuccess: async () => {
      // Müşterinin adı bu ekranların hepsinde geçiyor.
      await Promise.all(
        ['customers', 'vehicle-history', 'work-orders', 'accounts'].map((key) =>
          queryClient.invalidateQueries({ queryKey: [key] })
        )
      )
      onClose()
    },
  })

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (fullName.trim()) save.mutate()
  }

  return (
    <form onSubmit={submit} noValidate className='space-y-5'>
      <TextField
        label='Ad soyad'
        value={fullName}
        onChange={(e) => setFullName(e.target.value)}
        maxLength={100}
        error={showErrors && !fullName.trim() && 'Müşterinin adını yaz.'}
      />
      <TextField
        label='Telefon (isteğe bağlı)'
        type='tel'
        value={phone}
        onChange={(e) => setPhone(e.target.value)}
        maxLength={30}
      />
      <TextAreaField
        label='Not (isteğe bağlı)'
        value={note}
        onChange={(e) => setNote(e.target.value)}
        maxLength={1000}
      />
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Kaydet'
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}
