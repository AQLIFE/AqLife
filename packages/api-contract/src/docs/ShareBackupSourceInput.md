
# ShareBackupSourceInput


## Properties

Name | Type
------------ | -------------
`accessMethod` | [ShareBackupAccessMethod](ShareBackupAccessMethod.md)
`backupUrl` | string
`priority` | number

## Example

```typescript
import type { ShareBackupSourceInput } from ''

// TODO: Update the object below with actual values
const example = {
  "accessMethod": null,
  "backupUrl": null,
  "priority": null,
} satisfies ShareBackupSourceInput

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as ShareBackupSourceInput
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


