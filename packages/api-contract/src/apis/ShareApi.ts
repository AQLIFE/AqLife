/* Share endpoints. Keep in sync with AqLife.Web.Controllers.ShareController. */
import * as runtime from '../runtime'
import type {
  CreateShareRequest,
  ResolveShareUrlRequest,
  ShareBackupSourceDto,
  ShareBackupSourceInput,
  ShareDto,
  ShareMetadataPreview,
  UpdateShareRequest,
} from '../models/ShareModels'
import { ShareBackupSourceDtoFromJSON, ShareDtoFromJSON, ShareMetadataPreviewFromJSON } from '../models/ShareModels'

export interface ApiShareGetRequest {
  contentType?: number
  platform?: number
  keyword?: string
  skip?: number
  take?: number
}

export interface ApiShareGetByIdRequest { uid: string }
export interface ApiShareResolveUrlRequest { resolveShareUrlRequest: ResolveShareUrlRequest }
export interface ApiShareCreateRequest { createShareRequest: CreateShareRequest }
export interface ApiShareUpdateRequest { uid: string; updateShareRequest: UpdateShareRequest }
export interface ApiShareDeleteRequest { uid: string }
export interface ApiShareAddBackupSourceRequest { uid: string; shareBackupSourceInput: ShareBackupSourceInput }
export interface ApiShareUpdateBackupSourceRequest { uid: string; sourceId: string; shareBackupSourceInput: ShareBackupSourceInput }
export interface ApiShareDeleteBackupSourceRequest { uid: string; sourceId: string }

export class ShareApi extends runtime.BaseAPI {
  async apiShareGetRequestOpts(p: ApiShareGetRequest = {}): Promise<runtime.RequestOpts> {
    const query: any = {}
    if (p.contentType != null) query.contentType = p.contentType
    if (p.platform != null) query.platform = p.platform
    if (p.keyword != null) query.keyword = p.keyword
    if (p.skip != null) query.skip = p.skip
    if (p.take != null) query.take = p.take
    return { path: '/api/Share', method: 'GET', headers: {}, query }
  }

