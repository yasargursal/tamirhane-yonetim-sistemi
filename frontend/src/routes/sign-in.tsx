import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { createFileRoute, useRouter } from '@tanstack/react-router'
import { api } from '@/lib/api'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { ErrorMessage } from '@/components/error-message'
import { PasswordInput } from '@/components/password-input'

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

  const login = useMutation({
    mutationFn: () =>
      api('/auth/login', { method: 'POST', body: { username, password } }),
    onSuccess: () => {
      // Önceki kullanıcıdan kalan hiçbir veri görünmesin.
      queryClient.clear()
      router.history.push(redirect ?? '/')
    },
  })

  function submit(event: FormEvent) {
    event.preventDefault()
    login.mutate()
  }

  return (
    <main className='mx-auto flex min-h-svh max-w-sm flex-col justify-center gap-8 p-4'>
      <div className='space-y-1'>
        <h1 className='text-3xl font-bold'>Tamirhane</h1>
        <p className='text-muted-foreground'>
          Devam etmek için hesabınla giriş yap.
        </p>
      </div>
      <form onSubmit={submit} className='space-y-5'>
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
