<template>
  <div class="author-card">
    <div class="profile">
      <ElImage v-if="userInfo?.avatar" :src="previewRequest(userInfo.avatar)" class="avatar">
        <template #error>
          <ElIcon class="avatar-error">
            <Picture />
          </ElIcon>
        </template>
      </ElImage>

      <div class="author-info">
        <div class="author-name">
          {{ userInfo?.name }}
        </div>

        <div class="author-desc">
          {{ userInfo?.desc }}
        </div>
      </div>
    </div>

    <div v-if="userInfo?.subscriptions?.length" class="subscriptions">
      <ElLink v-for="item in userInfo.subscriptions" :key="item.subscriptionPlatform!" class="subscription"
        target="_blank" underline="never" :href="item.subscriptionLink ?? ''">
        <ElImage :src="item.subscriptionIcon
            ? previewRequest(item.subscriptionIcon)
            : ''
          " class="subscription-icon">
          <template #error>
            <ElIcon>
              <Picture />
            </ElIcon>
          </template>
        </ElImage>
      </ElLink>
    </div>
  </div>
</template>

<script lang="ts" setup>
import {
  ElImage,
  ElIcon,
  ElLink,
} from 'element-plus'
import { apiConfiguration } from '@/services/api'


import {
  Picture,
} from '@element-plus/icons-vue'

import {
  storeToRefs,
} from 'pinia'

import {
  useAuthorInfoStore,
} from '@/stores/accountStore'

const authorInfoStore = useAuthorInfoStore()

const { userInfo } =
  storeToRefs(authorInfoStore)

const previewRequest = (guid: string)=>{
  return `${apiConfiguration.basePath}/api/file/preview?uid=${guid}`

}
</script>

<style scoped>
.author-card {
  width: 100%;

  min-width: 0;
  min-height: 0;

  display: flex;
  flex-direction: column;

  overflow: hidden;

  /* background-color: var(--topColor); */
}


/* =========================
   用户信息
   ========================= */

.profile {
  display: grid;

  grid-template-columns: 72px minmax(0, 1fr);

  gap: 16px;

  align-items: center;

  padding: 20px;
}


/* 头像 */

.avatar {
  width: 72px;
  height: 72px;

  flex-shrink: 0;

  overflow: hidden;
}

.avatar :deep(.el-image__inner) {
  width: 100%;
  height: 100%;

  object-fit: cover;
}

.avatar-error {
  width: 100%;
  height: 100%;

  display: flex;

  align-items: center;
  justify-content: center;

  font-size: 36px;
}


/* 用户信息 */

.author-info {
  min-width: 0;

  display: flex;
  flex-direction: column;

  gap: 8px;
}

.author-name {
  overflow: hidden;

  font-size: 20px;
  font-weight: 600;

  text-overflow: ellipsis;
  white-space: nowrap;
}

.author-desc {
  overflow: hidden;

  color: var(--back_color_lv5);

  font-size: 13px;

  line-height: 1.5;

  display: -webkit-box;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 2;
}


/* =========================
   订阅链接
   ========================= */

.subscriptions {
  min-width: 0;

  display: flex;
  flex-wrap: wrap;

  gap: 12px;

  padding: 0 20px 20px;
}

.subscription {
  width: 36px;
  height: 36px;

  display: flex;

  align-items: center;
  justify-content: center;

  flex-shrink: 0;
}

.subscription-icon {
  width: 28px;
  height: 28px;
}

.subscription-icon :deep(.el-image__inner) {
  width: 100%;
  height: 100%;

  object-fit: contain;
}


/* Shared AqLife guest UI theme */
.profile { padding: 22px 20px 16px; gap: 15px; }
.avatar { border-radius: 50%; border: 3px solid var(--app-surface); box-shadow: 0 0 0 1px var(--app-border); }
.avatar-error { border-radius: 50%; background: var(--app-accent-soft); color: var(--app-accent); }
.author-name { color: var(--app-text); font-size: 18px; font-weight: 680; letter-spacing: -.02em; }
.author-desc { color: var(--app-text-muted); line-height: 1.7; }
.subscriptions { padding: 4px 20px 20px; gap: 9px; }
.subscription { width: 38px; height: 38px; border: 1px solid var(--app-border); border-radius: 10px; background: var(--app-surface-muted); transition: border-color var(--app-transition), background var(--app-transition), transform var(--app-transition); }
.subscription:hover { transform: translateY(-2px); border-color: var(--el-color-primary-light-5); background: var(--app-accent-soft); }
.subscription-icon { width: 23px; height: 23px; }
</style>