
# DirectUploadIntentRequest


## Properties

Name | Type
------------ | -------------
`fileName` | string
`fileSize` | number
`categoryId` | string
`isTemplate` | boolean
`scheduledTime` | string

## Example

```typescript
import type { DirectUploadIntentRequest } from '@aqlife/api-contract'

// TODO: Update the object below with actual values
const example = {
  "fileName": null,
  "fileSize": null,
  "categoryId": null,
  "isTemplate": null,
  "scheduledTime": null,
} satisfies DirectUploadIntentRequest

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as DirectUploadIntentRequest
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


