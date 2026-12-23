import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import {
  MutationCache,
  QueryCache,
  QueryClient,
  QueryClientProvider,
} from '@tanstack/react-query'
import { RouterProvider, createRouter } from '@tanstack/react-router'
import { toast } from 'sonner'
import { ApiError } from '@/lib/api'
import { Toaster } from '@/components/ui/sonner'
import { routeTree } from './routeTree.gen'
import './styles/index.css'

/** Oturum başka bir ekrandayken düşerse giriş ekranına dön. */
function handleSessionEnd(error: Error) {
  if (!(error instanceof ApiError) || error.status !== 401) return
  const { pathname, href } = router.state.location
  if (pathname === '/sign-in') return // hatalı şifre de 401'dir
  // Eski veriler burada silinmez, açık ekran hâlâ kullanıyor. Yeni girişte hepsi temizlenir.
  router.navigate({ to: '/sign-in', search: { redirect: href } })
}

const queryClient = new QueryClient({
  mutationCache: new MutationCache({
    onError: handleSessionEnd,
    // Yeni yazılan formda unutulmasın diye bildirim burada verilir. İstemeyen işlem meta ile kapatır.
    onSuccess: (_data, _variables, _result, mutation) => {
      if (!mutation.meta?.silent) toast.success('Kaydedildi')
    },
  }),
  queryCache: new QueryCache({
    // "me" sorgusunun 401'ini _authenticated.tsx ele alır; burada da işlenirse sonsuz döngü olur.
    onError: (error, query) => {
      if (query.queryKey[0] !== 'me') handleSessionEnd(error)
    },
  }),
  defaultOptions: {
    queries: {
      staleTime: 10_000,
      // 4xx yanıtları tekrar denemekle düzelmez, yalnızca bağlantı ve sunucu hatalarını dene.
      retry: (count, error) =>
        count < 2 &&
        !(
          error instanceof ApiError &&
          error.status >= 400 &&
          error.status < 500
        ),
    },
  },
})

const router = createRouter({ routeTree, context: { queryClient } })

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
      <Toaster />
    </QueryClientProvider>
  </StrictMode>
)
