
# CreateShareRequest


## Properties

Name | Type
------------ | -------------
`title` | string
`originalUrl` | string
`contentType` | [ShareContentType](ShareContentType.md)
`platform` | [SharePlatform](SharePlatform.md)
`creator` | string
`description` | string
`publishedAt` | Date
`sharedAt` | Date
`coverUrl` | string
`coverSourceUrl` | string
`backupSources` | [Array&lt;ShareBackupSourceInput&gt;](ShareBackupSourceInput.md)

## Example

```typescript
import type { CreateShareRequest } from ''

// TODO: Update the object below with actual values
const example = {
  "title": null,
  "originalUrl": null,
  "contentType": null,
  "platform": null,
  "creator": null,
  "description": null,
  "publishedAt": null,
  "sharedAt": null,
  "coverUrl": null,
  "coverSourceUrl": null,
  "backupSources": null,
} satisfies CreateShareRequest

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as CreateShareRequest
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


