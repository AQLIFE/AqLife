
# ShareMetadataPreview


## Properties

Name | Type
------------ | -------------
`originalUrl` | string
`contentType` | [ShareContentType](ShareContentType.md)
`platform` | [SharePlatform](SharePlatform.md)
`title` | string
`creator` | string
`description` | string
`publishedAt` | Date
`coverUrl` | string
`isSupportedPlatform` | boolean
`metadataResolved` | boolean
`message` | string

## Example

```typescript
import type { ShareMetadataPreview } from ''

// TODO: Update the object below with actual values
const example = {
  "originalUrl": null,
  "contentType": null,
  "platform": null,
  "title": null,
  "creator": null,
  "description": null,
  "publishedAt": null,
  "coverUrl": null,
  "isSupportedPlatform": null,
  "metadataResolved": null,
  "message": null,
} satisfies ShareMetadataPreview

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as ShareMetadataPreview
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


