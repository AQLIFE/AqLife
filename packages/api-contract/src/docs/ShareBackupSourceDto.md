
# ShareBackupSourceDto


## Properties

Name | Type
------------ | -------------
`uid` | string
`shareId` | string
`accessMethod` | [ShareBackupAccessMethod](ShareBackupAccessMethod.md)
`backupUrl` | string
`priority` | number
`createdAt` | Date
`updatedAt` | Date

## Example

```typescript
import type { ShareBackupSourceDto } from ''

// TODO: Update the object below with actual values
const example = {
  "uid": null,
  "shareId": null,
  "accessMethod": null,
  "backupUrl": null,
  "priority": null,
  "createdAt": null,
  "updatedAt": null,
} satisfies ShareBackupSourceDto

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as ShareBackupSourceDto
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


