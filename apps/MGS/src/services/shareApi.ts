import { tokenStore } from '@aqlife/api-client'
import { apiConfiguration } from '@/services/api'

export type ShareContentType = 0 | 1 | 2
export type SharePlatform = 0 | 1 | 2 | 3 | 4 | 5 | 6
export type ShareBackupAccessMethod = 0 | 1 | 2

export interface ShareBackupSource {
  uid: string
  shareId: string
  accessMethod: ShareBackupAccessMethod
  backupUrl: string
  priority: number
  createdAt: string
  updatedAt: string
}

export interface ShareItem {
  uid: string
  title: string
  creator?: string | null
  contentType: ShareContentType
  platform: SharePlatform
  originalUrl: string
  sharedAt: string
  publishedAt?: string | null
  description?: string | null
  coverUrl?: string | null
  coverSourceUrl?: string | null
  coverUpdatedAt?: string | null
  createdAt: string
  updatedAt: string
  backupSources: ShareBackupSource[]
}

export interface ShareMetadataPreview {
  originalUrl: string
  contentType: ShareContentType
  platform: SharePlatform
  title?: string | null
  creator?: string | null
  description?: string | null
  publishedAt?: string | null
  coverUrl?: string | null
  isSupportedPlatform: boolean
  metadataResolved: boolean
  message?: string | null
}

export interface ShareInput {
  title: string
  originalUrl: string
  contentType: ShareContentType
  platform: SharePlatform
  creator: string | null
  description: string | null
  publishedAt: string | null
  sharedAt: string | null
  coverUrl: string | null
  coverSourceUrl: string | null
}

export interface ShareBackupInput {
  accessMethod: ShareBackupAccessMethod
  backupUrl: string
  priority: number
}

const basePath = apiConfiguration.basePath.replace(/\/+$/, '')

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json')
  if (init.body != null && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json')
  const token = tokenStore.get()
  if (token) headers.set('Authorization', token.startsWith('Bearer ') ? token : `Bearer ${token}`)

  const response = await fetch(`${basePath}/api/Share${path}`, {
    ...init,
    headers,
    credentials: 'include',
  })

  if (!response.ok) {
    if (response.status === 401) {
      tokenStore.clear()
      if (window.location.pathname !== '/login') window.location.assign('/login')
    } else if (response.status === 403) {
      tokenStore.clear()
    }
    let message = `请求失败（HTTP ${response.status}）`
    try {
      const body = await response.json() as { detail?: string; title?: string; message?: string; errors?: Record<string, string[]> }
      message = body.detail || body.message || body.title || (body as { error?: string }).error || Object.values(body.errors ?? {}).flat().join('；') || message
    } catch {
      const text = await response.text().catch(() => '')
      if (text) message = text
    }
    throw new Error(message)
  }

  if (response.status === 204) return undefined as T
  const contentType = response.headers.get('content-type') ?? ''
  if (contentType.includes('application/json')) return await response.json() as T
  return undefined as T
}

export const shareApi = {
  list(params: { contentType?: ShareContentType | null; platform?: SharePlatform | null; keyword?: string; skip?: number; take?: number } = {}) {
    const query = new URLSearchParams()
    if (params.contentType != null) query.set('contentType', String(params.contentType))
    if (params.platform != null) query.set('platform', String(params.platform))
    if (params.keyword?.trim()) query.set('keyword', params.keyword.trim())
    query.set('skip', String(params.skip ?? 0))
    query.set('take', String(params.take ?? 100))
    return request<ShareItem[]>(`?${query.toString()}`)
  },
  resolveUrl(url: string) {
    return request<ShareMetadataPreview>('/resolve-url', { method: 'POST', body: JSON.stringify({ url }) })
  },
  get(uid: string) {
    return request<ShareItem>(`/${encodeURIComponent(uid)}`)
  },
  create(payload: ShareInput & { backupSources?: ShareBackupInput[] }) {
    return request<string>('', { method: 'POST', body: JSON.stringify(payload) })
  },
  update(uid: string, payload: ShareInput) {
    return request<void>(`/${encodeURIComponent(uid)}`, { method: 'PUT', body: JSON.stringify(payload) })
  },
  remove(uid: string) {
    return request<void>(`/${encodeURIComponent(uid)}`, { method: 'DELETE' })
  },
  addBackup(uid: string, payload: ShareBackupInput) {
    return request<unknown>(`/${encodeURIComponent(uid)}/backup-sources`, { method: 'POST', body: JSON.stringify(payload) })
  },
  updateBackup(uid: string, sourceId: string, payload: ShareBackupInput) {
    return request<void>(`/${encodeURIComponent(uid)}/backup-sources/${encodeURIComponent(sourceId)}`, { method: 'PUT', body: JSON.stringify(payload) })
  },
  removeBackup(uid: string, sourceId: string) {
    return request<void>(`/${encodeURIComponent(uid)}/backup-sources/${encodeURIComponent(sourceId)}`, { method: 'DELETE' })
  },
}
