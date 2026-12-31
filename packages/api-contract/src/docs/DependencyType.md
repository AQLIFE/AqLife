
# DependencyType

- 0 = Prerequisite：普通前置依赖 - 1 = ParentChild：父子任务关系，前置端为父任务，后置端为子任务

## Properties

Name | Type
------------ | -------------

## Example

```typescript
import type { DependencyType } from ''

// TODO: Update the object below with actual values
const example = {
} satisfies DependencyType

console.log(example)

// Convert the instance to a JSON string
const exampleJSON: string = JSON.stringify(example)
console.log(exampleJSON)

// Parse the JSON string back to an object
const exampleParsed = JSON.parse(exampleJSON) as DependencyType
console.log(exampleParsed)
```

[[Back to top]](#) [[Back to API list]](../README.md#api-endpoints) [[Back to Model list]](../README.md#models) [[Back to README]](../README.md)


