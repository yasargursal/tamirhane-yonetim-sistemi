/** Kullanıcıya gösterilebilecek hata. status 0 ise sunucuya hiç ulaşılamadı. */
export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

export async function api<T>(
  path: string,
  options: { method?: string; body?: unknown } = {}
): Promise<T> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, {
      method: options.method ?? 'GET',
      headers:
        options.body === undefined
          ? undefined
          : { 'Content-Type': 'application/json' },
      body:
        options.body === undefined ? undefined : JSON.stringify(options.body),
    })
  } catch {
    throw new ApiError(0, 'Sunucuya ulaşılamıyor. Bağlantını kontrol et.')
  }

  const text = await response.text()
  if (!response.ok)
    throw new ApiError(response.status, errorMessage(response.status, text))
  return (text ? JSON.parse(text) : undefined) as T
}

function errorMessage(status: number, text: string): string {
  if (status === 429)
    return 'Çok fazla deneme yapıldı. Bir dakika sonra yeniden dene.'
  if (status === 403) return 'Bu işlem için yetkin yok.'
  try {
    // API kendi mesajlarını ProblemDetails biçiminde "detail" alanında gönderir.
    const detail = (JSON.parse(text) as { detail?: string }).detail
    if (detail && status < 500) return detail
  } catch {
    // Yanıt JSON değilse aşağıdaki genel mesaj gösterilir.
  }
  return 'İşlem tamamlanamadı. Yeniden dene.'
}
