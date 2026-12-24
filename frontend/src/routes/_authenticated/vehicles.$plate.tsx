import { useState } from 'react'
import {
  useMutation,
  useQuery,
  useQueryClient,
  useSuspenseQuery,
} from '@tanstack/react-query'
import { Link, createFileRoute, useNavigate } from '@tanstack/react-router'
import { ArrowLeft, CalendarPlus, Pencil } from 'lucide-react'
import { ApiError, api } from '@/lib/api'
import {
  formatDate,
  formatMoney,
  formatNumber,
  isoDate,
  normalizePlate,
  today,
} from '@/lib/format'
import { isPlate } from '@/lib/plate'
import { appointmentsQuery, meQuery, vehicleHistoryQuery } from '@/lib/queries'
import { type VehicleHistory, type WorkOrder } from '@/lib/types'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { PhoneButton } from '@/components/phone-button'
import { Plate } from '@/components/plate'
import { StatusBadge } from '@/components/status-badge'
import { AppointmentForm } from '@/features/appointments/appointment-form'
import { ArrivedButton } from '@/features/appointments/arrived-button'
import { CustomerForm } from '@/features/customers/customer-form'
import { NextService } from '@/features/reminders/next-service'
import { VehicleForm } from '@/features/vehicles/vehicle-form'
import {
  WorkOrderForm,
  type WorkOrderValues,
} from '@/features/work-orders/work-order-form'

export const Route = createFileRoute('/_authenticated/vehicles/$plate')({
  component: VehiclePage,
  // Doluysa sayfa, o gün için randevu formuyla açılır.
  validateSearch: (search): { appointment?: string } => ({
    appointment: isoDate(search.appointment),
  }),
})

function VehiclePage() {
  const { plate } = Route.useParams()
  const { appointment } = Route.useSearch()
  const { data, error, refetch } = useQuery(vehicleHistoryQuery(plate))

  return (
    <div className='space-y-6'>
      <Link
        to='/'
        className='-my-2 inline-flex h-11 items-center gap-2 font-medium text-primary'
      >
        <ArrowLeft className='size-4' />
        Plaka ara
      </Link>
      <h1>
        <Plate plate={data?.vehicle.plate ?? plate} size='lg' />
      </h1>
      {data ? (
        <History {...data} />
      ) : error instanceof ApiError && error.status === 404 ? (
        !isPlate(normalizePlate(plate)) ? (
          <p>Bu plaka geçerli değil. Örnek: 34 ABC 123</p>
        ) : (
          <section className='space-y-5'>
            <div>
              <h2 className='text-lg font-semibold'>Bu plaka kayıtlı değil</h2>
              <p className='text-muted-foreground'>
                Plaka doğruysa aracı kaydet, sonra{' '}
                {appointment ? 'randevuyu ver' : 'iş emrini aç'}.
              </p>
            </div>
            <VehicleForm key={plate} plate={plate} submitLabel='Aracı kaydet' />
          </section>
        )
      ) : error ? (
        <LoadError error={error} onRetry={refetch} />
      ) : (
        <Skeleton className='h-48 w-full' />
      )}
    </div>
  )
}

