# ShareApi

All URIs are relative to *http://localhost*

| Method | HTTP request | Description |
|------------- | ------------- | -------------|
| [**apiShareGet**](ShareApi.md#apishareget) | **GET** /api/Share |  |
| [**apiSharePost**](ShareApi.md#apisharepost) | **POST** /api/Share |  |
| [**apiShareResolveUrlPost**](ShareApi.md#apishareresolveurlpost) | **POST** /api/Share/resolve-url |  |
| [**apiShareUidBackupSourcesPost**](ShareApi.md#apishareuidbackupsourcespost) | **POST** /api/Share/{uid}/backup-sources |  |
| [**apiShareUidBackupSourcesSourceIdDelete**](ShareApi.md#apishareuidbackupsourcessourceiddelete) | **DELETE** /api/Share/{uid}/backup-sources/{sourceId} |  |
| [**apiShareUidBackupSourcesSourceIdPut**](ShareApi.md#apishareuidbackupsourcessourceidput) | **PUT** /api/Share/{uid}/backup-sources/{sourceId} |  |
| [**apiShareUidDelete**](ShareApi.md#apishareuiddelete) | **DELETE** /api/Share/{uid} |  |
| [**apiShareUidGet**](ShareApi.md#apishareuidget) | **GET** /api/Share/{uid} |  |
| [**apiShareUidPut**](ShareApi.md#apishareuidput) | **PUT** /api/Share/{uid} |  |



## apiShareGet

> Array&lt;ShareDto&gt; apiShareGet(contentType, platform, keyword, skip, take)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiShareGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // ShareContentType | - 0 = Music - 1 = Article - 2 = Video (optional)
    contentType: ...,
    // SharePlatform | - 0 = Unknown - 1 = QQMusic - 2 = NeteaseMusic - 3 = Cnblogs - 4 = Blog - 5 = Bilibili - 6 = X (optional)
    platform: ...,
    // string (optional)
    keyword: keyword_example,
    // number (optional)
    skip: 56,
    // number (optional)
    take: 56,
  } satisfies ApiShareGetRequest;

  try {
    const data = await api.apiShareGet(body);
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
| **contentType** | `ShareContentType` | - 0 &#x3D; Music - 1 &#x3D; Article - 2 &#x3D; Video | [Optional] [Defaults to `undefined`] [Enum: 0, 1, 2] |
| **platform** | `SharePlatform` | - 0 &#x3D; Unknown - 1 &#x3D; QQMusic - 2 &#x3D; NeteaseMusic - 3 &#x3D; Cnblogs - 4 &#x3D; Blog - 5 &#x3D; Bilibili - 6 &#x3D; X | [Optional] [Defaults to `undefined`] [Enum: 0, 1, 2, 3, 4, 5, 6] |
| **keyword** | `string` |  | [Optional] [Defaults to `undefined`] |
| **skip** | `number` |  | [Optional] [Defaults to `0`] |
| **take** | `number` |  | [Optional] [Defaults to `30`] |

### Return type

[**Array&lt;ShareDto&gt;**](ShareDto.md)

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


## apiSharePost

> string apiSharePost(createShareRequest)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiSharePostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // CreateShareRequest (optional)
    createShareRequest: ...,
  } satisfies ApiSharePostRequest;

  try {
    const data = await api.apiSharePost(body);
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
| **createShareRequest** | [CreateShareRequest](CreateShareRequest.md) |  | [Optional] |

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


## apiShareResolveUrlPost

> ShareMetadataPreview apiShareResolveUrlPost(resolveShareUrlRequest)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiShareResolveUrlPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // ResolveShareUrlRequest (optional)
    resolveShareUrlRequest: ...,
  } satisfies ApiShareResolveUrlPostRequest;

  try {
    const data = await api.apiShareResolveUrlPost(body);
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
| **resolveShareUrlRequest** | [ResolveShareUrlRequest](ResolveShareUrlRequest.md) |  | [Optional] |

### Return type

[**ShareMetadataPreview**](ShareMetadataPreview.md)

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


## apiShareUidBackupSourcesPost

> ShareBackupSourceDto apiShareUidBackupSourcesPost(uid, shareBackupSourceInput)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiShareUidBackupSourcesPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // string
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // ShareBackupSourceInput (optional)
    shareBackupSourceInput: ...,
  } satisfies ApiShareUidBackupSourcesPostRequest;

  try {
    const data = await api.apiShareUidBackupSourcesPost(body);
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
| **uid** | `string` |  | [Defaults to `undefined`] |
| **shareBackupSourceInput** | [ShareBackupSourceInput](ShareBackupSourceInput.md) |  | [Optional] |

### Return type

[**ShareBackupSourceDto**](ShareBackupSourceDto.md)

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


## apiShareUidBackupSourcesSourceIdDelete

> apiShareUidBackupSourcesSourceIdDelete(uid, sourceId)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiShareUidBackupSourcesSourceIdDeleteRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // string
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // string
    sourceId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiShareUidBackupSourcesSourceIdDeleteRequest;

  try {
    const data = await api.apiShareUidBackupSourcesSourceIdDelete(body);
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
| **uid** | `string` |  | [Defaults to `undefined`] |
| **sourceId** | `string` |  | [Defaults to `undefined`] |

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


## apiShareUidBackupSourcesSourceIdPut

> ShareBackupSourceDto apiShareUidBackupSourcesSourceIdPut(uid, sourceId, shareBackupSourceInput)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiShareUidBackupSourcesSourceIdPutRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // string
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // string
    sourceId: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // ShareBackupSourceInput (optional)
    shareBackupSourceInput: ...,
  } satisfies ApiShareUidBackupSourcesSourceIdPutRequest;

  try {
    const data = await api.apiShareUidBackupSourcesSourceIdPut(body);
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
| **uid** | `string` |  | [Defaults to `undefined`] |
| **sourceId** | `string` |  | [Defaults to `undefined`] |
| **shareBackupSourceInput** | [ShareBackupSourceInput](ShareBackupSourceInput.md) |  | [Optional] |

### Return type

[**ShareBackupSourceDto**](ShareBackupSourceDto.md)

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


## apiShareUidDelete

> apiShareUidDelete(uid)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiShareUidDeleteRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // string
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiShareUidDeleteRequest;

  try {
    const data = await api.apiShareUidDelete(body);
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
| **uid** | `string` |  | [Defaults to `undefined`] |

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


## apiShareUidGet

> ShareDto apiShareUidGet(uid)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiShareUidGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // string
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
  } satisfies ApiShareUidGetRequest;

  try {
    const data = await api.apiShareUidGet(body);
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
| **uid** | `string` |  | [Defaults to `undefined`] |

### Return type

[**ShareDto**](ShareDto.md)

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


## apiShareUidPut

> string apiShareUidPut(uid, updateShareRequest)



### Example

```ts
import {
  Configuration,
  ShareApi,
} from '';
import type { ApiShareUidPutRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new ShareApi();

  const body = {
    // string
    uid: 38400000-8cf0-11bd-b23e-10b96e4ef00d,
    // UpdateShareRequest (optional)
    updateShareRequest: ...,
  } satisfies ApiShareUidPutRequest;

  try {
    const data = await api.apiShareUidPut(body);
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
| **uid** | `string` |  | [Defaults to `undefined`] |
| **updateShareRequest** | [UpdateShareRequest](UpdateShareRequest.md) |  | [Optional] |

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

