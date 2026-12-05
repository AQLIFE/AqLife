<template>
  <div class="profile-page">
    <div class="profile-card">
      <div class="profile-intro">
        <div><h2>Profile</h2><p>更新你的博客头像、名称和公开简介。</p></div>
        <ElButton :type="isActive ? 'default' : 'primary'" :icon="isActive ? Lock : Unlock" @click="isActive = !isActive">{{ isActive ? 'Unlock' : 'Lock' }}</ElButton>
      </div>
      <ElForm class="profile-form" label-position="top">
        <div class="profile-avatar"><ElFormItem label="Avatar"><ElTooltip content="请上传对应博客头像"><ImageUpload :disabled="isActive" iconSize="112px" :src="preview()" v-model:file="avatarFile" accept=".png,.jpeg,.jpg"/></ElTooltip></ElFormItem></div>
        <div class="profile-fields">
          <ElFormItem label="Name"><ElInput :disabled="isActive" v-model="accountStore.systemAccount!.name" /></ElFormItem>
          <ElFormItem label="Description"><ElInput type="textarea" :rows="6" :disabled="isActive" v-model="accountStore.systemAccount!.desc" /></ElFormItem>
          <div class="form-actions"><span v-if="isActive" class="hint">Unlock the profile to edit.</span><ElButton type="primary" :disabled="isActive" @click="update">Save changes</ElButton></div>
        </div>
      </ElForm>
    </div>

    <div class="profile-card github-card">
      <div class="profile-intro">
        <div><h2>GitHub 登录</h2><p>绑定 GitHub 账户后，可以使用 GitHub 登录 AqLife。</p></div>
      </div>
      <div class="github-status">
        <p v-if="githubStatus.isLinked">已绑定 GitHub：<strong>{{ githubStatus.login }}</strong></p>
        <p v-else>尚未绑定 GitHub 账户。</p>
        <ElButton
          v-if="!githubStatus.isLinked"
          type="primary"
          :loading="githubLoading"
          @click="startGitHubLink"
        >绑定 GitHub</ElButton>
        <ElButton
          v-else
          type="danger"
          plain
          :loading="githubLoading"
          @click="unlinkGitHub"
        >解除绑定</ElButton>
      </div>
    </div>

    <div class="profile-card mfa-card">
      <div class="profile-intro">
        <div><h2>双重身份验证（TOTP）</h2><p>使用身份验证器 App 为 AqLife 登录增加第二道验证。</p></div>
      </div>
      <div class="github-status">
        <p v-if="mfaStatus.enabled">
          <strong>已启用 TOTP MFA</strong>
          <span class="mfa-recovery-count">剩余恢复码：{{ mfaStatus.recoveryCodesRemaining }}</span>
        </p>
        <p v-else>尚未启用双重身份验证。</p>
        <div class="mfa-actions">
          <ElButton
            v-if="!mfaStatus.enabled"
            type="primary"
            :loading="mfaLoading"
            @click="enableMfa"
          >启用 TOTP MFA</ElButton>
          <template v-else>
            <ElButton :loading="mfaLoading" @click="regenerateRecoveryCodes">重新生成恢复码</ElButton>
            <ElButton type="danger" plain :loading="mfaLoading" @click="disableMfa">关闭 MFA</ElButton>
          </template>
        </div>
      </div>
    </div>

    <div class="profile-card password-card">
      <div class="profile-intro"><div><h2>修改密码</h2><p>使用当前密码验证身份，并设置新密码。</p></div></div>
      <ElForm label-position="top" class="password-form">
        <ElFormItem label="当前密码" required><ElInput v-model="password.oldPassword" type="password" show-password autocomplete="current-password" /></ElFormItem>
        <ElFormItem label="新密码" required><ElInput v-model="password.newPassword" type="password" show-password autocomplete="new-password" /></ElFormItem>
        <ElFormItem label="确认新密码" required><ElInput v-model="password.confirmPassword" type="password" show-password autocomplete="new-password" /></ElFormItem>
        <div class="form-actions"><ElButton type="primary" :loading="passwordSaving" @click="updatePassword">更新密码</ElButton></div>
      </ElForm>
    </div>
  </div>
