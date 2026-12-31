/* tslint:disable */
/* eslint-disable */
import * as runtime from '../runtime';
import { type CreateTagCommand, CreateTagCommandToJSON } from '../models/CreateTagCommand';
import { type DeleteTagCommand, DeleteTagCommandToJSON } from '../models/DeleteTagCommand';
import { type TagDtoPageResult, TagDtoPageResultFromJSON } from '../models/TagDtoPageResult';
import { type UpdateTagCommand, UpdateTagCommandToJSON } from '../models/UpdateTagCommand';

export interface ApiTagDeleteRequest { deleteTagCommand?: DeleteTagCommand; }
export interface ApiTagGetRequest {
    uID?: string;
    tag?: string;
    searchType?: number;
    page?: number;
    pageSize?: number;
}
export interface ApiTagPatchRequest { updateTagCommand?: UpdateTagCommand; }
export interface ApiTagPostRequest { createTagCommand?: CreateTagCommand; }

export class TagApi extends runtime.BaseAPI {
    async apiTagDeleteRequestOpts(requestParameters: ApiTagDeleteRequest): Promise<runtime.RequestOpts> {
        const queryParameters: any = {};
        const headerParameters: runtime.HTTPHeaders = { 'Content-Type': 'application/json' };
        return { path: '/api/Tag', method: 'DELETE', headers: headerParameters, query: queryParameters, body: DeleteTagCommandToJSON(requestParameters['deleteTagCommand']) };
    }
    async apiTagDeleteRaw(requestParameters: ApiTagDeleteRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<void>> {
        const response = await this.request(await this.apiTagDeleteRequestOpts(requestParameters), initOverrides);
        return new runtime.VoidApiResponse(response);
    }
    async apiTagDelete(requestParameters: ApiTagDeleteRequest = {}, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<void> {
        await this.apiTagDeleteRaw(requestParameters, initOverrides);
    }
    async apiTagGetRequestOpts(requestParameters: ApiTagGetRequest): Promise<runtime.RequestOpts> {
        const queryParameters: any = {};
        if (requestParameters['uID'] != null) queryParameters['UID'] = requestParameters['uID'];
        if (requestParameters['tag'] != null) queryParameters['Tag'] = requestParameters['tag'];
        if (requestParameters['searchType'] != null) queryParameters['SearchType'] = requestParameters['searchType'];
        if (requestParameters['page'] != null) queryParameters['Page'] = requestParameters['page'];
        if (requestParameters['pageSize'] != null) queryParameters['PageSize'] = requestParameters['pageSize'];
        return { path: '/api/Tag', method: 'GET', headers: {}, query: queryParameters };
    }
    async apiTagGetRaw(requestParameters: ApiTagGetRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<TagDtoPageResult>> {
        const response = await this.request(await this.apiTagGetRequestOpts(requestParameters), initOverrides);
        return new runtime.JSONApiResponse(response, jsonValue => TagDtoPageResultFromJSON(jsonValue));
    }
    async apiTagGet(requestParameters: ApiTagGetRequest = {}, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<TagDtoPageResult> {
        return await (await this.apiTagGetRaw(requestParameters, initOverrides)).value();
    }
    async apiTagPatchRequestOpts(requestParameters: ApiTagPatchRequest): Promise<runtime.RequestOpts> {
        const queryParameters: any = {};
        const headerParameters: runtime.HTTPHeaders = { 'Content-Type': 'application/json' };
        return { path: '/api/Tag', method: 'PATCH', headers: headerParameters, query: queryParameters, body: UpdateTagCommandToJSON(requestParameters['updateTagCommand']) };
    }
    async apiTagPatchRaw(requestParameters: ApiTagPatchRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<string>> {
        const response = await this.request(await this.apiTagPatchRequestOpts(requestParameters), initOverrides);
        if (this.isJsonMime(response.headers.get('content-type'))) return new runtime.JSONApiResponse<string>(response);
        return new runtime.TextApiResponse(response) as any;
    }
    async apiTagPatch(requestParameters: ApiTagPatchRequest = {}, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<string> {
        return await (await this.apiTagPatchRaw(requestParameters, initOverrides)).value();
    }
    async apiTagPostRequestOpts(requestParameters: ApiTagPostRequest): Promise<runtime.RequestOpts> {
        const queryParameters: any = {};
        const headerParameters: runtime.HTTPHeaders = { 'Content-Type': 'application/json' };
        return { path: '/api/Tag', method: 'POST', headers: headerParameters, query: queryParameters, body: CreateTagCommandToJSON(requestParameters['createTagCommand']) };
    }
    async apiTagPostRaw(requestParameters: ApiTagPostRequest, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<runtime.ApiResponse<string>> {
        const response = await this.request(await this.apiTagPostRequestOpts(requestParameters), initOverrides);
        if (this.isJsonMime(response.headers.get('content-type'))) return new runtime.JSONApiResponse<string>(response);
        return new runtime.TextApiResponse(response) as any;
    }
    async apiTagPost(requestParameters: ApiTagPostRequest = {}, initOverrides?: RequestInit | runtime.InitOverrideFunction): Promise<string> {
        return await (await this.apiTagPostRaw(requestParameters, initOverrides)).value();
    }
}
