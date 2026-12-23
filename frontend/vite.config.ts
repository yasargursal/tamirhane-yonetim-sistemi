import path from 'path'
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { tanstackRouter } from '@tanstack/router-plugin/vite'

export default defineConfig({
  plugins: [
    // src/routes içindeki dosyalardan adresleri üretir (routeTree.gen.ts)
    tanstackRouter({ target: 'react', autoCodeSplitting: true }),
    react(),
    tailwindcss(),
  ],
  resolve: {
    alias: { '@': path.resolve(import.meta.dirname, './src') },
  },
  server: {
    // Tarayıcı yalnızca bu adresi görür, /api istekleri API'ye aktarılır.
    // Böylece oturum çerezi için CORS ayarı gerekmez.
    proxy: { '/api': process.env.API_URL ?? 'http://localhost:5154' },
  },
})
