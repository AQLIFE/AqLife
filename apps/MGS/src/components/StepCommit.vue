<template>
  <ElRow>
    <ElCol :span="8">
      <ElImage :src="registerStore.PreviewUrls.get(registerStore.avatar!.name)" style="height: 8vw;width: 8vw;"/>
    </ElCol>
    <ElCol :span="16">
      <ElCol>{{ registerStore.profile.name }}</ElCol>
      <ElCol>{{ registerStore.profile.desc}}</ElCol>
    </ElCol>
    <ElCol :span="24">
      <ElCol v-for="(item,index) in registerStore.subscriptions" :key="index" style="display: flex;flex-direction:row;">
        <ElImage :src="registerStore.PreviewUrls.get(registerStore.fileList[index]?.name)" style="width: 30px; height: 30px;"/>
        <ElCol :span="6">{{ item.subscriptionPlatform }}</ElCol>
        <ElCol :span="6">{{ item.aliasName }}</ElCol>
        <ElCol :span="6">{{ item.subscriptionLink }}</ElCol>
      </ElCol>
    </ElCol>
    <ElCol>
      <ElButton @click="$emit('prev')" :icon="ArrowLeft"/>
      <ElButton @click="commit">commit</ElButton>
    </ElCol>
  </ElRow>
</template>

<script setup lang="ts">
import { notify } from '@aqlife/ui-shared'
import { ElButton, ElCol, ElImage } from 'element-plus'
import {useRegisterStore} from '@/stores/useRegisterStore'
import { ArrowLeft } from '@element-plus/icons-vue';
import { apiConfiguration } from '@/services/api';
import { AccountApi, FileApi } from '@/api';
import { useAccountStore } from '@/stores/useAccountStore';
import { useRouter } from 'vue-router';
import { uploadFilesDirect } from '@/utils/directFileUpload';
const registerStore = useRegisterStore()
const accountStore = useAccountStore()
const router = useRouter()
defineEmits(['prev'])
async function commit(){
  const accountApi = new AccountApi(apiConfiguration)
  const fileApi = new FileApi(apiConfiguration)
  const randomName =await accountApi.apiAccountPost({createAccountCommand:registerStore.profile})// 注册后获得随机账户名
  const loginResponse = await fetch(
    new URL('/api/Account/login', apiConfiguration.basePath),
    {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'include',
      body: JSON.stringify({
        accountName: randomName,
        secretKey: registerStore.profile.pwd,
      }),
    },
  )
  if (!loginResponse.ok) throw new Error('账户已创建，但自动登录失败，请返回登录页面。')

  const loginResult = await loginResponse.json() as {
    accessToken?: string
    challengeRequired: boolean
    challengeId?: string
  }
  if (loginResult.challengeRequired || !loginResult.accessToken) {
    throw new Error('新账户自动登录未能完成，请返回登录页面继续验证。')
  }
  accountStore.setToken(loginResult.accessToken)
  await accountApi.apiAccountAvatarPatch({avatar:registerStore.avatar as Blob})
  const gids = await uploadFilesDirect(
    registerStore.fileList,
    {},
    file => fileApi.apiFileUploadPost({ file }),
  )
  registerStore.subscriptions.forEach((element,index) => {
    element.subscriptionIcon = gids[index]
  });
  await accountApi.apiAccountSubscriptionsPut({subscriptionDto:registerStore.subscriptions})

  notify.success('提交成功,请从控制台获取你的登录账户名,请注意保存,若丢失请自行处理')
  accountStore.systemAccount = await accountApi.apiAccountGet()
  console.log('You LoginName:',randomName)//保留
  router.push('/home')
}
</script>