function History({ vehicle, customer, workOrders }: VehicleHistory) {
  const { data: me } = useSuspenseQuery(meQuery)
  const [editing, setEditing] = useState<'customer' | 'vehicle' | null>(null)
  const { data: todays = [] } = useQuery(appointmentsQuery(today()))
  const expected = todays.find(
    (a) => a.vehicleId === vehicle.id && a.status === 'expected'
  )
  const { appointment: appointmentDay } = Route.useSearch()
  const navigate = useNavigate()
  const setAppointmentDay = (appointment?: string) =>
    navigate({
      to: '/vehicles/$plate',
      params: { plate: vehicle.plate },
      search: { appointment },
      replace: true,
    })
  const close = () => setEditing(null)
  const vehicleName = [vehicle.brand, vehicle.model, vehicle.year]
    .filter(Boolean)
    .join(' ')
  return (
    <>
      <section className='flex flex-wrap items-center justify-between gap-3'>
        <div>
          <Link
            to='/customers/$id'
            params={{ id: customer.id }}
            className='-my-2 inline-flex min-h-11 items-center text-xl font-semibold break-words underline-offset-4 hover:underline'
          >
            {customer.fullName}
          </Link>
          {vehicleName && (
            <p className='text-muted-foreground'>{vehicleName}</p>
          )}
          {me.role !== 'mechanic' && (
            <Link
              to='/accounts/$customerId'
              params={{ customerId: customer.id }}
              className='inline-flex h-11 items-center font-medium text-primary underline underline-offset-4'
            >
              Hesabını gör
            </Link>
          )}
        </div>
        {customer.phone && <PhoneButton phone={customer.phone} />}
      </section>
      {customer.note && (
        <p className='break-words whitespace-pre-line'>{customer.note}</p>
      )}
      {editing === 'customer' && (
        <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
          <CustomerForm customer={customer} onDone={close} onCancel={close} />
        </div>
      )}
      {editing === 'vehicle' && (
        <div className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
          <VehicleForm
            plate={vehicle.plate}
            current={{ vehicle, customer }}
            submitLabel='Kaydet'
            onDone={(saved) => {
              close()
              navigate({
                to: '/vehicles/$plate',
                params: { plate: saved.plate },
                replace: true,
              })
            }}
            onCancel={close}
          />
        </div>
      )}
      {editing === null && appointmentDay && (
        <section className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
          <h2 className='text-lg font-semibold'>Randevu ver</h2>
          <AppointmentForm
            vehicleId={vehicle.id}
            day={appointmentDay}
            onDone={({ scheduledOn }) =>
              navigate({ to: '/appointments', search: { day: scheduledOn } })
            }
            onCancel={() => setAppointmentDay()}
          />
        </section>
      )}
      {editing === null && !appointmentDay && (
        <>
          {/* Randevu varken iş emri elle açılırsa randevu "bekleniyor" kalırdı, bu yüzden tek yol gösterilir. */}
          {expected ? (
            <section className='space-y-3 rounded-xl border border-primary/40 bg-primary/5 p-4 sm:p-5'>
              <div>
                <h2 className='font-semibold'>
                  Bugün {expected.scheduledTime.slice(0, 5)} randevusu var
                </h2>
                <p className='break-words whitespace-pre-line'>
                  {expected.complaint}
                </p>
              </div>
              <ArrivedButton appointment={expected} />
            </section>
          ) : (
            <NewWorkOrder
              vehicleId={vehicle.id}
              // İş emirleri yeniden eskiye sıralı gelir.
              previousOdometerKm={
                workOrders.find((o) => o.odometerKm !== null)?.odometerKm ??
                null
              }
            />
          )}
          <div className='flex flex-wrap gap-3'>
            <Button
              variant='outline'
              className='h-11 grow bg-card sm:grow-0'
              onClick={() => setAppointmentDay(today())}
            >
              <CalendarPlus />
              Randevu ver
            </Button>
            <Button
              variant='outline'
              className='h-11 grow bg-card sm:grow-0'
              onClick={() => setEditing('customer')}
            >
              <Pencil />
              Müşteriyi düzelt
            </Button>
            <Button
              variant='outline'
              className='h-11 grow bg-card sm:grow-0'
              onClick={() => setEditing('vehicle')}
            >
              <Pencil />
              Aracı düzelt
            </Button>
          </div>
        </>
      )}
      {editing === null && !appointmentDay && (
        <NextService
          vehicle={vehicle}
          lastOdometerKm={
            workOrders.find((o) => o.odometerKm !== null)?.odometerKm ?? null
          }
        />
      )}
      <section className='space-y-3'>
        <h2 className='text-lg font-semibold'>Yapılan işler</h2>
        {workOrders.length === 0 && (
          <p className='text-muted-foreground'>
            Bu araca henüz iş emri açılmamış.
          </p>
        )}
        {workOrders.map((order) => (
          <WorkOrderCard
            key={order.id}
            order={order}
            // Araç satıldıysa eski işin kime yapıldığı görünsün.
            previousOwner={
              order.customerId === customer.id ? null : order.customerName
            }
          />
        ))}
      </section>
    </>
  )
}