</template>

<script setup lang="ts">
import { notify } from '@aqlife/ui-shared'
import { ElButton, ElForm, ElFormItem, ElInput, ElMessageBox, ElTooltip } from 'element-plus'
import { CopyDocument, Lock, Unlock } from '@element-plus/icons-vue'
import QrcodeVue from 'qrcode.vue'
import { h, onMounted, onUnmounted, reactive, ref, type Ref } from 'vue'
import { useAccountStore } from '@/stores/useAccountStore'
import ImageUpload from '@/components/ImageUpload.vue'
import { AccountApi, type AccountProfile } from '@/api'
import { apiConfiguration } from '@/services/api'
import { useFileStore } from '@/stores/useFileStore'

const isActive = ref(true)
const accountStore = useAccountStore()
const accountApi = new AccountApi(apiConfiguration)
const avatarFile: Ref<File | null> = ref(null)
const passwordSaving = ref(false)
const githubLoading = ref(false)
const mfaLoading = ref(false)
const mfaStatus = ref({ enabled: false, recoveryCodesRemaining: 0 })
const githubStatus = ref<{ isLinked: boolean; login?: string }>({ isLinked: false })
const password = reactive({ oldPassword: '', newPassword: '', confirmPassword: '' })

async function loadMfaStatus() {
  const token = accountStore.bearerToken
  if (!token) return

  try {
    const response = await fetch(
      new URL('/api/Auth/mfa/status', apiConfiguration.basePath),
      { headers: { Authorization: `Bearer ${token}` } },
    )
    if (!response.ok) throw new Error('无法读取 MFA 状态。')
    mfaStatus.value = await response.json() as { enabled: boolean; recoveryCodesRemaining: number }
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '读取 MFA 状态失败')
  }
}

async function requestMfaCode(title: string, message: string): Promise<string | null> {
  try {
    const result = await ElMessageBox.prompt(message, title, {
      confirmButtonText: '确认',
      cancelButtonText: '取消',
      inputPlaceholder: '6 位验证码或恢复码',
      inputValidator: value => !!value?.trim() || '请输入验证码或恢复码。',
    })
    return result.value.trim()
  } catch {
    return null
  }
}

async function enableMfa() {
  const token = accountStore.bearerToken
  if (!token) return
  let currentPassword: string
  try {
    const result = await ElMessageBox.prompt(
      '请输入当前 AqLife 密码，以确认启用双重身份验证。',
      '确认身份',
      {
        confirmButtonText: '继续',
        cancelButtonText: '取消',
        inputType: 'password',
        inputPlaceholder: '当前 AqLife 密码',
        inputValidator: value => !!value?.trim() || '请输入当前 AqLife 密码。',
      },
    )
    currentPassword = result.value
  } catch {
    return
  }

  mfaLoading.value = true
  try {
    const setupResponse = await fetch(
      new URL('/api/Auth/mfa/setup', apiConfiguration.basePath),
      {
        method: 'POST',
        headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
        body: JSON.stringify({ password: currentPassword }),
      },
    )
    if (!setupResponse.ok) throw new Error('无法创建 TOTP 设置，请稍后重试。')
    const setup = await setupResponse.json() as { secret: string; otpauthUri: string; accountName: string }

    await ElMessageBox.alert(
      h('div', { class: 'mfa-setup-content' }, [
        h(QrcodeVue, {
          value: setup.otpauthUri,
          size: 240,
          level: 'M',
          margin: 2,
        }),
        h('p', '使用 Microsoft Authenticator 扫描上方二维码，即可自动添加 AqLife 账户。'),
        h('p', [
          h('strong', '无法扫描？可以手动输入密钥：'),
          h('br'),
          h('code', setup.secret),
        ]),
        h('p', '添加完成后，继续输入身份验证器当前显示的 6 位验证码。'),
      ]),
      '设置 TOTP 身份验证器',
      { confirmButtonText: '已扫描，继续验证', type: 'info' },
    )

    const code = await requestMfaCode('验证身份验证器', '请输入身份验证器当前显示的 6 位验证码。')
    if (!code) return

    const enableResponse = await fetch(
      new URL('/api/Auth/mfa/enable', apiConfiguration.basePath),
      {
        method: 'POST',
        headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
        body: JSON.stringify({ code }),
      },
    )
    if (!enableResponse.ok) throw new Error('验证码无效，MFA 尚未启用。')

    const result = await enableResponse.json() as { recoveryCodes: string[] }
    await showRecoveryCodes(
      '保存 MFA 恢复码',
      '请立即保存以下恢复码。每条恢复码只能使用一次，关闭此窗口后将无法再次查看。',
      result.recoveryCodes,
    )
    await loadMfaStatus()
    notify.success('TOTP 双重身份验证已启用')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '启用 MFA 失败')
  } finally {
    mfaLoading.value = false
  }
}

