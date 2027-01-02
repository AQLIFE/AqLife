
# UnreferencedFileReportDto


## Properties

Name | Type
------------ | -------------
`scannedAt` | Date
`fileCount` | number
`blogCount` | number
`excludedByBlogReferenceCount` | number
`excludedByFavoriteReferenceCount` | number
`files` | [Array&lt;UnreferencedFileDto&gt;](UnreferencedFileDto.md)
`errors` | [Array&lt;BlogMediaScanErrorDto&gt;](BlogMediaScanErrorDto.md)

## Example

```typescript
import type { UnreferencedFileReportDto } from ''

// TODO: Update the object below with actual values
const example = {
  "scannedAt": null,
  "fileCount": null,
  "blogCount": null,
  "excludedByBlogReferenceCount": null,
  "excludedByFavoriteReferenceCount": null,
  "files": null,
  "errors": null,
} satisfies UnreferencedFileReportDto

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as UnreferencedFileReportDto
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


