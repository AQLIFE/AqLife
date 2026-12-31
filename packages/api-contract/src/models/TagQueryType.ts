/* tslint:disable */
/* eslint-disable */
export const TagQueryType = { Default: 0, File: 1, Favorite: 2 } as const;
export type TagQueryType = typeof TagQueryType[keyof typeof TagQueryType];
export function instanceOfTagQueryType(value: any): boolean {
    return [TagQueryType.Default, TagQueryType.File, TagQueryType.Favorite].some(item => item === value);
}
export function TagQueryTypeFromJSON(json: any): TagQueryType { return json as TagQueryType; }
export function TagQueryTypeFromJSONTyped(json: any, ignoreDiscriminator: boolean): TagQueryType { return json as TagQueryType; }
export function TagQueryTypeToJSON(value?: TagQueryType | null): any { return value as any; }
export function TagQueryTypeToJSONTyped(value: any, ignoreDiscriminator: boolean): TagQueryType { return value as TagQueryType; }
