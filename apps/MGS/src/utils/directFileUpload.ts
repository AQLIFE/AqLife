import { tokenStore } from '@aqlife/api-client'
import { apiConfiguration } from '@/services/api'

export interface DirectUploadOptions {
  categoryId?: string
  isTemplate?: boolean
  scheduledTime?: string
}

interface DirectUploadIntent {
  uid: string
  uploadUrl: string
  uploadToken: string
  contentType: string
}

function authHeaders(): HeadersInit {
  const token = tokenStore.get()
  return token ? { Authorization: token.startsWith('Bearer ') ? token : `Bearer ${token}` } : {}
}

async function readError(response: Response): Promise<string> {
  try {
    const body = await response.clone().json() as { message?: string; error?: string; title?: string }
    return body.message || body.error || body.title || `请求失败（HTTP ${response.status}）`
  } catch {
    return `请求失败（HTTP ${response.status}）`
  }
}

export async function uploadFileDirect(
  file: File,
  options: DirectUploadOptions = {},
  fallback?: () => Promise<string>,
): Promise<string> {
  const basePath = apiConfiguration.basePath.replace(/\\/+$/, '')
  const intentResponse = await fetch(`${basePath}/api/File/direct-upload`, {
    method: 'POST',
    credentials: 'include',
    headers: { ...authHeaders(), 'Content-Type': 'application/json' },
    body: JSON.stringify({
      fileName: file.name,
      fileSize: file.size,
      categoryId: options.categoryId,
      isTemplate: options.isTemplate ?? false,
      scheduledTime: options.scheduledTime,
    }),
  })

  if (intentResponse.status === 501 && fallback) return fallback()
  if (!intentResponse.ok) throw new Error(await readError(intentResponse))
  const intent = await intentResponse.json() as DirectUploadIntent

  // Do not send API cookies or bearer credentials to R2. The presigned URL is the authorization.
  const uploadResponse = await fetch(intent.uploadUrl, {
    method: 'PUT',
    headers: { 'Content-Type': intent.contentType },
    body: file,
  })
  if (!uploadResponse.ok) throw new Error(`对象存储上传失败（HTTP ${uploadResponse.status}）`)

  const completeResponse = await fetch(`${basePath}/api/File/direct-upload/complete`, {
    method: 'POST',
    credentials: 'include',
    headers: { ...authHeaders(), 'Content-Type': 'application/json' },
    body: JSON.stringify({ uploadToken: intent.uploadToken }),
  })
  if (!completeResponse.ok) throw new Error(await readError(completeResponse))
  return await completeResponse.json() as string
}

export async function uploadFilesDirect(
  files: File[],
  options: DirectUploadOptions = {},
  fallback?: (file: File, index: number) => Promise<string>,
): Promise<string[]> {
  return await Promise.all(files.map((file, index) =>
    uploadFileDirect(file, options, fallback ? () => fallback(file, index) : undefined),
  ))
}
