
# BlogMediaReferenceDto


## Properties

Name | Type
------------ | -------------
`blogUid` | string
`blogTitle` | string
`mediaType` | string
`sourceUrl` | string
`fileUid` | string
`isRegisteredFile` | boolean
`previewUrl` | string

## Example

```typescript
import type { BlogMediaReferenceDto } from ''

// TODO: Update the object below with actual values
const example = {
  "blogUid": null,
  "blogTitle": null,
  "mediaType": null,
  "sourceUrl": null,
  "fileUid": null,
  "isRegisteredFile": null,
  "previewUrl": null,
} satisfies BlogMediaReferenceDto

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as BlogMediaReferenceDto
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