async function copyRecoveryCodes(codes: string[]) {
  try {
    await navigator.clipboard.writeText(codes.join('\\n'))
    notify.success('恢复码已复制')
  } catch {
    notify.error('复制失败，请检查浏览器剪贴板权限')
  }
}

async function showRecoveryCodes(title: string, description: string, codes: string[]) {
  await ElMessageBox.alert(
    h('div', { class: 'mfa-recovery-content' }, [
      h('p', description),
      h('div', { class: 'mfa-recovery-row' }, [
        h(ElInput, {
          modelValue: codes.join('\\n'),
          type: 'textarea',
          rows: Math.min(codes.length, 10),
          readonly: true,
          resize: 'none',
        }),
        h(ElButton, {
          icon: CopyDocument,
          onClick: () => void copyRecoveryCodes(codes),
        }, () => '复制全部'),
      ]),
      h('p', { class: 'mfa-recovery-hint' }, '请妥善保管恢复码；关闭此窗口后将无法再次查看。'),
    ]),
    title,
    { confirmButtonText: '我已安全保存', type: 'warning' },
  )
}

async function disableMfa() {
  const token = accountStore.bearerToken
  if (!token) return
  const code = await requestMfaCode('关闭双重身份验证', '请输入当前 TOTP 验证码或一条未使用的恢复码。')
  if (!code) return

  mfaLoading.value = true
  try {
    const response = await fetch(
      new URL('/api/Auth/mfa/disable', apiConfiguration.basePath),
      {
        method: 'POST',
        headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
        body: JSON.stringify({ code }),
      },
    )
    if (!response.ok) throw new Error('验证码无效，未关闭 MFA。')
    await loadMfaStatus()
    notify.success('双重身份验证已关闭')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '关闭 MFA 失败')
  } finally {
    mfaLoading.value = false
  }
}

async function regenerateRecoveryCodes() {
  const token = accountStore.bearerToken
  if (!token) return
  const code = await requestMfaCode('重新生成恢复码', '请输入当前 TOTP 验证码或一条未使用的恢复码。')
  if (!code) return

  mfaLoading.value = true
  try {
    const response = await fetch(
      new URL('/api/Auth/mfa/recovery-codes/regenerate', apiConfiguration.basePath),
      {
        method: 'POST',
        headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
        body: JSON.stringify({ code }),
      },
    )
    if (!response.ok) throw new Error('验证码无效，未重新生成恢复码。')
    const result = await response.json() as { recoveryCodes: string[] }
    await showRecoveryCodes(
      '保存新的 MFA 恢复码',
      '请立即保存新恢复码。旧恢复码已全部失效。',
      result.recoveryCodes,
    )
    await loadMfaStatus()
    notify.success('恢复码已重新生成')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '重新生成恢复码失败')
  } finally {
    mfaLoading.value = false
  }
}

