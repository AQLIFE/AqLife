/* tslint:disable */
/* eslint-disable */
/**
 * Web
 * MFA-aware result returned after primary authentication.
 *
 * NOTE: This model follows the generated API contract conventions.
 */

export interface AuthLoginResponse {
    accessToken?: string | null;
    challengeRequired: boolean;
    challengeId?: string | null;
}

export function instanceOfAuthLoginResponse(value: object): value is AuthLoginResponse {
    return 'challengeRequired' in value;
}

export function AuthLoginResponseFromJSON(json: any): AuthLoginResponse {
    return AuthLoginResponseFromJSONTyped(json, false);
}

export function AuthLoginResponseFromJSONTyped(json: any, ignoreDiscriminator: boolean): AuthLoginResponse {
    if (json == null) {
        return json;
    }
    return {
        'accessToken': json['accessToken'] == null ? undefined : json['accessToken'],
        'challengeRequired': json['challengeRequired'],
        'challengeId': json['challengeId'] == null ? undefined : json['challengeId'],
    };
}

export function AuthLoginResponseToJSON(json: any): AuthLoginResponse {
    return AuthLoginResponseToJSONTyped(json, false);
}

export function AuthLoginResponseToJSONTyped(value?: AuthLoginResponse | null, ignoreDiscriminator: boolean = false): any {
    if (value == null) {
        return value;
    }
    return {
        'accessToken': value['accessToken'],
        'challengeRequired': value['challengeRequired'],
        'challengeId': value['challengeId'],
    };
}
