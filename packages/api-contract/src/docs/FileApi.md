# FileApi

All URIs are relative to *http://localhost*

| Method | HTTP request | Description |
|------------- | ------------- | -------------|
| [**apiFileAccessGet**](FileApi.md#apifileaccessget) | **GET** /api/File/access |  |
| [**apiFileCancelSchedulePatch**](FileApi.md#apifilecancelschedulepatch) | **PATCH** /api/File/CancelSchedule |  |
| [**apiFileCategoryPatch**](FileApi.md#apifilecategorypatch) | **PATCH** /api/File/category |  |
| [**apiFileDailyPicGet**](FileApi.md#apifiledailypicget) | **GET** /api/File/DailyPic |  |
| [**apiFileDelete**](FileApi.md#apifiledelete) | **DELETE** /api/File |  |
| [**apiFileDirectUploadCompletePost**](FileApi.md#apifiledirectuploadcompletepost) | **POST** /api/File/direct-upload/complete |  |
| [**apiFileDirectUploadPost**](FileApi.md#apifiledirectuploadpost) | **POST** /api/File/direct-upload |  |
| [**apiFileDownloadGet**](FileApi.md#apifiledownloadget) | **GET** /api/File/download |  |
| [**apiFileGet**](FileApi.md#apifileget) | **GET** /api/File |  |
| [**apiFileHashCheckPost**](FileApi.md#apifilehashcheckpost) | **POST** /api/File/hash/check |  |
| [**apiFileOverviewGet**](FileApi.md#apifileoverviewget) | **GET** /api/File/overview |  |
| [**apiFilePatch**](FileApi.md#apifilepatch) | **PATCH** /api/File |  |
| [**apiFilePreviewCompletePatch**](FileApi.md#apifilepreviewcompletepatch) | **PATCH** /api/File/preview/complete |  |
| [**apiFilePreviewGet**](FileApi.md#apifilepreviewget) | **GET** /api/File/preview |  |
| [**apiFileResumableUploadDirectPost**](FileApi.md#apifileresumableuploaddirectpost) | **POST** /api/File/resumable-upload/direct |  |
| [**apiFileResumableUploadDirectUploadIdCompletePost**](FileApi.md#apifileresumableuploaddirectuploadidcompletepost) | **POST** /api/File/resumable-upload/direct/{uploadId}/complete |  |
| [**apiFileResumableUploadDirectUploadIdDelete**](FileApi.md#apifileresumableuploaddirectuploadiddelete) | **DELETE** /api/File/resumable-upload/direct/{uploadId} |  |
| [**apiFileResumableUploadDirectUploadIdGet**](FileApi.md#apifileresumableuploaddirectuploadidget) | **GET** /api/File/resumable-upload/direct/{uploadId} |  |
| [**apiFileResumableUploadDirectUploadIdPartsIndexUrlGet**](FileApi.md#apifileresumableuploaddirectuploadidpartsindexurlget) | **GET** /api/File/resumable-upload/direct/{uploadId}/parts/{index}/url |  |
| [**apiFileResumableUploadPost**](FileApi.md#apifileresumableuploadpost) | **POST** /api/File/resumable-upload |  |
| [**apiFileResumableUploadUploadIdChunksIndexPut**](FileApi.md#apifileresumableuploaduploadidchunksindexput) | **PUT** /api/File/resumable-upload/{uploadId}/chunks/{index} |  |
| [**apiFileResumableUploadUploadIdCompletePost**](FileApi.md#apifileresumableuploaduploadidcompletepost) | **POST** /api/File/resumable-upload/{uploadId}/complete |  |
| [**apiFileResumableUploadUploadIdGet**](FileApi.md#apifileresumableuploaduploadidget) | **GET** /api/File/resumable-upload/{uploadId} |  |
| [**apiFileSchedulePatch**](FileApi.md#apifileschedulepatch) | **PATCH** /api/File/schedule |  |
| [**apiFileTagPatch**](FileApi.md#apifiletagpatch) | **PATCH** /api/File/tag |  |
| [**apiFileUploadMultiplePost**](FileApi.md#apifileuploadmultiplepost) | **POST** /api/File/upload/multiple |  |
| [**apiFileUploadPost**](FileApi.md#apifileuploadpost) | **POST** /api/File/upload |  |
| [**apiFileVideoPreviewTicketPost**](FileApi.md#apifilevideopreviewticketpost) | **POST** /api/File/video-preview-ticket |  |
| [**apiFileVideoStreamGet**](FileApi.md#apifilevideostreamget) | **GET** /api/File/video-stream |  |



## apiFileAccessGet

> FileAccessUrlDto apiFileAccessGet(uid, scope, download)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileAccessGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // FileScope | - 0 = Default：默认搜索策略，包含所有公开文件类型 - 1 = Image：Image 搜索策略 - 2 = Blog：Blog 搜索策略 - 3 = Template：模板搜索策略 - 4 = All：全集搜索策略 - 5 = Video：Video 搜索策略 (optional)
    scope: ...,
    // boolean (optional)
    download: true,
  } satisfies ApiFileAccessGetRequest;

  try {
    const data = await api.apiFileAccessGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uid** | `string` |  | [Optional] [Defaults to `undefined`] |
| **scope** | `FileScope` | - 0 &#x3D; Default：默认搜索策略，包含所有公开文件类型 - 1 &#x3D; Image：Image 搜索策略 - 2 &#x3D; Blog：Blog 搜索策略 - 3 &#x3D; Template：模板搜索策略 - 4 &#x3D; All：全集搜索策略 - 5 &#x3D; Video：Video 搜索策略 | [Optional] [Defaults to `undefined`] [Enum: 0, 1, 2, 3, 4, 5] |
| **download** | `boolean` |  | [Optional] [Defaults to `false`] |

### Return type

[**FileAccessUrlDto**](FileAccessUrlDto.md)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileCancelSchedulePatch

> string apiFileCancelSchedulePatch(cancelScheduledFileCommand)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileCancelSchedulePatchRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // CancelScheduledFileCommand (optional)
    cancelScheduledFileCommand: ...,
  } satisfies ApiFileCancelSchedulePatchRequest;

  try {
    const data = await api.apiFileCancelSchedulePatch(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **cancelScheduledFileCommand** | [CancelScheduledFileCommand](CancelScheduledFileCommand.md) |  | [Optional] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileCategoryPatch

> string apiFileCategoryPatch(updateFileCategoryCommand)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileCategoryPatchRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // UpdateFileCategoryCommand (optional)
    updateFileCategoryCommand: ...,
  } satisfies ApiFileCategoryPatchRequest;

  try {
    const data = await api.apiFileCategoryPatch(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **updateFileCategoryCommand** | [UpdateFileCategoryCommand](UpdateFileCategoryCommand.md) |  | [Optional] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileDailyPicGet

> BingWallpaperResult apiFileDailyPicGet()



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileDailyPicGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  try {
    const data = await api.apiFileDailyPicGet();
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters

This endpoint does not need any parameter.

### Return type

[**BingWallpaperResult**](BingWallpaperResult.md)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileDelete

> apiFileDelete(deleteFileCommand)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileDeleteRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // DeleteFileCommand (optional)
    deleteFileCommand: ...,
  } satisfies ApiFileDeleteRequest;

  try {
    const data = await api.apiFileDelete(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **deleteFileCommand** | [DeleteFileCommand](DeleteFileCommand.md) |  | [Optional] |

### Return type

`void` (Empty response body)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileDirectUploadCompletePost

> string apiFileDirectUploadCompletePost(completeDirectUploadRequest)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileDirectUploadCompletePostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // CompleteDirectUploadRequest (optional)
    completeDirectUploadRequest: ...,
  } satisfies ApiFileDirectUploadCompletePostRequest;

  try {
    const data = await api.apiFileDirectUploadCompletePost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **completeDirectUploadRequest** | [CompleteDirectUploadRequest](CompleteDirectUploadRequest.md) |  | [Optional] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileDirectUploadPost

> apiFileDirectUploadPost(directUploadIntentRequest)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileDirectUploadPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // DirectUploadIntentRequest (optional)
    directUploadIntentRequest: ...,
  } satisfies ApiFileDirectUploadPostRequest;

  try {
    const data = await api.apiFileDirectUploadPost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **directUploadIntentRequest** | [DirectUploadIntentRequest](DirectUploadIntentRequest.md) |  | [Optional] |

### Return type

`void` (Empty response body)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileDownloadGet

> Blob apiFileDownloadGet(uID)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileDownloadGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    uID: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiFileDownloadGetRequest;

  try {
    const data = await api.apiFileDownloadGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uID** | `string` |  | [Optional] [Defaults to `undefined`] |

### Return type

**Blob**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileGet

> FileDtoPageResult apiFileGet(uID, title, categoryUID, page, pageSize, order, scope)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    uID: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // string (optional)
    title: title_example,
    // string (optional)
    categoryUID: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // number (optional)
    page: 56,
    // number (optional)
    pageSize: 56,
    // FileOrder | - 0 = Latest - 1 = Earliest - 2 = MostViewed (optional)
    order: ...,
    // FileScope | - 0 = Default：默认搜索策略，包含所有公开文件类型 - 1 = Image：Image 搜索策略 - 2 = Blog：Blog 搜索策略 - 3 = Template：模板搜索策略 - 4 = All：全集搜索策略 - 5 = Video：Video 搜索策略 (optional)
    scope: ...,
  } satisfies ApiFileGetRequest;

  try {
    const data = await api.apiFileGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uID** | `string` |  | [Optional] [Defaults to `undefined`] |
| **title** | `string` |  | [Optional] [Defaults to `undefined`] |
| **categoryUID** | `string` |  | [Optional] [Defaults to `undefined`] |
| **page** | `number` |  | [Optional] [Defaults to `undefined`] |
| **pageSize** | `number` |  | [Optional] [Defaults to `undefined`] |
| **order** | `FileOrder` | - 0 &#x3D; Latest - 1 &#x3D; Earliest - 2 &#x3D; MostViewed | [Optional] [Defaults to `undefined`] [Enum: 0, 1, 2] |
| **scope** | `FileScope` | - 0 &#x3D; Default：默认搜索策略，包含所有公开文件类型 - 1 &#x3D; Image：Image 搜索策略 - 2 &#x3D; Blog：Blog 搜索策略 - 3 &#x3D; Template：模板搜索策略 - 4 &#x3D; All：全集搜索策略 - 5 &#x3D; Video：Video 搜索策略 | [Optional] [Defaults to `undefined`] [Enum: 0, 1, 2, 3, 4, 5] |

### Return type

[**FileDtoPageResult**](FileDtoPageResult.md)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileHashCheckPost

> FileHashCheckResult apiFileHashCheckPost(checkFileHashQuery)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileHashCheckPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // CheckFileHashQuery (optional)
    checkFileHashQuery: ...,
  } satisfies ApiFileHashCheckPostRequest;

  try {
    const data = await api.apiFileHashCheckPost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **checkFileHashQuery** | [CheckFileHashQuery](CheckFileHashQuery.md) |  | [Optional] |

### Return type

[**FileHashCheckResult**](FileHashCheckResult.md)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileOverviewGet

> FileOverviewDto apiFileOverviewGet(publishStatus, recentCount)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileOverviewGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // PublishStatusSearch | - 0 = Default - 1 = Draft - 2 = Scheduled - 3 = Published (optional)
    publishStatus: ...,
    // number (optional)
    recentCount: 56,
  } satisfies ApiFileOverviewGetRequest;

  try {
    const data = await api.apiFileOverviewGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **publishStatus** | `PublishStatusSearch` | - 0 &#x3D; Default - 1 &#x3D; Draft - 2 &#x3D; Scheduled - 3 &#x3D; Published | [Optional] [Defaults to `undefined`] [Enum: 0, 1, 2, 3] |
| **recentCount** | `number` |  | [Optional] [Defaults to `undefined`] |

### Return type

[**FileOverviewDto**](FileOverviewDto.md)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFilePatch

> string apiFilePatch(uID, file)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFilePatchRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    uID: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // Blob (optional)
    file: BINARY_DATA_HERE,
  } satisfies ApiFilePatchRequest;

  try {
    const data = await api.apiFilePatch(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uID** | `string` |  | [Optional] [Defaults to `undefined`] |
| **file** | `Blob` |  | [Optional] [Defaults to `undefined`] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `multipart/form-data`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFilePreviewCompletePatch

> string apiFilePreviewCompletePatch(uID)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFilePreviewCompletePatchRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    uID: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiFilePreviewCompletePatchRequest;

  try {
    const data = await api.apiFilePreviewCompletePatch(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uID** | `string` |  | [Optional] [Defaults to `undefined`] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFilePreviewGet

> Blob apiFilePreviewGet(uID, isTemplate)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFilePreviewGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    uID: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // boolean (optional)
    isTemplate: true,
  } satisfies ApiFilePreviewGetRequest;

  try {
    const data = await api.apiFilePreviewGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uID** | `string` |  | [Optional] [Defaults to `undefined`] |
| **isTemplate** | `boolean` |  | [Optional] [Defaults to `undefined`] |

### Return type

**Blob**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadDirectPost

> apiFileResumableUploadDirectPost(startVideoUploadCommand)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadDirectPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // StartVideoUploadCommand (optional)
    startVideoUploadCommand: ...,
  } satisfies ApiFileResumableUploadDirectPostRequest;

  try {
    const data = await api.apiFileResumableUploadDirectPost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **startVideoUploadCommand** | [StartVideoUploadCommand](StartVideoUploadCommand.md) |  | [Optional] |

### Return type

`void` (Empty response body)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadDirectUploadIdCompletePost

> string apiFileResumableUploadDirectUploadIdCompletePost(uploadId)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadDirectUploadIdCompletePostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string
    uploadId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiFileResumableUploadDirectUploadIdCompletePostRequest;

  try {
    const data = await api.apiFileResumableUploadDirectUploadIdCompletePost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uploadId** | `string` |  | [Defaults to `undefined`] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadDirectUploadIdDelete

> apiFileResumableUploadDirectUploadIdDelete(uploadId)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadDirectUploadIdDeleteRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string
    uploadId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiFileResumableUploadDirectUploadIdDeleteRequest;

  try {
    const data = await api.apiFileResumableUploadDirectUploadIdDelete(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uploadId** | `string` |  | [Defaults to `undefined`] |

### Return type

`void` (Empty response body)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadDirectUploadIdGet

> ResumableUploadStatus apiFileResumableUploadDirectUploadIdGet(uploadId)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadDirectUploadIdGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string
    uploadId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiFileResumableUploadDirectUploadIdGetRequest;

  try {
    const data = await api.apiFileResumableUploadDirectUploadIdGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uploadId** | `string` |  | [Defaults to `undefined`] |

### Return type

[**ResumableUploadStatus**](ResumableUploadStatus.md)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadDirectUploadIdPartsIndexUrlGet

> apiFileResumableUploadDirectUploadIdPartsIndexUrlGet(uploadId, index)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadDirectUploadIdPartsIndexUrlGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string
    uploadId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // number
    index: 56,
  } satisfies ApiFileResumableUploadDirectUploadIdPartsIndexUrlGetRequest;

  try {
    const data = await api.apiFileResumableUploadDirectUploadIdPartsIndexUrlGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uploadId** | `string` |  | [Defaults to `undefined`] |
| **index** | `number` |  | [Defaults to `undefined`] |

### Return type

`void` (Empty response body)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadPost

> ResumableUploadSession apiFileResumableUploadPost(startVideoUploadCommand)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // StartVideoUploadCommand (optional)
    startVideoUploadCommand: ...,
  } satisfies ApiFileResumableUploadPostRequest;

  try {
    const data = await api.apiFileResumableUploadPost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **startVideoUploadCommand** | [StartVideoUploadCommand](StartVideoUploadCommand.md) |  | [Optional] |

### Return type

[**ResumableUploadSession**](ResumableUploadSession.md)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadUploadIdChunksIndexPut

> apiFileResumableUploadUploadIdChunksIndexPut(uploadId, index, chunk)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadUploadIdChunksIndexPutRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string
    uploadId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // number
    index: 56,
    // Blob (optional)
    chunk: BINARY_DATA_HERE,
  } satisfies ApiFileResumableUploadUploadIdChunksIndexPutRequest;

  try {
    const data = await api.apiFileResumableUploadUploadIdChunksIndexPut(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uploadId** | `string` |  | [Defaults to `undefined`] |
| **index** | `number` |  | [Defaults to `undefined`] |
| **chunk** | `Blob` |  | [Optional] [Defaults to `undefined`] |

### Return type

`void` (Empty response body)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `multipart/form-data`
- **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadUploadIdCompletePost

> string apiFileResumableUploadUploadIdCompletePost(uploadId)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadUploadIdCompletePostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string
    uploadId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiFileResumableUploadUploadIdCompletePostRequest;

  try {
    const data = await api.apiFileResumableUploadUploadIdCompletePost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uploadId** | `string` |  | [Defaults to `undefined`] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileResumableUploadUploadIdGet

> ResumableUploadStatus apiFileResumableUploadUploadIdGet(uploadId)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileResumableUploadUploadIdGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string
    uploadId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiFileResumableUploadUploadIdGetRequest;

  try {
    const data = await api.apiFileResumableUploadUploadIdGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uploadId** | `string` |  | [Defaults to `undefined`] |

### Return type

[**ResumableUploadStatus**](ResumableUploadStatus.md)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileSchedulePatch

> string apiFileSchedulePatch(scheduledFileCommand)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileSchedulePatchRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // ScheduledFileCommand (optional)
    scheduledFileCommand: ...,
  } satisfies ApiFileSchedulePatchRequest;

  try {
    const data = await api.apiFileSchedulePatch(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **scheduledFileCommand** | [ScheduledFileCommand](ScheduledFileCommand.md) |  | [Optional] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileTagPatch

> string apiFileTagPatch(updateFileTagCommand)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileTagPatchRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // UpdateFileTagCommand (optional)
    updateFileTagCommand: ...,
  } satisfies ApiFileTagPatchRequest;

  try {
    const data = await api.apiFileTagPatch(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **updateFileTagCommand** | [UpdateFileTagCommand](UpdateFileTagCommand.md) |  | [Optional] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `application/json`, `text/json`, `application/*+json`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileUploadMultiplePost

> Array&lt;string&gt; apiFileUploadMultiplePost(categoryId, files)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileUploadMultiplePostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    categoryId: '38400000-8cf0-11bd-b23e-10b96e4ef00d',
    // Array<Blob> (optional)
    files: [new Blob(['example file content'], { type: 'application/octet-stream' })],
  } satisfies ApiFileUploadMultiplePostRequest;

  try {
    const data = await api.apiFileUploadMultiplePost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **categoryId** | `string` |  | [Optional] [Defaults to `undefined`] |
| **files** | `Array<Blob>` |  | [Optional] |

### Return type

**Array<string>**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `multipart/form-data`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileUploadPost

> string apiFileUploadPost(file, categoryId, tags, scheduledTime, isTemplate)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileUploadPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // Blob (optional)
    file: BINARY_DATA_HERE,
    // string (optional)
    categoryId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // Array<string> (optional)
    tags: ...,
    // Date (optional)
    scheduledTime: 2013-10-20T19:20:30+01:00,
    // boolean (optional)
    isTemplate: true,
  } satisfies ApiFileUploadPostRequest;

  try {
    const data = await api.apiFileUploadPost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **file** | `Blob` |  | [Optional] [Defaults to `undefined`] |
| **categoryId** | `string` |  | [Optional] [Defaults to `undefined`] |
| **tags** | `Array<string>` |  | [Optional] |
| **scheduledTime** | `Date` |  | [Optional] [Defaults to `undefined`] |
| **isTemplate** | `boolean` |  | [Optional] [Defaults to `undefined`] |

### Return type

**string**

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: `multipart/form-data`
- **Accept**: `text/plain`, `application/json`, `text/json`


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileVideoPreviewTicketPost

> apiFileVideoPreviewTicketPost(uid)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileVideoPreviewTicketPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiFileVideoPreviewTicketPostRequest;

  try {
    const data = await api.apiFileVideoPreviewTicketPost(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uid** | `string` |  | [Optional] [Defaults to `undefined`] |

### Return type

`void` (Empty response body)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


## apiFileVideoStreamGet

> apiFileVideoStreamGet(uid, ticket)



### Example

```ts
import {
  Configuration,
  FileApi,
} from '';
import type { ApiFileVideoStreamGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new FileApi();

  const body = {
    // string (optional)
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // string (optional)
    ticket: ticket_example,
  } satisfies ApiFileVideoStreamGetRequest;

  try {
    const data = await api.apiFileVideoStreamGet(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```

### Parameters


| Name | Type | Description  | Notes |
|------------- | ------------- | ------------- | -------------|
| **uid** | `string` |  | [Optional] [Defaults to `undefined`] |
| **ticket** | `string` |  | [Optional] [Defaults to `undefined`] |

### Return type

`void` (Empty response body)

### Authorization

No authorization required

### HTTP request headers

- **Content-Type**: Not defined
- **Accept**: Not defined


### HTTP response details
| Status code | Description | Response headers |
|-------------|-------------|------------------|
| **200** | OK |  -  |

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)

