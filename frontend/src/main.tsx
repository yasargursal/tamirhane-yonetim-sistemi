import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import {
  QueryCache,
  QueryClient,
  QueryClientProvider,
} from '@tanstack/react-query'
import { RouterProvider, createRouter } from '@tanstack/react-router'
import { ApiError } from '@/lib/api'
import { routeTree } from './routeTree.gen'
import './styles/index.css'

const queryClient = new QueryClient({
  queryCache: new QueryCache({
    // Oturum başka bir ekrandayken düşerse giriş ekranına dön.
    // "me" sorgusunun 401'ini _authenticated.tsx ele alır; burada da işlenirse sonsuz döngü olur.
    onError: (error, query) => {
      if (query.queryKey[0] === 'me') return
      if (!(error instanceof ApiError) || error.status !== 401) return
      queryClient.removeQueries({ queryKey: ['me'] })
      router.invalidate()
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
    </QueryClientProvider>
  </StrictMode>
)
