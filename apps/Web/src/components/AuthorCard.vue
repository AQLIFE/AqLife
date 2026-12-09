<template>
  <div class="author-card">
    <div class="profile">
      <ElImage v-if="userInfo?.avatar" :src="previewRequest(userInfo.avatar)" class="avatar">
        <template #error><ElIcon class="avatar-error"><Picture /></ElIcon></template>
      </ElImage>
      <div v-else class="avatar avatar-placeholder"><ElIcon><Picture /></ElIcon></div>
      <div class="author-info">
        <div class="author-name">{{ userInfo?.name }}</div>
        <div class="author-desc">{{ userInfo?.desc }}</div>
      </div>
    </div>
    <div v-if="userInfo?.subscriptions?.length" class="subscriptions">
      <ElLink v-for="item in userInfo.subscriptions" :key="item.subscriptionPlatform!" class="subscription"
        target="_blank" underline="never" :href="item.subscriptionLink ?? ''">
        <ElImage :src="item.subscriptionIcon ? previewRequest(item.subscriptionIcon) : ''" class="subscription-icon">
          <template #error><ElIcon><Picture /></ElIcon></template>
        </ElImage>
      </ElLink>
    </div>
  </div>
</template>
<script lang="ts" setup>
import { ElImage, ElIcon, ElLink } from 'element-plus'
import { apiConfiguration } from '@/services/api'
import { Picture } from '@element-plus/icons-vue'
import { storeToRefs } from 'pinia'
import { useAuthorInfoStore } from '@/stores/accountStore'
const authorInfoStore = useAuthorInfoStore()
const { userInfo } = storeToRefs(authorInfoStore)
const previewRequest = (guid: string) => apiConfiguration.basePath + '/api/file/preview?uid=' + encodeURIComponent(guid)
</script>
<style scoped>
.author-card { width:100%; min-width:0; display:flex; flex-direction:column; align-items:center; padding:23px 17px 20px; }
.profile { display:flex; width:100%; min-width:0; flex-direction:column; align-items:center; gap:11px; padding:0 2px 15px; text-align:center; }
.avatar { display:grid; width:72px; height:72px; flex:0 0 auto; place-items:center; overflow:hidden; border:3px solid var(--app-surface); border-radius:23px; background:var(--app-accent-soft); box-shadow:0 0 0 1px var(--app-border),0 7px 18px rgb(27 48 37 / 8%); color:var(--app-accent); }
.avatar :deep(.el-image__inner) { width:100%; height:100%; object-fit:cover; }
.avatar-placeholder { font-size:28px; }
.avatar-error { display:grid; width:100%; height:100%; place-items:center; font-size:28px; }
.author-info { display:flex; width:100%; min-width:0; flex-direction:column; gap:6px; }
.author-name { overflow:hidden; color:var(--app-text); font-size:17px; font-weight:720; letter-spacing:-.02em; text-overflow:ellipsis; white-space:nowrap; }
.author-desc { display:-webkit-box; overflow:hidden; color:var(--app-text-muted); font-size:11px; line-height:1.7; -webkit-box-orient:vertical; -webkit-line-clamp:3; }
.subscriptions { display:flex; min-width:0; flex-wrap:wrap; justify-content:center; gap:8px; padding:0 4px; }
.subscription { display:grid; width:34px; height:34px; flex:0 0 auto; place-items:center; overflow:hidden; border:1px solid var(--app-border); border-radius:10px; background:var(--app-surface-muted); transition:transform 160ms ease,border-color 160ms ease,background 160ms ease; }
.subscription:hover { transform:translateY(-2px); border-color:var(--app-accent); background:var(--app-accent-soft); }
.subscription-icon { width:21px; height:21px; }
.subscription-icon :deep(.el-image__inner) { width:100%; height:100%; object-fit:contain; }
@media (max-width:760px) { .author-card { padding:22px 18px 18px; } }
</style>