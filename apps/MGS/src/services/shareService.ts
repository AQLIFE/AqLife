import {
  ShareApi,
  type ShareBackupAccessMethod,
  type ShareBackupSourceDto,
  type ShareContentType,
  type ShareDto,
  type ShareMetadataPreview as ShareMetadataPreviewContract,
  type SharePlatform,
  type CreateShareRequest,
  type UpdateShareRequest,
} from '@aqlife/api-contract'
import { apiConfiguration } from '@/services/api'

export type { ShareBackupAccessMethod, ShareContentType, SharePlatform }

export type ShareBackupSource = Omit<
  ShareBackupSourceDto,
  'uid' | 'accessMethod' | 'backupUrl' | 'priority' | 'createdAt' | 'updatedAt'
> & {
  uid: string
  accessMethod: ShareBackupAccessMethod
  backupUrl: string
  priority: number
  createdAt: string
  updatedAt: string
}

export type ShareItem = Omit<
  ShareDto,
  | 'uid'
  | 'title'
  | 'contentType'
  | 'platform'
  | 'originalUrl'
  | 'sharedAt'
  | 'publishedAt'
  | 'coverUpdatedAt'
  | 'createdAt'
  | 'updatedAt'
  | 'backupSources'
> & {
  uid: string
  title: string
  contentType: ShareContentType
  platform: SharePlatform
  originalUrl: string
  sharedAt: string
  publishedAt: string | null
  coverUpdatedAt: string | null
  createdAt: string
  updatedAt: string
  backupSources: ShareBackupSource[]
}

export type ShareMetadataPreview = Omit<ShareMetadataPreviewContract, 'publishedAt'> & {
  publishedAt: string | null
}

export interface ShareInput {
  title: string
  originalUrl: string
  contentType: ShareContentType
  platform: SharePlatform
  creator: string | null
  description: string | null
  publishedAt: string | null
  sharedAt: string
  coverUrl: string | null
  coverSourceUrl: string | null
}

export interface ShareBackupInput {
  accessMethod: ShareBackupAccessMethod
  backupUrl: string
  priority: number
}

const api = new ShareApi(apiConfiguration)

function dateToString(value?: Date | null): string | null {
  return value == null ? null : value.toISOString()
}

function mapBackupSource(source: ShareBackupSourceDto): ShareBackupSource {
  return {
    ...source,
    uid: source.uid ?? '',
    accessMethod: source.accessMethod ?? 2,
    backupUrl: source.backupUrl ?? '',
    priority: source.priority ?? 0,
    createdAt: dateToString(source.createdAt) ?? '',
    updatedAt: dateToString(source.updatedAt) ?? '',
  }
}

function mapShare(item: ShareDto): ShareItem {
  return {
    ...item,
    uid: item.uid ?? '',
    title: item.title ?? '',
    contentType: item.contentType ?? 1,
    platform: item.platform ?? 0,
    originalUrl: item.originalUrl ?? '',
    sharedAt: dateToString(item.sharedAt) ?? '',
    publishedAt: dateToString(item.publishedAt),
    coverUpdatedAt: dateToString(item.coverUpdatedAt),
    createdAt: dateToString(item.createdAt) ?? '',
    updatedAt: dateToString(item.updatedAt) ?? '',
    backupSources: (item.backupSources ?? []).map(mapBackupSource),
  }
}

function mapMetadata(preview: ShareMetadataPreviewContract): ShareMetadataPreview {
  return {
    ...preview,
    publishedAt: dateToString(preview.publishedAt),
  }
}

function parseDate(value: string, fieldName: string): Date {
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) {
    throw new Error(`${fieldName} 不是有效的日期时间`)
  }
  return date
}

function mapInput(payload: ShareInput): CreateShareRequest & UpdateShareRequest {
  return {
    title: payload.title,
    originalUrl: payload.originalUrl,
    contentType: payload.contentType,
    platform: payload.platform,
    creator: payload.creator,
    description: payload.description,
    publishedAt: payload.publishedAt ? parseDate(payload.publishedAt, '发布时间') : null,
    sharedAt: parseDate(payload.sharedAt, '分享时间'),
    coverUrl: payload.coverUrl,
    coverSourceUrl: payload.coverSourceUrl,
  }
}

export const shareApi = {
  async list(params: {
    contentType?: ShareContentType | null
    platform?: SharePlatform | null
    keyword?: string
    skip?: number
    take?: number
  } = {}): Promise<ShareItem[]> {
    const result = await api.apiShareGet({
      contentType: params.contentType ?? undefined,
      platform: params.platform ?? undefined,
      keyword: params.keyword,
      skip: params.skip,
      take: params.take,
    })
    return result.map(mapShare)
  },

  async resolveUrl(url: string): Promise<ShareMetadataPreview> {
    const result = await api.apiShareResolveUrlPost({
      resolveShareUrlRequest: { url },
    })
    return mapMetadata(result)
  },

  async get(uid: string): Promise<ShareItem> {
    return mapShare(await api.apiShareUidGet({ uid }))
  },

  create(payload: ShareInput & { backupSources?: ShareBackupInput[] }): Promise<string> {
    return api.apiSharePost({
      createShareRequest: {
        ...mapInput(payload),
        backupSources: payload.backupSources,
      },
    })
  },

  update(uid: string, payload: ShareInput): Promise<string> {
    return api.apiShareUidPut({
      uid,
      updateShareRequest: mapInput(payload),
    })
  },

  remove(uid: string): Promise<void> {
    return api.apiShareUidDelete({ uid })
  },

  async addBackup(uid: string, payload: ShareBackupInput): Promise<ShareBackupSource> {
    const result = await api.apiShareUidBackupSourcesPost({
      uid,
      shareBackupSourceInput: payload,
    })
    return mapBackupSource(result)
  },

  async updateBackup(uid: string, sourceId: string, payload: ShareBackupInput): Promise<ShareBackupSource> {
    const result = await api.apiShareUidBackupSourcesSourceIdPut({
      uid,
      sourceId,
      shareBackupSourceInput: payload,
    })
    return mapBackupSource(result)
  },

  removeBackup(uid: string, sourceId: string): Promise<void> {
    return api.apiShareUidBackupSourcesSourceIdDelete({ uid, sourceId })
  },
}
