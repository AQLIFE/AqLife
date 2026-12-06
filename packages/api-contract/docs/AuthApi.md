# AuthApi

All URIs are relative to *http://localhost*

| Method | HTTP request | Description |
|------------- | ------------- | -------------|
| [**apiAuthGithubCallbackGet**](AuthApi.md#apiauthgithubcallbackget) | **GET** /api/Auth/github/callback |  |
| [**apiAuthGithubLinkDelete**](AuthApi.md#apiauthgithublinkdelete) | **DELETE** /api/Auth/github/link |  |
| [**apiAuthGithubLinkStartPost**](AuthApi.md#apiauthgithublinkstartpost) | **POST** /api/Auth/github/link/start |  |
| [**apiAuthGithubStartGet**](AuthApi.md#apiauthgithubstartget) | **GET** /api/Auth/github/start |  |
| [**apiAuthGithubStatusGet**](AuthApi.md#apiauthgithubstatusget) | **GET** /api/Auth/github/status |  |
| [**apiAuthMfaDisablePost**](AuthApi.md#apiauthmfadisablepost) | **POST** /api/Auth/mfa/disable |  |
| [**apiAuthMfaEnablePost**](AuthApi.md#apiauthmfaenablepost) | **POST** /api/Auth/mfa/enable |  |
| [**apiAuthMfaRecoveryCodesRegeneratePost**](AuthApi.md#apiauthmfarecoverycodesregeneratepost) | **POST** /api/Auth/mfa/recovery-codes/regenerate |  |
| [**apiAuthMfaSetupPost**](AuthApi.md#apiauthmfasetuppost) | **POST** /api/Auth/mfa/setup |  |
| [**apiAuthMfaStatusGet**](AuthApi.md#apiauthmfastatusget) | **GET** /api/Auth/mfa/status |  |
| [**apiAuthMfaVerifyPost**](AuthApi.md#apiauthmfaverifypost) | **POST** /api/Auth/mfa/verify |  |
| [**apiAuthOauthExchangePost**](AuthApi.md#apiauthoauthexchangepost) | **POST** /api/Auth/oauth/exchange |  |



## apiAuthGithubCallbackGet

> apiAuthGithubCallbackGet(code, state, error)



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthGithubCallbackGetRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  const body = {
    // string (optional)
    code: code_example,
    // string (optional)
    state: state_example,
    // string (optional)
    error: error_example,
  } satisfies ApiAuthGithubCallbackGetRequest;

  try {
    const data = await api.apiAuthGithubCallbackGet(body);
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
| **code** | `string` |  | [Optional] [Defaults to `undefined`] |
| **state** | `string` |  | [Optional] [Defaults to `undefined`] |
| **error** | `string` |  | [Optional] [Defaults to `undefined`] |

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


## apiAuthGithubLinkDelete

> apiAuthGithubLinkDelete(oAuthUnlinkRequest)



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthGithubLinkDeleteRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  const body = {
    // OAuthUnlinkRequest (optional)
    oAuthUnlinkRequest: ...,
  } satisfies ApiAuthGithubLinkDeleteRequest;

  try {
    const data = await api.apiAuthGithubLinkDelete(body);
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
| **oAuthUnlinkRequest** | [OAuthUnlinkRequest](OAuthUnlinkRequest.md) |  | [Optional] |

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


## apiAuthGithubLinkStartPost

> apiAuthGithubLinkStartPost()



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthGithubLinkStartPostRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  try {
    const data = await api.apiAuthGithubLinkStartPost();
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


## apiAuthGithubStartGet

> apiAuthGithubStartGet()



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthGithubStartGetRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  try {
    const data = await api.apiAuthGithubStartGet();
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


## apiAuthGithubStatusGet

> apiAuthGithubStatusGet()



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthGithubStatusGetRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  try {
    const data = await api.apiAuthGithubStatusGet();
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


## apiAuthMfaDisablePost

> apiAuthMfaDisablePost(mfaCodeRequest)



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthMfaDisablePostRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  const body = {
    // MfaCodeRequest (optional)
    mfaCodeRequest: ...,
  } satisfies ApiAuthMfaDisablePostRequest;

  try {
    const data = await api.apiAuthMfaDisablePost(body);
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
| **mfaCodeRequest** | [MfaCodeRequest](MfaCodeRequest.md) |  | [Optional] |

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


## apiAuthMfaEnablePost

> apiAuthMfaEnablePost(mfaCodeRequest)



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthMfaEnablePostRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  const body = {
    // MfaCodeRequest (optional)
    mfaCodeRequest: ...,
  } satisfies ApiAuthMfaEnablePostRequest;

  try {
    const data = await api.apiAuthMfaEnablePost(body);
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
| **mfaCodeRequest** | [MfaCodeRequest](MfaCodeRequest.md) |  | [Optional] |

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


## apiAuthMfaRecoveryCodesRegeneratePost

> apiAuthMfaRecoveryCodesRegeneratePost(mfaCodeRequest)



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthMfaRecoveryCodesRegeneratePostRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  const body = {
    // MfaCodeRequest (optional)
    mfaCodeRequest: ...,
  } satisfies ApiAuthMfaRecoveryCodesRegeneratePostRequest;

  try {
    const data = await api.apiAuthMfaRecoveryCodesRegeneratePost(body);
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
| **mfaCodeRequest** | [MfaCodeRequest](MfaCodeRequest.md) |  | [Optional] |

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


## apiAuthMfaSetupPost

> apiAuthMfaSetupPost(mfaSetupRequest)



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthMfaSetupPostRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  const body = {
    // MfaSetupRequest (optional)
    mfaSetupRequest: ...,
  } satisfies ApiAuthMfaSetupPostRequest;

  try {
    const data = await api.apiAuthMfaSetupPost(body);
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
| **mfaSetupRequest** | [MfaSetupRequest](MfaSetupRequest.md) |  | [Optional] |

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


## apiAuthMfaStatusGet

> apiAuthMfaStatusGet()



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthMfaStatusGetRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  try {
    const data = await api.apiAuthMfaStatusGet();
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


## apiAuthMfaVerifyPost

> AuthLoginResponse apiAuthMfaVerifyPost(mfaChallengeRequest)



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthMfaVerifyPostRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  const body = {
    // MfaChallengeRequest (optional)
    mfaChallengeRequest: ...,
  } satisfies ApiAuthMfaVerifyPostRequest;

  try {
    const data = await api.apiAuthMfaVerifyPost(body);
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
| **mfaChallengeRequest** | [MfaChallengeRequest](MfaChallengeRequest.md) |  | [Optional] |

### Return type

[**AuthLoginResponse**](AuthLoginResponse.md)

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


## apiAuthOauthExchangePost

> AuthLoginResponse apiAuthOauthExchangePost(oAuthExchangeRequest)



### Example

```ts
import {
  Configuration,
  AuthApi,
} from '@aqlife/api-contract';
import type { ApiAuthOauthExchangePostRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AuthApi();

  const body = {
    // OAuthExchangeRequest (optional)
    oAuthExchangeRequest: ...,
  } satisfies ApiAuthOauthExchangePostRequest;

  try {
    const data = await api.apiAuthOauthExchangePost(body);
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
| **oAuthExchangeRequest** | [OAuthExchangeRequest](OAuthExchangeRequest.md) |  | [Optional] |

### Return type

[**AuthLoginResponse**](AuthLoginResponse.md)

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