async function loadGitHubStatus() {
  const token = accountStore.bearerToken
  if (!token) return

  githubLoading.value = true
  try {
    const response = await fetch(
      new URL('/api/Auth/github/status', apiConfiguration.basePath),
      { headers: { Authorization: `Bearer ${token}` } },
    )
    if (!response.ok) throw new Error('无法读取 GitHub 绑定状态。')
    githubStatus.value = await response.json() as { isLinked: boolean; login?: string }
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '读取 GitHub 绑定状态失败')
  } finally {
    githubLoading.value = false
  }
}

async function startGitHubLink() {
  const token = accountStore.bearerToken
  if (!token) {
    notify.warning('登录状态已失效，请重新登录。')
    return
  }

  // Open synchronously from the click handler so the browser does not block the popup.
  const popup = window.open(
    'about:blank',
    'aqlife-github-link',
    'popup,width=600,height=720',
  )
  if (!popup) {
    notify.warning('浏览器阻止了授权弹窗，请允许此网站打开弹窗后重试。')
    return
  }

  githubLoading.value = true
  try {
    const response = await fetch(
      new URL('/api/Auth/github/link/start', apiConfiguration.basePath),
      {
        method: 'POST',
        headers: { Authorization: `Bearer ${token}` },
        credentials: 'include',
      },
    )
    if (!response.ok) throw new Error('无法启动 GitHub 账户绑定。')

    const result = await response.json() as { authorizationUrl: string }
    if (!result.authorizationUrl) throw new Error('服务器未返回 GitHub 授权地址。')
    popup.location.href = result.authorizationUrl
  } catch (error) {
    popup.close()
    notify.error(error instanceof Error ? error.message : 'GitHub 账户绑定启动失败')
  } finally {
    githubLoading.value = false
  }
}

async function unlinkGitHub() {
  if (!window.confirm('确定解除当前 AqLife 账户与 GitHub 的绑定吗？解除后将无法继续使用该 GitHub 账户快捷登录。')) {
    return
  }

  let passwordInput: string
  try {
    const result = await ElMessageBox.prompt(
      '请输入当前 AqLife 密码以确认解绑。',
      '确认解除 GitHub 绑定',
      {
        confirmButtonText: '解除绑定',
        cancelButtonText: '取消',
        inputType: 'password',
        inputPlaceholder: '当前 AqLife 密码',
        inputValidator: value => !!value?.trim() || '请输入当前 AqLife 密码。',
      },
    )
    passwordInput = result.value
  } catch {
    return
  }

  const token = accountStore.bearerToken
  if (!token) {
    notify.warning('登录状态已失效，请重新登录。')
    return
  }

  githubLoading.value = true
  try {
    const response = await fetch(
      new URL('/api/Auth/github/link', apiConfiguration.basePath),
      {
        method: 'DELETE',
        headers: {
          Authorization: `Bearer ${token}`,
          'Content-Type': 'application/json',
        },
        credentials: 'include',
        body: JSON.stringify({ password: passwordInput }),
      },
    )

    if (response.status === 400) {
      throw new Error('当前 AqLife 密码不正确，未解除绑定。')
    }
    if (!response.ok) {
      throw new Error('GitHub 解绑失败，请稍后重试。')
    }

    githubStatus.value = { isLinked: false }
    notify.success('GitHub 账户已解除绑定')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : 'GitHub 解绑失败')
  } finally {
    githubLoading.value = false
  }
}

function handleOAuthMessage(event: MessageEvent) {
  if (event.origin !== window.location.origin) return
  if (event.data?.type === 'aqlife:github-linked') {
    notify.success('GitHub 账户绑定成功')
    void loadGitHubStatus()
  } else if (event.data?.type === 'aqlife:github-link-error') {
    notify.error(typeof event.data.error === 'string' ? event.data.error : 'GitHub 绑定失败。')
  }
}

onMounted(() => {
  void loadGitHubStatus()
  void loadMfaStatus()
  window.addEventListener('message', handleOAuthMessage)
})

onUnmounted(() => {
  window.removeEventListener('message', handleOAuthMessage)
})

