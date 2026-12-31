
# UnreferencedFileDto


## Properties

Name | Type
------------ | -------------
`uid` | string
`fileName` | string
`extension` | string
`size` | number
`uploadTime` | Date
`previewUrl` | string

## Example

```typescript
import type { UnreferencedFileDto } from ''

// TODO: Update the object below with actual values
const example = {
  "uid": null,
  "fileName": null,
  "extension": null,
  "size": null,
  "uploadTime": null,
  "previewUrl": null,
} satisfies UnreferencedFileDto

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as UnreferencedFileDto
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


