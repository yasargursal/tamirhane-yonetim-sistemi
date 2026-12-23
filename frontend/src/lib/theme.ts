import { useState } from 'react'

const KEY = 'theme'

/** Tema <html> üzerindeki "dark" sınıfıyla değişir. Sayfa açılırken index.html içindeki küçük betik uygular. */
export function useTheme() {
  const [dark, setDark] = useState(() =>
    document.documentElement.classList.contains('dark')
  )

  function toggle() {
    const next = !dark
    document.documentElement.classList.toggle('dark', next)
    try {
      localStorage.setItem(KEY, next ? 'dark' : 'light')
    } catch {
      // Gizli sekmede kayıt kapalı olabilir. Tema yine değişir, yalnızca hatırlanmaz.
    }
    setDark(next)
  }

  return { dark, toggle }
}
