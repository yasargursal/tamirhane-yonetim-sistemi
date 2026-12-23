import {
  useMutation,
  useQueryClient,
  useSuspenseQuery,
} from '@tanstack/react-query'
import {
  Link,
  Outlet,
  createFileRoute,
  redirect,
  useLocation,
  useNavigate,
} from '@tanstack/react-router'
import { LogOut, UserRound, Users } from 'lucide-react'
import { ApiError, api } from '@/lib/api'
import { meQuery } from '@/lib/queries'
import { roleNames } from '@/lib/roles'
import { Button } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'

/** Bu dosyanın altındaki her sayfa giriş ister. Asıl kontrol yine API'dedir, burası yalnızca yönlendirir. */
export const Route = createFileRoute('/_authenticated')({
  beforeLoad: async ({ context, location }) => {
    try {
      await context.queryClient.ensureQueryData(meQuery)
    } catch (error) {
      if (error instanceof ApiError && error.status === 401)
        throw redirect({ to: '/sign-in', search: { redirect: location.href } })
      throw error
    }
  },
  component: Layout,
})

const sections = [
  { to: '/', label: 'Araçlar', match: ['/', '/vehicles', '/work-orders'] },
  { to: '/parts', label: 'Stok', match: ['/parts'] },
  { to: '/accounts', label: 'Borçlar', match: ['/accounts'] },
] as const

function Layout() {
  const pathname = useLocation({ select: (location) => location.pathname })
  const { data: me } = useSuspenseQuery(meQuery)
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const logout = useMutation({
    mutationFn: () => api('/auth/logout', { method: 'POST' }),
    onSuccess: async () => {
      await navigate({ to: '/sign-in' })
      queryClient.clear()
    },
  })

  return (
    <>
      <header className='bg-card'>
        <div className='mx-auto flex h-14 max-w-3xl items-center justify-between gap-3 px-4'>
          <Link to='/' className='truncate font-semibold'>
            {me.shopName}
          </Link>
          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button variant='ghost' className='h-11 min-w-0'>
                <UserRound />
                <span className='truncate'>{me.fullName}</span>
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align='end' className='min-w-44'>
              <DropdownMenuLabel className='font-normal text-muted-foreground'>
                {roleNames[me.role]}
              </DropdownMenuLabel>
              <DropdownMenuSeparator />
              {me.role === 'owner' && (
                <DropdownMenuItem asChild className='h-11 text-base'>
                  <Link to='/users'>
                    <Users />
                    Kullanıcılar
                  </Link>
                </DropdownMenuItem>
              )}
              <DropdownMenuItem
                className='h-11 text-base'
                onSelect={() => logout.mutate()}
              >
                <LogOut />
                Çıkış yap
              </DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>
        </div>
      </header>
      <nav aria-label='Bölümler' className='border-b bg-card'>
        <div className='mx-auto flex max-w-3xl px-2'>
          {sections.map(({ to, label, match }) => {
            // Usta borçları göremez, API de reddeder.
            if (to === '/accounts' && me.role === 'mechanic') return null
            const active = match.some(
              (prefix) =>
                pathname === prefix ||
                (prefix !== '/' && pathname.startsWith(prefix + '/'))
            )
            return (
              <Link
                key={to}
                to={to}
                aria-current={active ? 'page' : undefined}
                className='flex h-12 items-center border-b-[3px] border-transparent px-4 font-medium text-muted-foreground aria-[current=page]:border-primary aria-[current=page]:text-foreground'
              >
                {label}
              </Link>
            )
          })}
        </div>
      </nav>
      {logout.error && (
        <p role='alert' className='bg-destructive p-2 text-center text-white'>
          Çıkış yapılamadı. {logout.error.message}
        </p>
      )}
      <main className='mx-auto max-w-3xl px-4 py-6 sm:py-10'>
        <Outlet />
      </main>
    </>
  )
}
