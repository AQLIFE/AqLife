# MaintenanceApi

All URIs are relative to *http://localhost*

| Method | HTTP request | Description |
|------------- | ------------- | -------------|
| [**apiMaintenanceBlogsMediaScanPost**](MaintenanceApi.md#apimaintenanceblogsmediascanpost) | **POST** /api/Maintenance/blogs/media-scan |  |
| [**apiMaintenanceStorageOrphansDeletePost**](MaintenanceApi.md#apimaintenancestorageorphansdeletepost) | **POST** /api/Maintenance/storage/orphans/delete |  |
| [**apiMaintenanceStorageOrphansGet**](MaintenanceApi.md#apimaintenancestorageorphansget) | **GET** /api/Maintenance/storage/orphans |  |
| [**apiMaintenanceStorageUnreferencedFilesDeletePost**](MaintenanceApi.md#apimaintenancestorageunreferencedfilesdeletepost) | **POST** /api/Maintenance/storage/unreferenced-files/delete |  |
| [**apiMaintenanceStorageUnreferencedFilesGet**](MaintenanceApi.md#apimaintenancestorageunreferencedfilesget) | **GET** /api/Maintenance/storage/unreferenced-files |  |



## apiMaintenanceBlogsMediaScanPost

> BlogMediaScanReportDto apiMaintenanceBlogsMediaScanPost()



### Example

```ts
import {
  Configuration,
  MaintenanceApi,
} from '';
import type { ApiMaintenanceBlogsMediaScanPostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new MaintenanceApi();

  try {
    const data = await api.apiMaintenanceBlogsMediaScanPost();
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

[**BlogMediaScanReportDto**](BlogMediaScanReportDto.md)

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


## apiMaintenanceStorageOrphansDeletePost

> DeleteOrphanObjectsResult apiMaintenanceStorageOrphansDeletePost(deleteOrphanObjectsRequest)



### Example

```ts
import {
  Configuration,
  MaintenanceApi,
} from '';
import type { ApiMaintenanceStorageOrphansDeletePostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new MaintenanceApi();

  const body = {
    // DeleteOrphanObjectsRequest (optional)
    deleteOrphanObjectsRequest: ...,
  } satisfies ApiMaintenanceStorageOrphansDeletePostRequest;

  try {
    const data = await api.apiMaintenanceStorageOrphansDeletePost(body);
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
| **deleteOrphanObjectsRequest** | [DeleteOrphanObjectsRequest](DeleteOrphanObjectsRequest.md) |  | [Optional] |

### Return type

[**DeleteOrphanObjectsResult**](DeleteOrphanObjectsResult.md)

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


## apiMaintenanceStorageOrphansGet

> StorageOrphanReportDto apiMaintenanceStorageOrphansGet()



### Example

```ts
import {
  Configuration,
  MaintenanceApi,
} from '';
import type { ApiMaintenanceStorageOrphansGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new MaintenanceApi();

  try {
    const data = await api.apiMaintenanceStorageOrphansGet();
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

[**StorageOrphanReportDto**](StorageOrphanReportDto.md)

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


## apiMaintenanceStorageUnreferencedFilesDeletePost

> DeleteUnreferencedFilesResult apiMaintenanceStorageUnreferencedFilesDeletePost(deleteUnreferencedFilesRequest)



### Example

```ts
import {
  Configuration,
  MaintenanceApi,
} from '';
import type { ApiMaintenanceStorageUnreferencedFilesDeletePostRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new MaintenanceApi();

  const body = {
    // DeleteUnreferencedFilesRequest (optional)
    deleteUnreferencedFilesRequest: ...,
  } satisfies ApiMaintenanceStorageUnreferencedFilesDeletePostRequest;

  try {
    const data = await api.apiMaintenanceStorageUnreferencedFilesDeletePost(body);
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
| **deleteUnreferencedFilesRequest** | [DeleteUnreferencedFilesRequest](DeleteUnreferencedFilesRequest.md) |  | [Optional] |

### Return type

[**DeleteUnreferencedFilesResult**](DeleteUnreferencedFilesResult.md)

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


## apiMaintenanceStorageUnreferencedFilesGet

> UnreferencedFileReportDto apiMaintenanceStorageUnreferencedFilesGet()



### Example

```ts
import {
  Configuration,
  MaintenanceApi,
} from '';
import type { ApiMaintenanceStorageUnreferencedFilesGetRequest } from '';

async function example() {
  console.log("🚀 Testing  SDK...");
  const api = new MaintenanceApi();

  try {
    const data = await api.apiMaintenanceStorageUnreferencedFilesGet();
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

[**UnreferencedFileReportDto**](UnreferencedFileReportDto.md)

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

