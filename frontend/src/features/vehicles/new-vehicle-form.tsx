import { useDeferredValue, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { customersQuery } from '@/lib/queries'
import { type Customer } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'
import { ChoiceField, FormActions, TextField } from '@/components/field'

/** Kayıtsız plaka için müşteri ve aracı tek formda ekler. */
export function NewVehicleForm({ plate }: { plate: string }) {
  const [kind, setKind] = useState<'new' | 'existing'>('new')
  const [customer, setCustomer] = useState<Customer | null>(null)
  const [fullName, setFullName] = useState('')
  const [phone, setPhone] = useState('')
  const [brand, setBrand] = useState('')
  const [model, setModel] = useState('')
  const [year, setYear] = useState('')
  const [showErrors, setShowErrors] = useState(false)
  const queryClient = useQueryClient()

  const validYear =
    year === '' || (/^\d{4}$/.test(year) && +year >= 1900 && +year <= 2100)

  const save = useMutation({
    mutationFn: async () => {
      let owner = customer
      if (!owner) {
        owner = await api<Customer>('/customers', {
          method: 'POST',
          body: { fullName, phone: phone || null },
        })
        // Araç kaydı hata verip yeniden denenirse aynı müşteri ikinci kez eklenmesin.
        setCustomer(owner)
        setKind('existing')
      }
      await api('/vehicles', {
        method: 'POST',
        body: {
          customerId: owner.id,
          plate,
          brand: brand || null,
          model: model || null,
          year: year ? Number(year) : null,
        },
      })
    },
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: ['customers'] }),
        queryClient.invalidateQueries({ queryKey: ['vehicle-history'] }),
      ]),
  })

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!validYear || (kind === 'existing' ? !customer : !fullName.trim()))
      return
    save.mutate()
  }

  return (
    <form onSubmit={submit} className='space-y-5' noValidate>
      <div>
        <h2 className='text-lg font-semibold'>Bu plaka kayıtlı değil</h2>
        <p className='text-muted-foreground'>
          Plaka doğruysa aracı kaydet, sonra iş emrini aç.
        </p>
      </div>
      <ChoiceField
        label='Müşteri'
        choices={[
          { value: 'new', label: 'Yeni müşteri' },
          { value: 'existing', label: 'Kayıtlı müşteri' },
        ]}
        value={kind}
        onChange={(value) => {
          setKind(value)
          setCustomer(null)
          setShowErrors(false)
        }}
      />
      {kind === 'new' ? (
        <div className='grid gap-5 sm:grid-cols-2'>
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
        </div>
      ) : customer ? (
        <div className='flex items-center justify-between gap-3 rounded-md border bg-card p-3'>
          <CustomerName customer={customer} />
          <Button
            type='button'
            variant='ghost'
            className='h-11'
            onClick={() => setCustomer(null)}
          >
            Değiştir
          </Button>
        </div>
      ) : (
        <CustomerPicker
          onPick={setCustomer}
          error={showErrors && 'Listeden bir müşteri seç.'}
        />
      )}
      <div className='grid grid-cols-2 gap-x-3 gap-y-5 sm:grid-cols-3'>
        <TextField
          label='Marka'
          value={brand}
          onChange={(e) => setBrand(e.target.value)}
          maxLength={50}
        />
        <TextField
          label='Model'
          value={model}
          onChange={(e) => setModel(e.target.value)}
          maxLength={50}
        />
        <TextField
          label='Yıl'
          inputMode='numeric'
          value={year}
          onChange={(e) => setYear(e.target.value.trim())}
          maxLength={4}
          error={showErrors && !validYear && 'Yılı 4 haneli yaz.'}
        />
      </div>
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions submitLabel='Aracı kaydet' pending={save.isPending} />
    </form>
  )
}

function CustomerPicker({
  onPick,
  error,
}: {
  onPick: (customer: Customer) => void
  error: string | false
}) {
  const [search, setSearch] = useState('')
  const term = useDeferredValue(search.trim())
  const { data, error: loadError } = useQuery(customersQuery(term))
  const customers = term.length >= 2 ? data : undefined

  return (
    <div className='space-y-2'>
      <TextField
        label='Müşteri ara'
        placeholder='Ad veya telefon'
        value={search}
        onChange={(e) => setSearch(e.target.value)}
        error={error || loadError?.message}
      />
      {customers?.length === 0 && (
        <p className='text-sm text-muted-foreground'>Müşteri bulunamadı.</p>
      )}
      {customers && customers.length > 0 && (
        <ul className='max-h-64 divide-y overflow-y-auto rounded-md border bg-card'>
          {customers.map((customer) => (
            <li key={customer.id}>
              <button
                type='button'
                className='w-full p-3 text-left outline-none hover:bg-accent focus-visible:bg-accent'
                onClick={() => onPick(customer)}
              >
                <CustomerName customer={customer} />
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

function CustomerName({ customer }: { customer: Customer }) {
  return (
    <span className='min-w-0'>
      <span className='block font-medium break-words'>{customer.fullName}</span>
      {customer.phone && (
        <span className='block text-sm text-muted-foreground'>
          {customer.phone}
        </span>
      )}
    </span>
  )
}
