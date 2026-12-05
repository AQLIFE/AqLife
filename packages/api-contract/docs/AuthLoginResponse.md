# AuthLoginResponse

Response returned after a successful primary authentication step.

| Field | Type | Meaning |
|---|---|---|
| `accessToken` | `string \| null` | AqLife JWT. Present when MFA is disabled. |
| `challengeRequired` | `boolean` | Whether a second-factor challenge must be completed. |
| `challengeId` | `string \| null` | Short-lived challenge identifier. Present when MFA is enabled. |

When `challengeRequired` is true, the client must call `POST /api/Auth/mfa/verify` with the challenge ID and a TOTP or unused recovery code. The client must not treat primary authentication alone as a completed AqLife login.