  async apiShareGetRaw(p: ApiShareGetRequest = {}, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<ShareDto[]>> {
    const response = await this.request(await this.apiShareGetRequestOpts(p), initOverrides)
    return new runtime.JSONApiResponse(response)
  }

  async apiShareGet(p: ApiShareGetRequest = {}, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<ShareDto[]> {
    return await (await this.apiShareGetRaw(p, initOverrides)).value()
  }

  async apiShareGetByIdRequestOpts(p: ApiShareGetByIdRequest): Promise<runtime.RequestOpts> {
    return { path: `/api/Share/${encodeURIComponent(p.uid)}`, method: 'GET', headers: {}, query: {} }
  }

  async apiShareGetByIdRaw(p: ApiShareGetByIdRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<ShareDto>> {
    return new runtime.JSONApiResponse(await this.request(await this.apiShareGetByIdRequestOpts(p), initOverrides), ShareDtoFromJSON)
  }

  async apiShareGetById(p: ApiShareGetByIdRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<ShareDto> {
    return await (await this.apiShareGetByIdRaw(p, initOverrides)).value()
  }

  async apiShareResolveUrlRequestOpts(p: ApiShareResolveUrlRequest): Promise<runtime.RequestOpts> {
    return { path: '/api/Share/resolve-url', method: 'POST', headers: { 'Content-Type': 'application/json' }, query: {}, body: p.resolveShareUrlRequest }
  }

  async apiShareResolveUrlRaw(p: ApiShareResolveUrlRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<ShareMetadataPreview>> {
    return new runtime.JSONApiResponse(await this.request(await this.apiShareResolveUrlRequestOpts(p), initOverrides), ShareMetadataPreviewFromJSON)
  }

  async apiShareResolveUrl(p: ApiShareResolveUrlRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<ShareMetadataPreview> {
    return await (await this.apiShareResolveUrlRaw(p, initOverrides)).value()
  }

  async apiSharePostRequestOpts(p: ApiShareCreateRequest): Promise<runtime.RequestOpts> {
    return { path: '/api/Share', method: 'POST', headers: { 'Content-Type': 'application/json' }, query: {}, body: p.createShareRequest }
  }

  async apiSharePostRaw(p: ApiShareCreateRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<string>> {
    return new runtime.JSONApiResponse(await this.request(await this.apiSharePostRequestOpts(p), initOverrides))
  }

  async apiSharePost(p: ApiShareCreateRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<string> {
    return await (await this.apiSharePostRaw(p, initOverrides)).value()
  }

  async apiSharePutRequestOpts(p: ApiShareUpdateRequest): Promise<runtime.RequestOpts> {
    return { path: `/api/Share/${encodeURIComponent(p.uid)}`, method: 'PUT', headers: { 'Content-Type': 'application/json' }, query: {}, body: p.updateShareRequest }
  }

  async apiSharePutRaw(p: ApiShareUpdateRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<string>> {
    return new runtime.JSONApiResponse(await this.request(await this.apiSharePutRequestOpts(p), initOverrides))
  }

  async apiSharePut(p: ApiShareUpdateRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<string> {
    return await (await this.apiSharePutRaw(p, initOverrides)).value()
  }

  async apiShareDeleteRequestOpts(p: ApiShareDeleteRequest): Promise<runtime.RequestOpts> {
    return { path: `/api/Share/${encodeURIComponent(p.uid)}`, method: 'DELETE', headers: {}, query: {} }
  }

  async apiShareDeleteRaw(p: ApiShareDeleteRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<void>> {
    return new runtime.VoidApiResponse(await this.request(await this.apiShareDeleteRequestOpts(p), initOverrides))
  }

  async apiShareDelete(p: ApiShareDeleteRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<void> {
    await this.apiShareDeleteRaw(p, initOverrides)
  }

  async apiShareAddBackupSourceRequestOpts(p: ApiShareAddBackupSourceRequest): Promise<runtime.RequestOpts> {
    return { path: `/api/Share/${encodeURIComponent(p.uid)}/backup-sources`, method: 'POST', headers: { 'Content-Type': 'application/json' }, query: {}, body: p.shareBackupSourceInput }
  }

  async apiShareAddBackupSourceRaw(p: ApiShareAddBackupSourceRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<ShareBackupSourceDto>> {
    return new runtime.JSONApiResponse(await this.request(await this.apiShareAddBackupSourceRequestOpts(p), initOverrides), ShareBackupSourceDtoFromJSON)
  }

  async apiShareAddBackupSource(p: ApiShareAddBackupSourceRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<ShareBackupSourceDto> {
    return await (await this.apiShareAddBackupSourceRaw(p, initOverrides)).value()
  }

  async apiShareUpdateBackupSourceRequestOpts(p: ApiShareUpdateBackupSourceRequest): Promise<runtime.RequestOpts> {
    return { path: `/api/Share/${encodeURIComponent(p.uid)}/backup-sources/${encodeURIComponent(p.sourceId)}`, method: 'PUT', headers: { 'Content-Type': 'application/json' }, query: {}, body: p.shareBackupSourceInput }
  }

  async apiShareUpdateBackupSourceRaw(p: ApiShareUpdateBackupSourceRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<ShareBackupSourceDto>> {
    return new runtime.JSONApiResponse(await this.request(await this.apiShareUpdateBackupSourceRequestOpts(p), initOverrides), ShareBackupSourceDtoFromJSON)
  }

  async apiShareUpdateBackupSource(p: ApiShareUpdateBackupSourceRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<ShareBackupSourceDto> {
    return await (await this.apiShareUpdateBackupSourceRaw(p, initOverrides)).value()
  }

  async apiShareDeleteBackupSourceRequestOpts(p: ApiShareDeleteBackupSourceRequest): Promise<runtime.RequestOpts> {
    return { path: `/api/Share/${encodeURIComponent(p.uid)}/backup-sources/${encodeURIComponent(p.sourceId)}`, method: 'DELETE', headers: {}, query: {} }
  }

  async apiShareDeleteBackupSourceRaw(p: ApiShareDeleteBackupSourceRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<void>> {
    return new runtime.VoidApiResponse(await this.request(await this.apiShareDeleteBackupSourceRequestOpts(p), initOverrides))
  }

  async apiShareDeleteBackupSource(p: ApiShareDeleteBackupSourceRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<void> {
    await this.apiShareDeleteBackupSourceRaw(p, initOverrides)
  }
}
