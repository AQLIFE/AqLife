
# StorageOrphanObjectDto


## Properties

Name | Type
------------ | -------------
`key` | string
`size` | number
`lastModified` | Date
`isRecentUpload` | boolean
`previewUrl` | string

## Example

```typescript
import type { StorageOrphanObjectDto } from ''

// TODO: Update the object below with actual values
const example = {
  "key": null,
  "size": null,
  "lastModified": null,
  "isRecentUpload": null,
  "previewUrl": null,
} satisfies StorageOrphanObjectDto

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as StorageOrphanObjectDto
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


