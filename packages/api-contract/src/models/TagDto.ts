/* tslint:disable */
/* eslint-disable */
import { mapValues } from '../runtime';
export interface TagDto {
    uid?: string | null;
    name?: string | null;
    aliasName?: string | null;
    count?: number;
}
export function instanceOfTagDto(value: object): value is TagDto { return true; }
export function TagDtoFromJSON(json: any): TagDto { return TagDtoFromJSONTyped(json, false); }
export function TagDtoFromJSONTyped(json: any, ignoreDiscriminator: boolean): TagDto {
    if (json == null) return json;
    return {
        'uid': json['uid'] === undefined ? undefined : json['uid'] === null ? null : json['uid'],
        'name': json['name'] === undefined ? undefined : json['name'] === null ? null : json['name'],
        'aliasName': json['aliasName'] === undefined ? undefined : json['aliasName'] === null ? null : json['aliasName'],
        'count': json['count'] === undefined ? undefined : json['count'] === null ? null : json['count'],
    };
}
export function TagDtoToJSON(json: any): TagDto { return TagDtoToJSONTyped(json, false); }
export function TagDtoToJSONTyped(value?: TagDto | null, ignoreDiscriminator: boolean = false): any {
    if (value == null) return value;
    return {
        'uid': value['uid'],
        'name': value['name'],
        'aliasName': value['aliasName'],
        'count': value['count'],
    };
}
