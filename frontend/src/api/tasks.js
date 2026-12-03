import { request } from './client.js'

export function getTasks({ status = '', overdue = false } = {}) {
  const filters = new URLSearchParams()
  if (status) filters.set('status', status)
  if (overdue) filters.set('overdue', 'true')
  const query = filters.toString()
  return request(query ? `/api/tasks?${query}` : '/api/tasks')
}

export function getTask(id) {
  return request(`/api/tasks/${encodeURIComponent(id)}`)
}

export function createTask(body) {
  return request('/api/tasks', { method: 'POST', body })
}

export function getServiceAccounts() {
  return request('/api/service-accounts')
}