function NewWorkOrder({
  vehicleId,
  previousOdometerKm,
}: {
  vehicleId: string
  previousOdometerKm: number | null
}) {
  const [creating, setCreating] = useState(false)
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const create = useMutation({
    mutationFn: (values: WorkOrderValues) =>
      api<WorkOrder>('/work-orders', {
        method: 'POST',
        body: { vehicleId, ...values },
      }),
    onSuccess: (order) => {
      queryClient.setQueryData(['work-orders', order.id], order)
      queryClient.invalidateQueries({ queryKey: ['work-orders'] })
      queryClient.invalidateQueries({ queryKey: ['vehicle-history'] })
      queryClient.invalidateQueries({ queryKey: ['customers'] })
      navigate({ to: '/work-orders/$id', params: { id: order.id } })
    },
  })

  return creating ? (
    <WorkOrderForm
      previousOdometerKm={previousOdometerKm}
      submitLabel='İş emrini aç'
      pending={create.isPending}
      error={create.error}
      onSubmit={create.mutate}
      onCancel={() => setCreating(false)}
    />
  ) : (
    <Button
      className='h-12 w-full text-base sm:w-auto sm:px-8'
      onClick={() => setCreating(true)}
    >
      Yeni iş emri
    </Button>
  )
}

function WorkOrderCard({
  order,
  previousOwner,
}: {
  order: WorkOrder
  previousOwner: string | null
}) {
  const details = [
    formatDate(order.createdAt),
    order.odometerKm !== null && `${formatNumber(order.odometerKm)} km`,
    order.assignedUserName,
  ].filter(Boolean)

  return (
    <article className='rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
      <div className='flex items-start justify-between gap-3'>
        <h3 className='min-w-0 font-semibold break-words'>
          <Link
            to='/work-orders/$id'
            params={{ id: order.id }}
            className='text-primary underline underline-offset-4'
          >
            {order.complaint}
          </Link>
        </h3>
        <StatusBadge status={order.status} />
      </div>
      <p className='mt-1 text-sm text-muted-foreground'>{details.join(', ')}</p>
      {order.diagnosis && (
        <p className='mt-1 break-words whitespace-pre-line'>
          Tespit: {order.diagnosis}
        </p>
      )}
      {previousOwner && (
        <p className='mt-1 text-sm'>O zamanki sahibi: {previousOwner}</p>
      )}
      {order.items.length > 0 && (
        <table className='mt-4 w-full'>
          <caption className='sr-only'>Parça ve işçilikler</caption>
          <thead className='sr-only'>
            <tr>
              <th>Açıklama</th>
              <th>Tutar</th>
            </tr>
          </thead>
          <tbody className='divide-y border-y'>
            {order.items.map((item) => (
              <tr key={item.id}>
                <td className='py-2 pr-3 break-words'>
                  {item.description}
                  {item.quantity !== 1 && (
                    <span className='block text-sm text-muted-foreground tabular-nums'>
                      {formatNumber(item.quantity)} ×{' '}
                      {formatMoney(item.unitPrice)}
                    </span>
                  )}
                </td>
                <td className='py-2 text-right align-top whitespace-nowrap tabular-nums'>
                  {formatMoney(item.total)}
                </td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr className='font-semibold'>
              <th scope='row' className='pt-3 text-left'>
                Toplam
              </th>
              <td className='pt-3 text-right tabular-nums'>
                {formatMoney(order.total)}
              </td>
            </tr>
          </tfoot>
        </table>
      )}
    </article>
  )
}
