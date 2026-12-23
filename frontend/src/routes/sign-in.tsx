import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createFileRoute, useRouter } from '@tanstack/react-router'
import { api } from '@/lib/api'
import { demoQuery } from '@/lib/queries'
import { roleNames } from '@/lib/roles'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ErrorMessage } from '@/components/error-message'
import { Logo } from '@/components/logo'
import { PasswordInput } from '@/components/password-input'

const demoUsers = [
  { username: 'patron', role: 'owner' },
  { username: 'kasiyer', role: 'cashier' },
  { username: 'usta', role: 'mechanic' },
] as const

export const Route = createFileRoute('/sign-in')({
  // Yalnızca site içi adreslere dönülür. "//baska-site.com" gibi bir bağlantı kabul edilmez.
  validateSearch: (search): { redirect?: string } =>
    typeof search.redirect === 'string' && /^\/(?![/\\])/.test(search.redirect)
      ? { redirect: search.redirect }
      : {},
  component: SignIn,
})

function SignIn() {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const { redirect } = Route.useSearch()
  const router = useRouter()
  const queryClient = useQueryClient()
  const demoPassword = useQuery(demoQuery).data?.password

  const login = useMutation({
    meta: { silent: true },
    mutationFn: (body: { username: string; password: string }) =>
      api('/auth/login', { method: 'POST', body }),
    onSuccess: () => {
      // Önceki kullanıcıdan kalan hiçbir veri görünmesin.
      queryClient.clear()
      router.history.push(redirect ?? '/')
    },
  })

  function submit(event: FormEvent) {
    event.preventDefault()
    login.mutate({ username, password })
  }

  return (
    <main className='flex min-h-svh flex-col items-center justify-center gap-6 p-4'>
      <div className='space-y-1 text-center'>
        <Logo className='mx-auto mb-4 size-14 rounded-xl' />
        <h1 className='text-2xl font-semibold tracking-tight'>Tamirhane</h1>
        <p className='text-muted-foreground'>
          Devam etmek için hesabınla giriş yap.
        </p>
      </div>
      {demoPassword && (
        <section className='w-full max-w-sm space-y-4 rounded-xl border bg-card p-5 shadow-sm sm:p-6'>
          <div className='space-y-1'>
            <h2 className='font-semibold'>Demoyu dene</h2>
            <p className='text-sm text-muted-foreground'>
              Bir rol seç, şifre gerekmez. Bütün veriler uydurmadır ve her gece
              silinir. Gerçek müşteri bilgisi yazma.
            </p>
          </div>
          <div className='grid grid-cols-3 gap-2'>
            {demoUsers.map((user) => (
              <Button
                key={user.username}
                variant='outline'
                className='h-12 bg-card text-base'
                disabled={login.isPending}
                onClick={() =>
                  login.mutate({
                    username: user.username,
                    password: demoPassword,
                  })
                }
              >
                {roleNames[user.role]}
              </Button>
            ))}
          </div>
        </section>
      )}
      <form
        onSubmit={submit}
        className='w-full max-w-sm space-y-5 rounded-xl border bg-card p-5 shadow-sm sm:p-6'
      >
        <div className='space-y-2'>
          <Label htmlFor='username'>Kullanıcı adı</Label>
          <Input
            id='username'
            className='h-12 bg-card md:text-base'
            value={username}
            onChange={(event) => setUsername(event.target.value)}
            autoComplete='username'
            autoCapitalize='none'
            autoCorrect='off'
            spellCheck={false}
            maxLength={50}
            required
          />
        </div>
        <div className='space-y-2'>
          <Label htmlFor='password'>Şifre</Label>
          <PasswordInput
            id='password'
            className='[&_input]:h-12 [&_input]:bg-card [&_input]:text-base'
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            autoComplete='current-password'
            maxLength={128}
            required
          />
        </div>
        {login.error && <ErrorMessage>{login.error.message}</ErrorMessage>}
        <Button
          type='submit'
          className='h-12 w-full text-base'
          disabled={login.isPending}
        >
          {login.isPending ? 'Giriş yapılıyor…' : 'Giriş yap'}
        </Button>
      </form>
    </main>
  )
}
