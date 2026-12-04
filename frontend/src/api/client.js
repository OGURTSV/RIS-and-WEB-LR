export class ApiError extends Error {
  constructor(status, message, fieldErrors = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

export class NetworkError extends Error {
  constructor() {
    super('Нет связи с сервером')
    this.name = 'NetworkError'
  }
}

function apiUrl(path) {
  const base = new URL(import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000')
  const pageHost = window.location.hostname
  const loopbackHosts = ['localhost', '127.0.0.1']
  // Cookie SameSite работает между портами одного loopback-хоста.
  if (loopbackHosts.includes(pageHost) && loopbackHosts.includes(base.hostname)) {
    base.hostname = pageHost
  }
  return new URL(path, base)
}

export async function request(path, { method = 'GET', body, notifyUnauthorized = true } = {}) {
  let response
  try {
    response = await fetch(apiUrl(path), {
      method,
      credentials: 'include',
      cache: 'no-store',
      headers: body === undefined ? {} : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new NetworkError()
  }

  const data = await response.json().catch(() => null)
  if (response.status === 401 && notifyUnauthorized) {
    window.dispatchEvent(new Event('risk-tasks:session-ended'))
  }
  if (!response.ok) {
    throw new ApiError(response.status, data?.detail ?? data?.title ?? `HTTP ${response.status}`, data?.errors)
  }
  return data
}

export function errorMessage(error) {
  if (error instanceof NetworkError) return 'Нет связи с сервером. Проверьте подключение.'
  if (!(error instanceof ApiError)) return 'Непредвиденная ошибка.'
  if (error.status === 400) return 'Проверьте поля: сервер не принял данные.'
  if (error.status === 401) return 'Войдите в систему.'
  if (error.status === 403) return 'У вашей роли нет доступа к этому действию.'
  if (error.status === 404) return 'Запись не найдена.'
  if (error.status === 502 || error.status === 503) return 'Нет связи с сервером. Проверьте подключение.'
  if (error.status >= 500) return 'Сервер не смог обработать запрос. Попробуйте позже.'
  return error.message
}
