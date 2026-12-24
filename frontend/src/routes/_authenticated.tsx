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
import {
  Boxes,
  BellRing,
  CalendarDays,
  CarFront,
  ChartNoAxesColumn,
  ContactRound,
  ReceiptText,
  ScrollText,
  LogOut,
  Moon,
  Sun,
  Users,
} from 'lucide-react'
import { ApiError, api } from '@/lib/api'
import { meQuery } from '@/lib/queries'
import { roleNames } from '@/lib/roles'
import { useTheme } from '@/lib/theme'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { Logo } from '@/components/logo'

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
  {
    to: '/',
    label: 'Araçlar',
    icon: CarFront,
    match: ['/', '/vehicles', '/work-orders'],
  },
  {
    to: '/appointments',
    label: 'Randevular',
    icon: CalendarDays,
    match: ['/appointments'],
    desktopOnly: true,
  },
  {
    to: '/reminders',
    label: 'Bakım',
    icon: BellRing,
    match: ['/reminders'],
    desktopOnly: true,
  },
  {
    to: '/customers',
    label: 'Müşteriler',
    icon: ContactRound,
    match: ['/customers'],
  },
  {
    to: '/parts',
    label: 'Stok',
    icon: Boxes,
    match: ['/parts', '/suppliers', '/purchase-orders'],
  },
  {
    to: '/accounts',
    label: 'Borçlar',
    icon: ReceiptText,
    match: ['/accounts'],
  },
  {
    to: '/summary',
    label: 'Özet',
    icon: ChartNoAxesColumn,
    match: ['/summary'],
  },
] as const

function initials(name: string) {
  const words = name.trim().split(/\s+/)
  return [words[0], words.length > 1 ? words[words.length - 1] : '']
    .map((word) => word.charAt(0).toLocaleUpperCase('tr'))
    .join('')
}

function Layout() {
  const pathname = useLocation({ select: (location) => location.pathname })
  const { data: me } = useSuspenseQuery(meQuery)
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const theme = useTheme()
  const logout = useMutation({
    meta: { silent: true },
    mutationFn: () => api('/auth/logout', { method: 'POST' }),
    onSuccess: async () => {
      await navigate({ to: '/sign-in' })
      queryClient.clear()
    },
  })

  return (
    <div className='md:flex'>
      {/* Telefonda üst çubuk, geniş ekranda sol menü. */}
      <header className='sticky top-0 z-20 flex h-14 items-center justify-between gap-3 border-b bg-card px-4 md:h-svh md:w-60 md:shrink-0 md:flex-col md:items-stretch md:justify-start md:gap-6 md:border-r md:border-b-0 md:p-4 print:hidden'>
        <Link to='/' className='flex min-w-0 items-center gap-2.5'>
          <Logo />
          <span className='truncate font-semibold'>{me.shopName}</span>
        </Link>
        {/* Telefonda ekranın altında durur, başparmakla kolay ulaşılır. */}
        <nav
          aria-label='Bölümler'
          className='fixed inset-x-0 bottom-0 flex border-t bg-card pb-[env(safe-area-inset-bottom)] md:static md:flex-1 md:flex-col md:gap-1 md:border-t-0 md:pb-0'
        >
          {sections.map(({ to, label, icon: Icon, match, ...section }) => {
            // Usta borçları göremez, API de reddeder.
            if (to === '/accounts' && me.role === 'mechanic') return null
            if (to === '/summary' && me.role !== 'owner') return null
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
                className={cn(
                  'flex h-16 flex-1 flex-col items-center justify-center gap-1 text-xs font-medium text-muted-foreground hover:text-foreground aria-[current=page]:font-semibold aria-[current=page]:text-primary md:h-11 md:flex-none md:flex-row md:justify-start md:gap-3 md:rounded-lg md:px-3 md:text-sm md:hover:bg-accent/60 md:aria-[current=page]:bg-primary/10',
                  // Telefonda alt menü dolu, bunlara Araçlar sayfasından ulaşılır.
                  'desktopOnly' in section && 'hidden md:flex'
                )}
              >
                <Icon
                  className={cn(
                    'size-6 md:size-5',
                    active && 'fill-primary/20'
                  )}
                  strokeWidth={active ? 2 : 1.75}
                />
                {label}
              </Link>
            )
          })}
        </nav>
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button
              variant='ghost'
              className='-mr-2 h-11 min-w-0 gap-2.5 px-2 md:mr-0 md:justify-start'
            >
              <span
                aria-hidden
                className='flex size-8 shrink-0 items-center justify-center rounded-full bg-primary/10 text-xs font-semibold text-primary'
              >
                {initials(me.fullName)}
              </span>
              <span className='truncate'>{me.fullName}</span>
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align='end' className='min-w-44'>
            <DropdownMenuLabel className='font-normal text-muted-foreground'>
              {roleNames[me.role]}
            </DropdownMenuLabel>
            <DropdownMenuSeparator />
            {me.role === 'owner' && (
              <>
                <DropdownMenuItem asChild className='h-11 text-base'>
                  <Link to='/users'>
                    <Users />
                    Kullanıcılar
                  </Link>
                </DropdownMenuItem>
                <DropdownMenuItem asChild className='h-11 text-base'>
                  <Link to='/activity'>
                    <ScrollText />
                    İşlem kaydı
                  </Link>
                </DropdownMenuItem>
              </>
            )}
            <DropdownMenuItem
              className='h-11 text-base'
              onSelect={theme.toggle}
            >
              {theme.dark ? <Sun /> : <Moon />}
              {theme.dark ? 'Açık tema' : 'Koyu tema'}
            </DropdownMenuItem>
            <DropdownMenuItem
              className='h-11 text-base'
              onSelect={() => logout.mutate()}
            >
              <LogOut />
              Çıkış yap
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </header>
      <div className='min-w-0 flex-1'>
        {logout.error && (
          <p role='alert' className='bg-destructive p-2 text-center text-white'>
            Çıkış yapılamadı. {logout.error.message}
          </p>
        )}
        <main className='mx-auto max-w-5xl px-4 pt-6 pb-28 md:px-8 md:py-8 print:max-w-none print:p-0'>
          <Outlet />
        </main>
      </div>
    </div>
  )
}
