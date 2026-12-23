import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { roleNames } from '@/lib/roles'
import { type User, type UserRole } from '@/lib/types'
import { ErrorMessage } from '@/components/error-message'
import {
  ChoiceField,
  FormActions,
  TextField,
  type Choice,
} from '@/components/field'

const roles: Choice<UserRole>[] = (
  ['mechanic', 'cashier', 'owner'] as const
).map((value) => ({ value, label: roleNames[value] }))

/** user verilirse bilgilerini düzeltir, verilmezse yeni kullanıcı ekler. */
export function UserForm({
  user,
  isSelf = false,
  onClose,
}: {
  user?: User
  isSelf?: boolean
  onClose: () => void
}) {
  const [fullName, setFullName] = useState(user?.fullName ?? '')
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState<UserRole>(user?.role ?? 'mechanic')
  const [isActive, setIsActive] = useState(user?.isActive ?? true)
  const [showErrors, setShowErrors] = useState(false)
  const queryClient = useQueryClient()

  const save = useMutation({
    mutationFn: () =>
      user
        ? api(`/users/${user.id}`, {
            method: 'PATCH',
            // Boş şifre "değiştirme" demektir.
            body: { fullName, role, isActive, password: password || null },
          })
        : api('/users', {
            method: 'POST',
            body: { fullName, username, password, role },
          }),
    onSuccess: async () => {
      const keys = ['users', 'assignees', ...(isSelf ? ['me'] : [])]
      await Promise.all(
        keys.map((key) => queryClient.invalidateQueries({ queryKey: [key] }))
      )
      onClose()
    },
  })

  const errors = {
    fullName: !fullName.trim() && 'Adını yaz.',
    username:
      !user &&
      !/^[a-z0-9._-]+$/.test(username) &&
      'Küçük harf ve rakam kullan. Boşluk ve Türkçe harf olmaz.',
    password:
      (!user || password !== '') &&
      password.length < 8 &&
      'Şifre en az 8 karakter olmalı.',
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    setShowErrors(true)
    if (!Object.values(errors).some(Boolean)) save.mutate()
  }

  return (
    <form
      onSubmit={submit}
      noValidate
      className='space-y-5 rounded-xl border bg-card p-4 shadow-xs sm:p-5'
    >
      <h2 className='text-lg font-semibold'>
        {user ? user.username : 'Yeni kullanıcı'}
      </h2>
      <TextField
        label='Ad soyad'
        value={fullName}
        onChange={(e) => setFullName(e.target.value)}
        maxLength={100}
        error={showErrors && errors.fullName}
      />
      {!user && (
        <TextField
          label='Kullanıcı adı'
          value={username}
          onChange={(e) => setUsername(e.target.value.trim())}
          maxLength={50}
          autoCapitalize='none'
          autoCorrect='off'
          spellCheck={false}
          error={showErrors && errors.username}
        />
      )}
      {/* Açık yazılır: patron bu şifreyi çalışanına söyleyecek. */}
      <TextField
        label={user ? 'Yeni şifre (değişmeyecekse boş bırak)' : 'Şifre'}
        value={password}
        onChange={(e) => setPassword(e.target.value)}
        maxLength={128}
        autoCapitalize='none'
        autoCorrect='off'
        spellCheck={false}
        error={showErrors && errors.password}
      />
      {isSelf ? (
        password && (
          <p className='text-sm text-muted-foreground'>
            Kendi şifreni değiştirince yeniden giriş yapman gerekir.
          </p>
        )
      ) : (
        <>
          <ChoiceField
            label='Görevi'
            choices={roles}
            value={role}
            onChange={setRole}
          />
          {user && (
            <ChoiceField
              label='Hesap'
              choices={[
                { value: 'open', label: 'Açık' },
                { value: 'closed', label: 'Kapalı' },
              ]}
              value={isActive ? 'open' : 'closed'}
              onChange={(value) => setIsActive(value === 'open')}
            />
          )}
        </>
      )}
      {save.error && <ErrorMessage>{save.error.message}</ErrorMessage>}
      <FormActions
        submitLabel={user ? 'Kaydet' : 'Kullanıcıyı ekle'}
        pending={save.isPending}
        onCancel={onClose}
      />
    </form>
  )
}
