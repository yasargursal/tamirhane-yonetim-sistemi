import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'
import { isoDate } from '@/lib/format'
import { activityQuery, usersQuery, type ActivityFilter } from '@/lib/queries'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorMessage, LoadError } from '@/components/error-message'
import { SelectField, TextField } from '@/components/field'
import { ActivityList } from '@/features/activity/activity-list'
import { topics, type Topic } from '@/features/activity/describe'

type Search = { topic?: Topic; user?: string; from?: string; to?: string }

// Filtre adreste durur: bir kayda girip geri dönünce seçim kaybolmaz.
export const Route = createFileRoute('/_authenticated/activity')({
  component: ActivityPage,
  validateSearch: (search): Search => ({
    topic: Object.keys(topics).includes(String(search.topic))
      ? (search.topic as Topic)
      : undefined,
    user: typeof search.user === 'string' ? search.user : undefined,
    from: isoDate(search.from),
    to: isoDate(search.to),
  }),
})

function ActivityPage() {
  const search = Route.useSearch()
  const navigate = Route.useNavigate()
  const { data: users = [] } = useQuery(usersQuery)
  const filter: ActivityFilter = {
    entities: search.topic ? [...topics[search.topic].entities] : [],
    userId: search.user,
    from: search.from,
    to: search.to,
  }
  const query = useInfiniteQuery(activityQuery(filter))
  const entries = query.data?.pages.flat()
  const change = (values: Search) =>
    navigate({ search: (prev) => ({ ...prev, ...values }), replace: true })

  return (
    <div className='space-y-6'>
      <div>
        <h1 className='text-2xl font-semibold tracking-tight'>İşlem kaydı</h1>
        <p className='text-muted-foreground'>
          Kim, neyi, ne zaman değiştirdi. Bu sayfayı yalnızca patron görür.
        </p>
      </div>
      <div className='grid grid-cols-2 gap-3 lg:grid-cols-4'>
        <SelectField
          label='Konu'
          value={search.topic ?? ''}
          onChange={(e) =>
            change({ topic: (e.target.value || undefined) as Topic })
          }
        >
          <option value=''>Hepsi</option>
          {Object.entries(topics).map(([value, { label }]) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </SelectField>
        <SelectField
          label='Kişi'
          value={search.user ?? ''}
          onChange={(e) => change({ user: e.target.value || undefined })}
        >
          <option value=''>Herkes</option>
          {users.map((user) => (
            <option key={user.id} value={user.id}>
              {user.fullName}
            </option>
          ))}
        </SelectField>
        <TextField
          label='İlk gün'
          type='date'
          value={search.from ?? ''}
          max={search.to}
          onChange={(e) => change({ from: e.target.value || undefined })}
        />
        <TextField
          label='Son gün'
          type='date'
          value={search.to ?? ''}
          min={search.from}
          onChange={(e) => change({ to: e.target.value || undefined })}
        />
      </div>
      {!entries && query.error ? (
        <LoadError error={query.error} onRetry={query.refetch} />
      ) : !entries ? (
        <Skeleton className='h-40 w-full' />
      ) : entries.length === 0 ? (
        <p className='text-muted-foreground'>
          {Object.values(search).some(Boolean)
            ? 'Bu seçime uyan işlem yok.'
            : 'Henüz kayıtlı işlem yok. Yapılan işlemler bundan sonra burada görünür.'}
        </p>
      ) : (
        <>
          <ActivityList entries={entries} />
          {query.isFetchNextPageError && (
            <ErrorMessage>{query.error?.message}</ErrorMessage>
          )}
          {query.hasNextPage && (
            <Button
              variant='outline'
              className='h-12 w-full bg-card text-base'
              disabled={query.isFetchingNextPage}
              onClick={() => query.fetchNextPage()}
            >
              {query.isFetchingNextPage
                ? 'Yükleniyor…'
                : 'Daha eskileri göster'}
            </Button>
          )}
        </>
      )}
    </div>
  )
}
