# MaintenanceApi

All URIs are relative to *http://localhost*

| Method | HTTP request | Description |
|------------- | ------------- | -------------|
| [**apiMaintenanceBlogsMediaScanPost**](MaintenanceApi.md#apimaintenanceblogsmediascanpost) | **POST** /api/Maintenance/blogs/media-scan |  |
| [**apiMaintenanceStorageOrphansGet**](MaintenanceApi.md#apimaintenancestorageorphansget) | **GET** /api/Maintenance/storage/orphans |  |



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

