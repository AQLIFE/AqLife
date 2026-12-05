<script setup lang="ts">
import { notify } from '@aqlife/ui-shared'
import { AccountApi } from '@/api'
import { apiConfiguration } from '@/services/api'
import { useAccountStore } from '@/stores/useAccountStore'
import { tokenStore } from '@aqlife/api-client'
import { ElButton, ElInput } from 'element-plus'
import { computed, ref } from 'vue'
import { useRouter } from 'vue-router'

const router = useRouter()
const accountStore = useAccountStore()
const code = ref('')
const submitting = ref(false)
const challengeId = computed(() => sessionStorage.getItem('aqlife:mfa-challenge') ?? '')

function backToLogin() {
  sessionStorage.removeItem('aqlife:mfa-challenge')
  void router.replace('/login')
}

async function verifyMfa() {
  if (submitting.value) return
  if (!challengeId.value) {
    notify.error('MFA 验证请求无效，请重新登录。')
    await router.replace('/login')
    return
  }
  if (!code.value.trim()) {
    notify.warning('请输入身份验证器验证码或恢复码。')
    return
  }

  submitting.value = true
  try {
    const response = await fetch(
      new URL('/api/Auth/mfa/verify', apiConfiguration.basePath),
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({ challengeId: challengeId.value, code: code.value.trim() }),
      },
    )
    if (!response.ok) {
      throw new Error(response.status === 401
        ? '验证码无效、已使用或验证请求已过期。'
        : 'MFA 验证失败，请稍后重试。')
    }

    const result = await response.json() as { accessToken?: string }
    if (!result.accessToken) throw new Error('服务器未返回登录凭证。')

    sessionStorage.removeItem('aqlife:mfa-challenge')
    tokenStore.set(result.accessToken)
    accountStore.setToken(result.accessToken)
    accountStore.systemAccount = await new AccountApi(apiConfiguration).apiAccountGet()
    notify.success('双重验证通过，登录成功')
    await router.replace('/home')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : 'MFA 验证失败')
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <main class="mfa-page">
    <section class="mfa-card">
      <div class="mfa-icon">2FA</div>
      <h1>双重身份验证</h1>
      <p>请输入身份验证器生成的 6 位验证码，或输入一条尚未使用的恢复码。</p>
      <ElInput
        v-model="code"
        size="large"
        autofocus
        autocomplete="one-time-code"
        placeholder="验证码 / 恢复码"
        @keyup.enter="verifyMfa"
      />
      <ElButton type="primary" size="large" :loading="submitting" @click="verifyMfa">
        验证并登录
      </ElButton>
      <button class="back-link" type="button" @click="backToLogin">返回登录</button>
    </section>
  </main>
</template>

<style scoped>
.mfa-page { min-height: 100vh; display: grid; place-items: center; padding: 24px; background: var(--mgs-bg); }
.mfa-card { width: min(100%, 400px); display: grid; gap: 16px; padding: 32px; border: 1px solid var(--mgs-border); border-radius: 14px; background: var(--mgs-surface); box-shadow: var(--mgs-shadow); }
.mfa-icon { width: 48px; height: 48px; display: grid; place-items: center; border-radius: 12px; background: var(--mgs-accent); color: white; font-size: 13px; font-weight: 750; }
.mfa-card h1 { margin: 0; color: var(--mgs-text); font-size: 21px; }
.mfa-card p { margin: 0; color: var(--mgs-secondary); font-size: 13px; line-height: 1.7; }
.mfa-card :deep(.el-input__wrapper) { min-height: 44px; }
.mfa-card :deep(.el-button) { width: 100%; }
.back-link { justify-self: center; border: 0; background: transparent; color: var(--mgs-muted); cursor: pointer; font-size: 12px; }
.back-link:hover { color: var(--mgs-accent); }
</style>
