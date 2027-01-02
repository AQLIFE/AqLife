
# BlogMediaScanReportDto


## Properties

Name | Type
------------ | -------------
`scannedAt` | Date
`blogCount` | number
`referenceCount` | number
`references` | [Array&lt;BlogMediaReferenceDto&gt;](BlogMediaReferenceDto.md)
`errors` | [Array&lt;BlogMediaScanErrorDto&gt;](BlogMediaScanErrorDto.md)

## Example

```typescript
import type { BlogMediaScanReportDto } from ''

// TODO: Update the object below with actual values
const example = {
  "scannedAt": null,
  "blogCount": null,
  "referenceCount": null,
  "references": null,
  "errors": null,
} satisfies BlogMediaScanReportDto

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as BlogMediaScanReportDto
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


