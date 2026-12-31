
# ShareDto


## Properties

Name | Type
------------ | -------------
`uid` | string
`title` | string
`creator` | string
`contentType` | [ShareContentType](ShareContentType.md)
`platform` | [SharePlatform](SharePlatform.md)
`originalUrl` | string
`sharedAt` | Date
`publishedAt` | Date
`description` | string
`coverUrl` | string
`coverSourceUrl` | string
`coverUpdatedAt` | Date
`createdAt` | Date
`updatedAt` | Date
`backupSources` | [Array&lt;ShareBackupSourceDto&gt;](ShareBackupSourceDto.md)

## Example

```typescript
import type { ShareDto } from ''

// TODO: Update the object below with actual values
const example = {
  "uid": null,
  "title": null,
  "creator": null,
  "contentType": null,
  "platform": null,
  "originalUrl": null,
  "sharedAt": null,
  "publishedAt": null,
  "description": null,
  "coverUrl": null,
  "coverSourceUrl": null,
  "coverUpdatedAt": null,
  "createdAt": null,
  "updatedAt": null,
  "backupSources": null,
} satisfies ShareDto

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as ShareDto
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


