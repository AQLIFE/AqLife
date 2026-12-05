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
import { Lock, Unlock } from '@element-plus/icons-vue'
import { onMounted, onUnmounted, reactive, ref, type Ref } from 'vue'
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
const githubStatus = ref<{ isLinked: boolean; login?: string }>({ isLinked: false })
const password = reactive({ oldPassword: '', newPassword: '', confirmPassword: '' })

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
@media (max-width: 520px) { .github-status { align-items: flex-start; flex-direction: column; } }
.form-actions { display: flex; align-items: center; justify-content: flex-end; gap: 12px; margin-top: 18px; }
.hint { margin-right: auto; color: var(--mgs-muted); font-size: 12px; }
@media (max-width: 640px) {
  .profile-form { grid-template-columns: 1fr; }
  .profile-avatar :deep(.el-form-item__content) { justify-content: flex-start; }
}
</style>
