import { shallowRef } from 'vue'
import { ApiError, request } from '../api/client.js'

export const currentUser = shallowRef(null)
let checked = false

export async function restoreSession() {
  if (checked) return
  checked = true
  try {
    currentUser.value = await request('/api/auth/me', { notifyUnauthorized: false })
  } catch (error) {
    currentUser.value = null
    if (!(error instanceof ApiError && error.status === 401)) checked = false
  }
}

export async function login(credentials) {
  currentUser.value = await request('/api/auth/login', {
    method: 'POST',
    body: credentials,
    notifyUnauthorized: false,
  })
  checked = true
}

export function clearSession() {
  currentUser.value = null
  checked = true
}

export async function logout() {
  try {
    await request('/api/auth/logout', { method: 'POST', notifyUnauthorized: false })
  } catch (error) {
    if (!(error instanceof ApiError && error.status === 401)) throw error
  }
  clearSession()
}
