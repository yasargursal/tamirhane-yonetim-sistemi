import { type QueryClient } from '@tanstack/react-query'
import {
  Link,
  Outlet,
  createRootRouteWithContext,
  useRouter,
} from '@tanstack/react-router'
import { LoadError } from '@/components/error-message'

export const Route = createRootRouteWithContext<{ queryClient: QueryClient }>()(
  {
    component: Outlet,
    errorComponent: RootError,
    notFoundComponent: () => (
      <main className='mx-auto max-w-3xl space-y-3 p-4 pt-12'>
        <h1 className='text-2xl font-semibold tracking-tight'>
          Sayfa bulunamadı
        </h1>
        <Link to='/' className='font-medium text-primary underline'>
          Ana sayfaya dön
        </Link>
      </main>
    ),
  }
)

function RootError({ error }: { error: unknown }) {
  const router = useRouter()
  return (
    <main className='mx-auto max-w-3xl p-4 pt-12'>
      <LoadError error={error} onRetry={() => router.invalidate()} />
    </main>
  )
}
