import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { type Supplier } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import { FormActions, TextAreaField, TextField } from '@/components/field'

/** supplier verilirse düzeltir, verilmezse yeni tedarikçi ekler. */
export function SupplierForm({
  supplier,
  onDone,
  onCancel,
}: {
  supplier?: Supplier
  onDone: (supplier: Supplier) => void
  onCancel: () => void
}) {
  const [name, setName] = useState(supplier?.name ?? '')
  const [contactName, setContactName] = useState(supplier?.contactName ?? '')
  const [phone, setPhone] = useState(supplier?.phone ?? '')
  const [note, setNote] = useState(supplier?.note ?? '')
  const [showErrors, setShowErrors] = useState(false)
  const queryClient = useQueryClient()

  const save = useMutation({
    mutationFn: () =>
      api<Supplier>(supplier ? `/suppliers/${supplier.id}` : '/suppliers', {
        method: supplier ? 'PUT' : 'POST',
        body: {
          name,
          contactName: contactName.trim() || null,
          phone: phone.trim() || null,
          note: note.trim() || null,
        },
      }),
    onSuccess: async (saved) => {
      // Firmanın adı parçanın stok hareketlerinde de geçiyor.
      await Promise.all(
        ['suppliers', 'parts'].map((key) =>
          queryClient.invalidateQueries({ queryKey: [key] })
        )
      )
      onDone(saved)
    },
  })

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (name.trim()) save.mutate()
  }

  return (
    <form
      onSubmit={submit}
      noValidate
      className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'
    >
      <TextField
        label='Firma adı'
        value={name}
        onChange={(e) => setName(e.target.value)}
        maxLength={100}
        autoFocus
        error={showErrors && !name.trim() && 'Firmanın adını yaz.'}
      />
      <TextField
        label='Yetkili kişi (isteğe bağlı)'
        value={contactName}
        onChange={(e) => setContactName(e.target.value)}
        maxLength={100}
      />
      <TextField
        label='Telefon (isteğe bağlı)'
        type='tel'
        value={phone}
        onChange={(e) => setPhone(e.target.value)}
        maxLength={30}
      />
      <TextAreaField
        label='Adres veya not (isteğe bağlı)'
        value={note}
        onChange={(e) => setNote(e.target.value)}
        maxLength={1000}
      />
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel='Kaydet'
        pending={save.isPending}
        onCancel={onCancel}
      />
    </form>
  )
}
