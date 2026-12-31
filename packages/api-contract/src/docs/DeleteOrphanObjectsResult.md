
# DeleteOrphanObjectsResult


## Properties

Name | Type
------------ | -------------
`requestedCount` | number
`deletedCount` | number
`results` | [Array&lt;DeleteOrphanObjectItemResult&gt;](DeleteOrphanObjectItemResult.md)

## Example

```typescript
import type { DeleteOrphanObjectsResult } from ''

// TODO: Update the object below with actual values
const example = {
  "requestedCount": null,
  "deletedCount": null,
  "results": null,
} satisfies DeleteOrphanObjectsResult

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as DeleteOrphanObjectsResult
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


