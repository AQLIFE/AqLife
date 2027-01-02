
# StorageOrphanReportDto


## Properties

Name | Type
------------ | -------------
`scannedAt` | Date
`storageObjectCount` | number
`databaseFileCount` | number
`orphanCount` | number
`orphans` | [Array&lt;StorageOrphanObjectDto&gt;](StorageOrphanObjectDto.md)

## Example

```typescript
import type { StorageOrphanReportDto } from ''

// TODO: Update the object below with actual values
const example = {
  "scannedAt": null,
  "storageObjectCount": null,
  "databaseFileCount": null,
  "orphanCount": null,
  "orphans": null,
} satisfies StorageOrphanReportDto

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as StorageOrphanReportDto
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


