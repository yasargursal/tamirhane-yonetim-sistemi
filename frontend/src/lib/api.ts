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
  options: { method?: string; body?: unknown; idempotencyKey?: string } = {}
): Promise<T> {
  let response: Response
  try {
    response = await fetch(`/api${path}`, {
      method: options.method ?? 'GET',
      headers: {
        ...(options.body !== undefined && {
          'Content-Type': 'application/json',
        }),
        ...(options.idempotencyKey && {
          'Idempotency-Key': options.idempotencyKey,
        }),
      },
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

/** Tek seferlik anahtar. crypto.randomUUID yalnızca HTTPS'te var, Wi-Fi'dan denerken de çalışsın diye elle üretilir. */
export function newIdempotencyKey(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(16))
  bytes[6] = (bytes[6] & 0x0f) | 0x40
  bytes[8] = (bytes[8] & 0x3f) | 0x80
  const hex = Array.from(bytes, (b) => b.toString(16).padStart(2, '0')).join('')
  return hex.replace(/^(.{8})(.{4})(.{4})(.{4})(.{12})$/, '$1-$2-$3-$4-$5')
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
