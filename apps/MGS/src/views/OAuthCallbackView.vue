<template>
  <main class="oauth-callback">
    <div class="callback-card">
      <div class="spinner" aria-hidden="true"></div>
      <h1>正在完成 GitHub 授权</h1>
      <p>请稍候，不要关闭此页面。</p>
    </div>
  </main>
</template>

<script setup lang="ts">
import { onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { notify } from '@aqlife/ui-shared'
import { AccountApi } from '@/api'
import { apiConfiguration } from '@/services/api'
import { useAccountStore } from '@/stores/useAccountStore'
import { tokenStore } from '@aqlife/api-client'

const route = useRoute()
const router = useRouter()
const accountStore = useAccountStore()

const errorMessages: Record<string, string> = {
  github_authorization_denied: '你取消了 GitHub 授权。',
  invalid_callback: 'GitHub 返回的授权信息不完整。',
  invalid_or_expired_state: '授权请求已失效，请重新尝试。',
  invalid_link_transaction: '账户绑定请求无效。',
  account_unavailable: 'AqLife 账户不可用。',
  github_identity_already_linked: '这个 GitHub 账户已经绑定到其他 AqLife 账户。',
  account_already_has_github: '当前 AqLife 账户已经绑定了另一个 GitHub 账户。',
  github_not_linked: '这个 GitHub 账户尚未绑定 AqLife，请先使用原有方式登录后进行绑定。',
  github_authentication_failed: 'GitHub 身份验证失败，请稍后重试。',
}

onMounted(async () => {
  const linked = route.query.linked
  if (linked === '1') {
    if (window.opener) {
      window.opener.postMessage({ type: 'aqlife:github-linked' }, window.location.origin)
      window.close()
      return
    }

    notify.success('GitHub 账户绑定成功')
    await router.replace('/account/profile')
    return
  }

  const error = typeof route.query.error === 'string' ? route.query.error : null
  if (error) {
    if (window.opener) {
      window.opener.postMessage({
        type: 'aqlife:github-link-error',
        error: errorMessages[error] ?? 'GitHub 授权失败。',
      }, window.location.origin)
      window.close()
      return
    }

    notify.error(errorMessages[error] ?? 'GitHub 授权失败。')
    await router.replace('/login')
    return
  }

  const code = typeof route.query.code === 'string' ? route.query.code : null
  if (!code) {
    notify.error('未收到有效的登录凭证。')
    await router.replace('/login')
    return
  }

  try {
    const response = await fetch(
      new URL('/api/Auth/oauth/exchange', apiConfiguration.basePath),
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ code }),
      },
    )

    if (!response.ok) throw new Error('登录凭证无效或已过期。')

    const result = await response.json() as {
      accessToken?: string
      challengeRequired: boolean
      challengeId?: string
    }

    if (result.challengeRequired) {
      if (!result.challengeId) throw new Error('服务器未返回 MFA Challenge。')
      sessionStorage.setItem('aqlife:mfa-challenge', result.challengeId)
      await router.replace('/mfa/challenge')
      return
    }

    if (!result.accessToken) throw new Error('服务器未返回登录凭证。')
    tokenStore.set(result.accessToken)
    accountStore.setToken(result.accessToken)
    accountStore.systemAccount = await new AccountApi(apiConfiguration).apiAccountGet()
    notify.success('GitHub 登录成功')
    await router.replace('/home')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : 'GitHub 登录失败。')
    await router.replace('/login')
  }
})
</script>

<style scoped>
.oauth-callback { min-height: 100vh; display: grid; place-items: center; padding: 24px; background: var(--mgs-bg); }
.callback-card { width: min(100%, 380px); padding: 32px; text-align: center; border: 1px solid var(--mgs-border); border-radius: 14px; background: var(--mgs-surface); box-shadow: var(--mgs-shadow); }
.callback-card h1 { margin: 18px 0 8px; color: var(--mgs-text); font-size: 19px; }
.callback-card p { margin: 0; color: var(--mgs-muted); font-size: 13px; }
.spinner { width: 30px; height: 30px; margin: 0 auto; border: 3px solid var(--mgs-border); border-top-color: var(--mgs-accent); border-radius: 50%; animation: spin .8s linear infinite; }
@keyframes spin { to { transform: rotate(360deg); } }
</style>
