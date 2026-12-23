import { useState } from 'react'
import { useQuery, useSuspenseQuery } from '@tanstack/react-query'
import { createFileRoute } from '@tanstack/react-router'
import { Pencil, Plus } from 'lucide-react'
import { meQuery, usersQuery } from '@/lib/queries'
import { roleNames } from '@/lib/roles'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { LoadError } from '@/components/error-message'
import { UserForm } from '@/features/users/user-form'

export const Route = createFileRoute('/_authenticated/users')({
  component: UsersPage,
})

function UsersPage() {
  const { data: me } = useSuspenseQuery(meQuery)
  const { data: users, error, refetch } = useQuery(usersQuery)
  // Açık form: 'new' veya düzeltilen kullanıcının id'si
  const [editing, setEditing] = useState<string | null>(null)
  const close = () => setEditing(null)

  if (error) return <LoadError error={error} onRetry={refetch} />
  if (!users) return <Skeleton className='h-48 w-full' />

  return (
    <div className='space-y-6'>
      <div className='flex items-center justify-between gap-3'>
        <h1 className='text-2xl font-semibold tracking-tight'>Kullanıcılar</h1>
        {editing !== 'new' && (
          <Button className='h-11 text-base' onClick={() => setEditing('new')}>
            <Plus />
            Yeni kullanıcı
          </Button>
        )}
      </div>
      {editing === 'new' && <UserForm onClose={close} />}
      <ul className='space-y-3'>
        {users.map((user) => (
          <li key={user.id}>
            {editing === user.id ? (
              <UserForm
                user={user}
                isSelf={user.id === me.id}
                onClose={close}
              />
            ) : (
              <div className='flex items-center justify-between gap-3 rounded-xl border bg-card p-4 shadow-xs sm:p-5'>
                <div className='min-w-0'>
                  <p className='font-medium break-words'>{user.fullName}</p>
                  <p className='text-sm break-words text-muted-foreground'>
                    {[
                      roleNames[user.role],
                      user.username,
                      !user.isActive && 'hesabı kapalı',
                    ]
                      .filter(Boolean)
                      .join(', ')}
                  </p>
                </div>
                <Button
                  variant='outline'
                  className='h-11 bg-card'
                  aria-label={`${user.fullName} bilgilerini düzelt`}
                  onClick={() => setEditing(user.id)}
                >
                  <Pencil />
                  Düzelt
                </Button>
              </div>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}
