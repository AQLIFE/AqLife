
# AddTodoDependencyCommand


## Properties

Name | Type
------------ | -------------
`planId` | string
`predecessorId` | string
`successorId` | string
`type` | [DependencyType](DependencyType.md)

## Example

```typescript
import type { AddTodoDependencyCommand } from ''

// TODO: Update the object below with actual values
const example = {
  "planId": null,
  "predecessorId": null,
  "successorId": null,
  "type": null,
} satisfies AddTodoDependencyCommand

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as AddTodoDependencyCommand
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


