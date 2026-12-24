import { useDeferredValue, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { formatPlate, normalizePlate } from '@/lib/format'
import { customersQuery } from '@/lib/queries'
import { type Customer, type VehicleHistory } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { ErrorMessage } from '@/components/error-message'
import { ChoiceField, FormActions, TextField } from '@/components/field'

type Vehicle = VehicleHistory['vehicle']

/**
 * Müşteri ve aracı tek formda kaydeder. current verilirse var olan aracı düzeltir;
 * araç satıldıysa sahibi de buradan değişir. owner verilirse araç o müşteriye eklenir.
 */
export function VehicleForm({
  plate: initialPlate,
  current,
  owner: fixedOwner,
  submitLabel,
  onDone,
  onCancel,
}: {
  plate: string
  current?: { vehicle: Vehicle; customer: Customer }
  owner?: Customer
  submitLabel: string
  onDone?: (vehicle: Vehicle) => void
  onCancel?: () => void
}) {
  const [plate, setPlate] = useState(formatPlate(initialPlate))
  const [kind, setKind] = useState<'new' | 'existing'>(
    current || fixedOwner ? 'existing' : 'new'
  )
  const [customer, setCustomer] = useState<Customer | null>(
    current?.customer ?? fixedOwner ?? null
  )
  const [fullName, setFullName] = useState('')
  const [phone, setPhone] = useState('')
  const [brand, setBrand] = useState(current?.vehicle.brand ?? '')
  const [model, setModel] = useState(current?.vehicle.model ?? '')
  const [year, setYear] = useState(current?.vehicle.year?.toString() ?? '')
  const [showErrors, setShowErrors] = useState(false)
  const queryClient = useQueryClient()

  const validYear =
    year === '' || (/^\d{4}$/.test(year) && +year >= 1900 && +year <= 2100)
  const ownerChanges = current && customer?.id !== current.customer.id

  const save = useMutation({
    mutationFn: async () => {
      let owner = customer
      if (!owner) {
        owner = await api<Customer>('/customers', {
          method: 'POST',
          body: { fullName, phone: phone.trim() || null },
        })
        // Araç kaydı hata verip yeniden denenirse aynı müşteri ikinci kez eklenmesin.
        setCustomer(owner)
        setKind('existing')
      }
      return api<Vehicle>(
        current ? `/vehicles/${current.vehicle.id}` : '/vehicles',
        {
          method: current ? 'PUT' : 'POST',
          body: {
            customerId: owner.id,
            plate: normalizePlate(plate),
            brand: brand.trim() || null,
            model: model.trim() || null,
            year: year ? Number(year) : null,
          },
        }
      )
    },
    onSuccess: async (vehicle) => {
      await Promise.all(
        ['customers', 'vehicle-history', 'work-orders', 'appointments'].map(
          (key) => queryClient.invalidateQueries({ queryKey: [key] })
        )
      )
      onDone?.(vehicle)
    },
  })

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    const hasCustomer = kind === 'existing' ? customer : fullName.trim()
    if (!validYear || !normalizePlate(plate) || !hasCustomer) return
    save.mutate()
  }

  return (
    <form onSubmit={submit} className='space-y-5' noValidate>
      {(current || fixedOwner) && (
        <TextField
          label='Plaka'
          value={plate}
          onChange={(e) => setPlate(e.target.value)}
          maxLength={20}
          autoCapitalize='characters'
          error={showErrors && !normalizePlate(plate) && 'Plakayı yaz.'}
        />
      )}
      {!fixedOwner && (
        <ChoiceField
          label={current ? 'Aracın sahibi' : 'Müşteri'}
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
      )}
      {fixedOwner ? null : kind === 'new' ? (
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
      {ownerChanges && (
        <p className='text-sm text-muted-foreground'>
          Araç yeni sahibine geçer. Şimdiye kadar açılan iş emirleri ve borçlar{' '}
          {current.customer.fullName} adına kalır.
        </p>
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
      <FormActions
        submitLabel={submitLabel}
        pending={save.isPending}
        onCancel={onCancel}
      />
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
  const { data, error: loadError } = useQuery({
    ...customersQuery(term),
    enabled: term.length >= 2,
  })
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
