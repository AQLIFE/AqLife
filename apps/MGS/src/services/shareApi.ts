import {
  ShareApi,
  type ShareBackupAccessMethod,
  type ShareBackupSourceDto,
  type ShareContentType,
  type ShareDto,
  type ShareMetadataPreview as ShareMetadataPreviewContract,
  type SharePlatform,
} from '@aqlife/api-contract'
import { apiConfiguration } from '@/services/api'

export type { ShareContentType, SharePlatform, ShareBackupAccessMethod }

export type ShareBackupSource = Omit<ShareBackupSourceDto, 'createdAt' | 'updatedAt'> & {
  createdAt: string
  updatedAt: string
}

export type ShareItem = Omit<ShareDto, 'sharedAt' | 'publishedAt' | 'coverUpdatedAt' | 'createdAt' | 'updatedAt' | 'backupSources'> & {
  sharedAt: string
  publishedAt?: string | null
  coverUpdatedAt?: string | null
  createdAt: string
  updatedAt: string
  backupSources: ShareBackupSource[]
}

export type ShareMetadataPreview = Omit<ShareMetadataPreviewContract, 'publishedAt'> & {
  publishedAt?: string | null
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

const api = new ShareApi(apiConfiguration)

function dateToString(value?: Date | null): string | null | undefined {
  return value == null ? value : value.toISOString()
}

function mapBackupSource(source: ShareBackupSourceDto): ShareBackupSource {
  return {
    ...source,
    createdAt: source.createdAt.toISOString(),
    updatedAt: source.updatedAt.toISOString(),
  }
}

function mapShare(item: ShareDto): ShareItem {
  return {
    ...item,
    sharedAt: item.sharedAt.toISOString(),
    publishedAt: dateToString(item.publishedAt),
    coverUpdatedAt: dateToString(item.coverUpdatedAt),
    createdAt: item.createdAt.toISOString(),
    updatedAt: item.updatedAt.toISOString(),
    backupSources: (item.backupSources ?? []).map(mapBackupSource),
  }
}

function mapInput(payload: ShareInput): CreateShareRequest & UpdateShareRequest {\n  return {\n    ...payload,\n    publishedAt: payload.publishedAt ? new Date(payload.publishedAt) : null,\n    sharedAt: payload.sharedAt ? new Date(payload.sharedAt) : null,\n  }\n}\n\nfunction mapMetadata(preview: ShareMetadataPreviewContract): ShareMetadataPreview {
  return { ...preview, publishedAt: dateToString(preview.publishedAt) }
}

export const shareApi = {
  async list(params: { contentType?: ShareContentType | null; platform?: SharePlatform | null; keyword?: string; skip?: number; take?: number } = {}) {
    const result = await api.apiShareGet(params)
    return result.map(mapShare)
  },
  async resolveUrl(url: string) {
    return mapMetadata(await api.apiShareResolveUrl({ resolveShareUrlRequest: { url } }))
  },
  async get(uid: string) {
    return mapShare(await api.apiShareGetById({ uid }))
  },
  create(payload: ShareInput & { backupSources?: ShareBackupInput[] }) {
    return api.apiSharePost({ createShareRequest: { ...mapInput(payload), backupSources: payload.backupSources } })
  },
  update(uid: string, payload: ShareInput) {
    return api.apiSharePut({ uid, updateShareRequest: mapInput(payload) })
  },
  async remove(uid: string) {
    await api.apiShareDelete({ uid })
  },
  addBackup(uid: string, payload: ShareBackupInput) {
    return api.apiShareAddBackupSource({ uid, shareBackupSourceInput: payload })
  },
  async updateBackup(uid: string, sourceId: string, payload: ShareBackupInput) {
    await api.apiShareUpdateBackupSource({ uid, sourceId, shareBackupSourceInput: payload })
  },
  async removeBackup(uid: string, sourceId: string) {
    await api.apiShareDeleteBackupSource({ uid, sourceId })
  },
}
