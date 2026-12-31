/* Share API contracts. Keep in sync with AqLife.Application.Share.ShareContracts. */

export type ShareContentType = 0 | 1 | 2
export type SharePlatform = 0 | 1 | 2 | 3 | 4 | 5 | 6
export type ShareBackupAccessMethod = 0 | 1 | 2

export interface ShareBackupSourceInput {
  accessMethod: ShareBackupAccessMethod
  backupUrl: string
  priority?: number
}

export interface CreateShareRequest {
  title: string
  originalUrl: string
  contentType: ShareContentType
  platform: SharePlatform
  creator?: string | null
  description?: string | null
  publishedAt?: Date | null
  sharedAt?: Date | null
  coverUrl?: string | null
  coverSourceUrl?: string | null
  backupSources?: ShareBackupSourceInput[] | null
}

export interface UpdateShareRequest {
  title: string
  originalUrl: string
  contentType: ShareContentType
  platform: SharePlatform
  creator?: string | null
  description?: string | null
  publishedAt?: Date | null
  sharedAt?: Date | null
  coverUrl?: string | null
  coverSourceUrl?: string | null
}

export interface ResolveShareUrlRequest {
  url: string
}

export interface ShareBackupSourceDto {
  uid: string
  shareId: string
  accessMethod: ShareBackupAccessMethod
  backupUrl: string
  priority: number
  createdAt: Date
  updatedAt: Date
}

export interface ShareDto {
  uid: string
  title: string
  creator?: string | null
  contentType: ShareContentType
  platform: SharePlatform
  originalUrl: string
  sharedAt: Date
  publishedAt?: Date | null
  description?: string | null
  coverUrl?: string | null
  coverSourceUrl?: string | null
  coverUpdatedAt?: Date | null
  createdAt: Date
  updatedAt: Date
  backupSources: ShareBackupSourceDto[]
}

export interface ShareMetadataPreview {
  originalUrl: string
  contentType: ShareContentType
  platform: SharePlatform
  title?: string | null
  creator?: string | null
  description?: string | null
  publishedAt?: Date | null
  coverUrl?: string | null
  isSupportedPlatform: boolean
  metadataResolved: boolean
  message?: string | null
}