function preview(): string {
  const avatar = accountStore.systemAccount?.avatar
  if (avatar == null) return ''
  const fileStore = useFileStore()
  return fileStore.previewUrl.get(avatar) ?? (import.meta.env.VITE_API + '/api/File/preview?UID=' + avatar)
}

async function update() {
  try {
    if (avatarFile.value) await accountApi.apiAccountAvatarPatch({ avatar: avatarFile.value })
    const accountProfile: AccountProfile = {
      name: accountStore.systemAccount?.name,
      desc: accountStore.systemAccount?.desc,
    }
    await accountApi.apiAccountProfilePatch({ accountProfile })
    accountStore.systemAccount = await accountApi.apiAccountGet()
    avatarFile.value = null
    isActive.value = true
    notify.success('Profile updated')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : 'Profile update failed')
  }
}

async function updatePassword() {
  if (!password.oldPassword || !password.newPassword || !password.confirmPassword) {
    notify.warning('请完整填写密码信息')
    return
  }
  if (password.newPassword !== password.confirmPassword) {
    notify.warning('两次输入的新密码不一致')
    return
  }

  passwordSaving.value = true
  try {
    await accountApi.apiAccountPwdPatch({
      updatePwdCommand: {
        oldPassword: password.oldPassword,
        newPassword: password.newPassword,
      },
    })
    password.oldPassword = ''
    password.newPassword = ''
    password.confirmPassword = ''
    notify.success('密码已更新')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '密码更新失败')
  } finally {
    passwordSaving.value = false
  }
}
</script>

<style scoped>
.profile-page { display: grid; gap: 18px; }
.profile-card { max-width: 900px; padding: 24px; background: var(--mgs-surface); border: 1px solid var(--mgs-border); border-radius: 10px; box-shadow: var(--mgs-shadow); }
.profile-intro { display: flex; align-items: flex-start; justify-content: space-between; gap: 16px; margin-bottom: 24px; }
.profile-intro h2 { margin: 0; font-size: 16px; }
.profile-intro p { margin: 5px 0 0; color: var(--mgs-muted); font-size: 12px; }
.profile-form { display: grid; grid-template-columns: 140px minmax(0, 1fr); gap: 28px; }
.profile-avatar :deep(.el-form-item__content) { justify-content: center; }
.profile-fields { min-width: 0; }
.password-form { max-width: 520px; }
.github-status { display: flex; align-items: center; justify-content: space-between; gap: 16px; }
.github-status p { margin: 0; color: var(--mgs-secondary); font-size: 13px; }
.github-status strong { color: var(--mgs-text); }
.mfa-recovery-count { display: block; margin-top: 6px; color: var(--mgs-muted); font-size: 12px; }
.mfa-actions { display: flex; flex-wrap: wrap; gap: 8px; }
.mfa-setup-content { display: grid; justify-items: center; gap: 12px; text-align: center; }
.mfa-setup-content p { margin: 0; line-height: 1.6; }
.mfa-setup-content code { overflow-wrap: anywhere; font-size: 13px; }
.mfa-recovery-content { display: grid; gap: 12px; }
.mfa-recovery-content p { margin: 0; line-height: 1.6; }
.mfa-recovery-row { display: flex; align-items: stretch; gap: 8px; }
.mfa-recovery-row :deep(.el-textarea) { min-width: 0; flex: 1; }
.mfa-recovery-row :deep(textarea) { font-family: ui-monospace, SFMono-Regular, Menlo, monospace; line-height: 1.8; }
.mfa-recovery-hint { color: var(--mgs-muted); font-size: 12px; }
@media (max-width: 520px) { .github-status { align-items: flex-start; flex-direction: column; } }
.form-actions { display: flex; align-items: center; justify-content: flex-end; gap: 12px; margin-top: 18px; }
.hint { margin-right: auto; color: var(--mgs-muted); font-size: 12px; }
@media (max-width: 640px) {
  .profile-form { grid-template-columns: 1fr; }
  .profile-avatar :deep(.el-form-item__content) { justify-content: flex-start; }
}
</style>
