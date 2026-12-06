# @aqlife/api-contract@1.0

A TypeScript SDK client for the localhost API.

## Usage

First, install the SDK from npm.

```bash
npm install @aqlife/api-contract --save
```

Next, try it out.


```ts
import {
  Configuration,
  AccountApi,
} from '@aqlife/api-contract';
import type { ApiAccountAvatarPatchRequest } from '@aqlife/api-contract';

async function example() {
  console.log("🚀 Testing @aqlife/api-contract SDK...");
  const api = new AccountApi();

  const body = {
    // Blob (optional)
    avatar: BINARY_DATA_HERE,
  } satisfies ApiAccountAvatarPatchRequest;

  try {
    const data = await api.apiAccountAvatarPatch(body);
    console.log(data);
  } catch (error) {
    console.error(error);
  }
}

// Run the test
example().catch(console.error);
```


## Documentation

### API Endpoints

All URIs are relative to *http://localhost*

| Class | Method | HTTP request | Description
| ----- | ------ | ------------ | -------------
*AccountApi* | [**apiAccountAvatarPatch**](docs/AccountApi.md#apiaccountavatarpatch) | **PATCH** /api/Account/avatar | 
*AccountApi* | [**apiAccountDelete**](docs/AccountApi.md#apiaccountdelete) | **DELETE** /api/Account | 
*AccountApi* | [**apiAccountGet**](docs/AccountApi.md#apiaccountget) | **GET** /api/Account | 
*AccountApi* | [**apiAccountLoginPost**](docs/AccountApi.md#apiaccountloginpost) | **POST** /api/Account/login | 
*AccountApi* | [**apiAccountPost**](docs/AccountApi.md#apiaccountpost) | **POST** /api/Account | 
*AccountApi* | [**apiAccountProfilePatch**](docs/AccountApi.md#apiaccountprofilepatch) | **PATCH** /api/Account/profile | 
*AccountApi* | [**apiAccountPwdPatch**](docs/AccountApi.md#apiaccountpwdpatch) | **PATCH** /api/Account/pwd | 
*AccountApi* | [**apiAccountSubscriptionsPut**](docs/AccountApi.md#apiaccountsubscriptionsput) | **PUT** /api/Account/subscriptions | 
*AuthApi* | [**apiAuthGithubCallbackGet**](docs/AuthApi.md#apiauthgithubcallbackget) | **GET** /api/Auth/github/callback | 
*AuthApi* | [**apiAuthGithubLinkDelete**](docs/AuthApi.md#apiauthgithublinkdelete) | **DELETE** /api/Auth/github/link | 
*AuthApi* | [**apiAuthGithubLinkStartPost**](docs/AuthApi.md#apiauthgithublinkstartpost) | **POST** /api/Auth/github/link/start | 
*AuthApi* | [**apiAuthGithubStartGet**](docs/AuthApi.md#apiauthgithubstartget) | **GET** /api/Auth/github/start | 
*AuthApi* | [**apiAuthGithubStatusGet**](docs/AuthApi.md#apiauthgithubstatusget) | **GET** /api/Auth/github/status | 
*AuthApi* | [**apiAuthMfaDisablePost**](docs/AuthApi.md#apiauthmfadisablepost) | **POST** /api/Auth/mfa/disable | 
*AuthApi* | [**apiAuthMfaEnablePost**](docs/AuthApi.md#apiauthmfaenablepost) | **POST** /api/Auth/mfa/enable | 
*AuthApi* | [**apiAuthMfaRecoveryCodesRegeneratePost**](docs/AuthApi.md#apiauthmfarecoverycodesregeneratepost) | **POST** /api/Auth/mfa/recovery-codes/regenerate | 
*AuthApi* | [**apiAuthMfaSetupPost**](docs/AuthApi.md#apiauthmfasetuppost) | **POST** /api/Auth/mfa/setup | 
*AuthApi* | [**apiAuthMfaStatusGet**](docs/AuthApi.md#apiauthmfastatusget) | **GET** /api/Auth/mfa/status | 
*AuthApi* | [**apiAuthMfaVerifyPost**](docs/AuthApi.md#apiauthmfaverifypost) | **POST** /api/Auth/mfa/verify | 
*AuthApi* | [**apiAuthOauthExchangePost**](docs/AuthApi.md#apiauthoauthexchangepost) | **POST** /api/Auth/oauth/exchange | 
*CategoryApi* | [**apiCategoryDelete**](docs/CategoryApi.md#apicategorydelete) | **DELETE** /api/Category | 
*CategoryApi* | [**apiCategoryGet**](docs/CategoryApi.md#apicategoryget) | **GET** /api/Category | 
*CategoryApi* | [**apiCategoryPost**](docs/CategoryApi.md#apicategorypost) | **POST** /api/Category | 
*CategoryApi* | [**apiCategoryPut**](docs/CategoryApi.md#apicategoryput) | **PUT** /api/Category | 
*CorpusApi* | [**apiCorpusDelete**](docs/CorpusApi.md#apicorpusdelete) | **DELETE** /api/Corpus | 
*CorpusApi* | [**apiCorpusGet**](docs/CorpusApi.md#apicorpusget) | **GET** /api/Corpus | 
*CorpusApi* | [**apiCorpusPost**](docs/CorpusApi.md#apicorpuspost) | **POST** /api/Corpus | 
*CorpusApi* | [**apiCorpusRandomGet**](docs/CorpusApi.md#apicorpusrandomget) | **GET** /api/Corpus/random | 
*DevelopmentPlanApi* | [**apiDevelopmentPlansArchivePost**](docs/DevelopmentPlanApi.md#apidevelopmentplansarchivepost) | **POST** /api/development-plans/archive | 
*DevelopmentPlanApi* | [**apiDevelopmentPlansGet**](docs/DevelopmentPlanApi.md#apidevelopmentplansget) | **GET** /api/development-plans | 
*DevelopmentPlanApi* | [**apiDevelopmentPlansPatch**](docs/DevelopmentPlanApi.md#apidevelopmentplanspatch) | **PATCH** /api/development-plans | 
*DevelopmentPlanApi* | [**apiDevelopmentPlansPost**](docs/DevelopmentPlanApi.md#apidevelopmentplanspost) | **POST** /api/development-plans | 
*FavoriteApi* | [**apiFavoriteDelete**](docs/FavoriteApi.md#apifavoritedelete) | **DELETE** /api/Favorite | 
*FavoriteApi* | [**apiFavoriteGet**](docs/FavoriteApi.md#apifavoriteget) | **GET** /api/Favorite | 
*FavoriteApi* | [**apiFavoritePost**](docs/FavoriteApi.md#apifavoritepost) | **POST** /api/Favorite | 
*FavoriteApi* | [**apiFavoritePublishPatch**](docs/FavoriteApi.md#apifavoritepublishpatch) | **PATCH** /api/Favorite/publish | 
*FavoriteApi* | [**apiFavoritePut**](docs/FavoriteApi.md#apifavoriteput) | **PUT** /api/Favorite | 
*FileApi* | [**apiFileAccessGet**](docs/FileApi.md#apifileaccessget) | **GET** /api/File/access | 
*FileApi* | [**apiFileCancelSchedulePatch**](docs/FileApi.md#apifilecancelschedulepatch) | **PATCH** /api/File/CancelSchedule | 
*FileApi* | [**apiFileDelete**](docs/FileApi.md#apifiledelete) | **DELETE** /api/File | 
*FileApi* | [**apiFileDirectUploadCompletePost**](docs/FileApi.md#apifiledirectuploadcompletepost) | **POST** /api/File/direct-upload/complete | 
*FileApi* | [**apiFileDirectUploadPost**](docs/FileApi.md#apifiledirectuploadpost) | **POST** /api/File/direct-upload | 
*FileApi* | [**apiFileDownloadGet**](docs/FileApi.md#apifiledownloadget) | **GET** /api/File/download | 
*FileApi* | [**apiFileGet**](docs/FileApi.md#apifileget) | **GET** /api/File | 
*FileApi* | [**apiFileHashCheckPost**](docs/FileApi.md#apifilehashcheckpost) | **POST** /api/File/hash/check | 
*FileApi* | [**apiFileOverviewGet**](docs/FileApi.md#apifileoverviewget) | **GET** /api/File/overview | 
*FileApi* | [**apiFilePatch**](docs/FileApi.md#apifilepatch) | **PATCH** /api/File | 
*FileApi* | [**apiFilePreviewCompletePatch**](docs/FileApi.md#apifilepreviewcompletepatch) | **PATCH** /api/File/preview/complete | 
*FileApi* | [**apiFilePreviewGet**](docs/FileApi.md#apifilepreviewget) | **GET** /api/File/preview | 
*FileApi* | [**apiFileResumableUploadDirectPost**](docs/FileApi.md#apifileresumableuploaddirectpost) | **POST** /api/File/resumable-upload/direct | 
*FileApi* | [**apiFileResumableUploadDirectUploadIdCompletePost**](docs/FileApi.md#apifileresumableuploaddirectuploadidcompletepost) | **POST** /api/File/resumable-upload/direct/{uploadId}/complete | 
*FileApi* | [**apiFileResumableUploadDirectUploadIdDelete**](docs/FileApi.md#apifileresumableuploaddirectuploadiddelete) | **DELETE** /api/File/resumable-upload/direct/{uploadId} | 
*FileApi* | [**apiFileResumableUploadDirectUploadIdGet**](docs/FileApi.md#apifileresumableuploaddirectuploadidget) | **GET** /api/File/resumable-upload/direct/{uploadId} | 
*FileApi* | [**apiFileResumableUploadDirectUploadIdPartsIndexUrlGet**](docs/FileApi.md#apifileresumableuploaddirectuploadidpartsindexurlget) | **GET** /api/File/resumable-upload/direct/{uploadId}/parts/{index}/url | 
*FileApi* | [**apiFileResumableUploadPost**](docs/FileApi.md#apifileresumableuploadpost) | **POST** /api/File/resumable-upload | 
*FileApi* | [**apiFileResumableUploadUploadIdChunksIndexPut**](docs/FileApi.md#apifileresumableuploaduploadidchunksindexput) | **PUT** /api/File/resumable-upload/{uploadId}/chunks/{index} | 
*FileApi* | [**apiFileResumableUploadUploadIdCompletePost**](docs/FileApi.md#apifileresumableuploaduploadidcompletepost) | **POST** /api/File/resumable-upload/{uploadId}/complete | 
*FileApi* | [**apiFileResumableUploadUploadIdGet**](docs/FileApi.md#apifileresumableuploaduploadidget) | **GET** /api/File/resumable-upload/{uploadId} | 
*FileApi* | [**apiFileSchedulePatch**](docs/FileApi.md#apifileschedulepatch) | **PATCH** /api/File/schedule | 
*FileApi* | [**apiFileTagPatch**](docs/FileApi.md#apifiletagpatch) | **PATCH** /api/File/tag | 
*FileApi* | [**apiFileUploadMultiplePost**](docs/FileApi.md#apifileuploadmultiplepost) | **POST** /api/File/upload/multiple | 
*FileApi* | [**apiFileUploadPost**](docs/FileApi.md#apifileuploadpost) | **POST** /api/File/upload | 
*FileApi* | [**apiFileVideoPreviewTicketPost**](docs/FileApi.md#apifilevideopreviewticketpost) | **POST** /api/File/video-preview-ticket | 
*FileApi* | [**apiFileVideoStreamGet**](docs/FileApi.md#apifilevideostreamget) | **GET** /api/File/video-stream | 
*TagApi* | [**apiTagDelete**](docs/TagApi.md#apitagdelete) | **DELETE** /api/Tag | 
*TagApi* | [**apiTagGet**](docs/TagApi.md#apitagget) | **GET** /api/Tag | 
*TagApi* | [**apiTagPatch**](docs/TagApi.md#apitagpatch) | **PATCH** /api/Tag | 
*TagApi* | [**apiTagPost**](docs/TagApi.md#apitagpost) | **POST** /api/Tag | 
*TodoApi* | [**apiTodoArchivePatch**](docs/TodoApi.md#apitodoarchivepatch) | **PATCH** /api/Todo/archive | 
*TodoApi* | [**apiTodoDelete**](docs/TodoApi.md#apitododelete) | **DELETE** /api/Todo | 
*TodoApi* | [**apiTodoDependenciesDelete**](docs/TodoApi.md#apitododependenciesdelete) | **DELETE** /api/Todo/dependencies | 
*TodoApi* | [**apiTodoDependenciesPost**](docs/TodoApi.md#apitododependenciespost) | **POST** /api/Todo/dependencies | 
*TodoApi* | [**apiTodoDetailsPatch**](docs/TodoApi.md#apitododetailspatch) | **PATCH** /api/Todo/details | 
*TodoApi* | [**apiTodoGet**](docs/TodoApi.md#apitodoget) | **GET** /api/Todo | 
*TodoApi* | [**apiTodoPost**](docs/TodoApi.md#apitodopost) | **POST** /api/Todo | 
*TodoApi* | [**apiTodoRestorePatch**](docs/TodoApi.md#apitodorestorepatch) | **PATCH** /api/Todo/restore | 
*TodoApi* | [**apiTodoRoadmapGet**](docs/TodoApi.md#apitodoroadmapget) | **GET** /api/Todo/roadmap | 
*TodoApi* | [**apiTodoRoadmapLayoutPut**](docs/TodoApi.md#apitodoroadmaplayoutput) | **PUT** /api/Todo/roadmap/layout | 
*TodoApi* | [**apiTodoStatusPatch**](docs/TodoApi.md#apitodostatuspatch) | **PATCH** /api/Todo/status | 


### Models

- [AccountDto](docs/AccountDto.md)
- [AccountProfile](docs/AccountProfile.md)
- [AddTodoDependencyCommand](docs/AddTodoDependencyCommand.md)
- [ArchiveDevelopmentPlanCommand](docs/ArchiveDevelopmentPlanCommand.md)
- [ArchiveTodoCommand](docs/ArchiveTodoCommand.md)
- [AuthLoginResponse](docs/AuthLoginResponse.md)
- [CancelScheduledFileCommand](docs/CancelScheduledFileCommand.md)
- [CategoryDto](docs/CategoryDto.md)
- [CategoryDtoPageResult](docs/CategoryDtoPageResult.md)
- [CategoryQueryType](docs/CategoryQueryType.md)
- [CheckFileHashQuery](docs/CheckFileHashQuery.md)
- [CompleteDirectUploadRequest](docs/CompleteDirectUploadRequest.md)
- [CorpusDto](docs/CorpusDto.md)
- [CorpusDtoPageResult](docs/CorpusDtoPageResult.md)
- [CreateAccountCommand](docs/CreateAccountCommand.md)
- [CreateCategoryCommand](docs/CreateCategoryCommand.md)
- [CreateCorpusCommand](docs/CreateCorpusCommand.md)
- [CreateDevelopmentPlanCommand](docs/CreateDevelopmentPlanCommand.md)
- [CreateFavoriteCommand](docs/CreateFavoriteCommand.md)
- [CreateTagCommand](docs/CreateTagCommand.md)
- [CreateTodoCommand](docs/CreateTodoCommand.md)
- [DeleteCorepusCommand](docs/DeleteCorepusCommand.md)
- [DeleteFileCommand](docs/DeleteFileCommand.md)
- [DeleteTagCommand](docs/DeleteTagCommand.md)
- [DeleteTodoCommand](docs/DeleteTodoCommand.md)
- [DevelopmentPlanDto](docs/DevelopmentPlanDto.md)
- [DirectUploadIntentRequest](docs/DirectUploadIntentRequest.md)
- [FavoriteDto](docs/FavoriteDto.md)
- [FavoriteDtoPageResult](docs/FavoriteDtoPageResult.md)
- [FavoriteMediaDto](docs/FavoriteMediaDto.md)
- [FavoriteMediaInput](docs/FavoriteMediaInput.md)
- [FileAccessUrlDto](docs/FileAccessUrlDto.md)
- [FileDto](docs/FileDto.md)
- [FileDtoPageResult](docs/FileDtoPageResult.md)
- [FileHashCheckResult](docs/FileHashCheckResult.md)
- [FileHashMatch](docs/FileHashMatch.md)
- [FileOrder](docs/FileOrder.md)
- [FileOverviewDto](docs/FileOverviewDto.md)
- [FileScope](docs/FileScope.md)
- [FileStatus](docs/FileStatus.md)
- [LoginCommand](docs/LoginCommand.md)
- [MfaChallengeRequest](docs/MfaChallengeRequest.md)
- [MfaCodeRequest](docs/MfaCodeRequest.md)
- [MfaSetupRequest](docs/MfaSetupRequest.md)
- [OAuthExchangeRequest](docs/OAuthExchangeRequest.md)
- [OAuthUnlinkRequest](docs/OAuthUnlinkRequest.md)
- [PublishStatusSearch](docs/PublishStatusSearch.md)
- [RemoveTodoDependencyCommand](docs/RemoveTodoDependencyCommand.md)
- [RestoreTodoCommand](docs/RestoreTodoCommand.md)
- [ResumableUploadSession](docs/ResumableUploadSession.md)
- [ResumableUploadStatus](docs/ResumableUploadStatus.md)
- [RoadmapNodeLayoutDto](docs/RoadmapNodeLayoutDto.md)
- [SaveRoadmapNodeLayoutCommand](docs/SaveRoadmapNodeLayoutCommand.md)
- [ScheduledFileCommand](docs/ScheduledFileCommand.md)
- [SetFavoritePublishedCommand](docs/SetFavoritePublishedCommand.md)
- [StartVideoUploadCommand](docs/StartVideoUploadCommand.md)
- [SubscriptionDto](docs/SubscriptionDto.md)
- [TagDto](docs/TagDto.md)
- [TagDtoPageResult](docs/TagDtoPageResult.md)
- [TodoDependencyDto](docs/TodoDependencyDto.md)
- [TodoDto](docs/TodoDto.md)
- [TodoDtoPageResult](docs/TodoDtoPageResult.md)
- [TodoRoadmapDto](docs/TodoRoadmapDto.md)
- [TodoStatus](docs/TodoStatus.md)
- [UpdateCategoryCommand](docs/UpdateCategoryCommand.md)
- [UpdateDevelopmentPlanCommand](docs/UpdateDevelopmentPlanCommand.md)
- [UpdateFavoriteCommand](docs/UpdateFavoriteCommand.md)
- [UpdateFileTagCommand](docs/UpdateFileTagCommand.md)
- [UpdatePwdCommand](docs/UpdatePwdCommand.md)
- [UpdateTagCommand](docs/UpdateTagCommand.md)
- [UpdateTodoCommand](docs/UpdateTodoCommand.md)
- [UpdateTodoStatusCommand](docs/UpdateTodoStatusCommand.md)

### Authorization

Endpoints do not require authorization.


## About

This TypeScript SDK client supports the [Fetch API](https://fetch.spec.whatwg.org/)
and is automatically generated by the
[OpenAPI Generator](https://openapi-generator.tech) project:

- API version: `1.0`
- Package version: `1.0`
- Generator version: `7.23.0`
- Build package: `org.openapitools.codegen.languages.TypeScriptFetchClientCodegen`

The generated npm module supports the following:

- Environments
  * Node.js
  * Webpack
  * Browserify
- Language levels
  * ES5 - you must have a Promises/A+ library installed
  * ES6
- Module systems
  * CommonJS
  * ES6 module system


## Development

### Building

To build the TypeScript source code, you need to have Node.js and npm installed.
After cloning the repository, navigate to the project directory and run:

```bash
npm install
npm run build
```

### Publishing

Once you've built the package, you can publish it to npm:

```bash
npm publish
```

## License

[]()
