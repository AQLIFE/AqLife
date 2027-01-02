<script setup lang="ts">
import { onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElButton, ElEmpty, ElMessage } from 'element-plus'
import { ArrowLeft, ArrowRight } from '@element-plus/icons-vue'
import { FavoriteApi, FileApi, FileScope, TagApi, CategoryApi, CategoryQueryType, TagQueryType, type CategoryDto, type FavoriteDto, type TagDto } from '@/api'
import { apiConfiguration } from '@/services/api'
import { FavoriteDetailContent } from '@aqlife/ui-shared'
import { useArticleStore } from '@/stores/articleStore'

const route = useRoute()
const articleStore = useArticleStore()
const router = useRouter()
const favoriteApi = new FavoriteApi(apiConfiguration)
const fileApi = new FileApi(apiConfiguration)
const tagApi = new TagApi(apiConfiguration)
const categoryApi = new CategoryApi(apiConfiguration)

const favorite = ref<FavoriteDto | null>(null)
const tags = ref<TagDto[]>([])
const categories = ref<CategoryDto[]>([])
const imageUrls = ref<Record<string, string>>({})
const loading = ref(false)
const notFound = ref(false)
const previousFavorite = ref<FavoriteDto | null>(null)
const nextFavorite = ref<FavoriteDto | null>(null)
const objectUrls = new Set<string>()

function releaseImageUrls() {
  for (const url of objectUrls) URL.revokeObjectURL(url)
  objectUrls.clear()
  imageUrls.value = {}
}

async function loadImages() {
  const media = [...(favorite.value?.media ?? [])]
    .filter(item => !!item.fileId)
    .sort((a, b) => (a.role === 'VideoCover' ? -1 : 0) - (b.role === 'VideoCover' ? -1 : 0) || (a.sortOrder ?? 0) - (b.sortOrder ?? 0))
  await Promise.all(media.map(async item => {
    const fileId = item.fileId
    if (!fileId || imageUrls.value[fileId]) return
    if (item.role === 'Video' || item.role === 'VideoCover') {
      try {
        const access = await fileApi.apiFileAccessGet({ uid: fileId, scope: FileScope.Video })
        if (access.url) { imageUrls.value[fileId] = access.url; return }
      } catch { /* Continue with an image preview fallback. */ }
      return
    }
    try {
      const blob = await fileApi.apiFilePreviewGet({ uID: fileId })
      const url = URL.createObjectURL(blob)
      objectUrls.add(url)
      imageUrls.value[fileId] = url
    } catch {
      // Keep the remaining gallery available when one file is missing.
    }
  }))
}

async function loadNeighbors(uid: string) {
  previousFavorite.value = null
  nextFavorite.value = null

  const pageSize = 24
  let page = 1
  while (true) {
    const result = await favoriteApi.apiFavoriteGet({ page, pageSize })
    const items = result.items ?? []
    const currentIndex = items.findIndex(item => item.uid === uid)

    if (currentIndex >= 0) {
      previousFavorite.value = currentIndex > 0 ? items[currentIndex - 1] : null
      nextFavorite.value = currentIndex < items.length - 1
        ? items[currentIndex + 1]
        : null

      if (currentIndex === 0 && page > 1) {
        const previousPage = await favoriteApi.apiFavoriteGet({ page: page - 1, pageSize })
        const previousItems = previousPage.items ?? []
        previousFavorite.value = previousItems[previousItems.length - 1] ?? null
      }
      if (currentIndex === items.length - 1 && result.hasMore) {
        const nextPage = await favoriteApi.apiFavoriteGet({ page: page + 1, pageSize })
        nextFavorite.value = nextPage.items?.[0] ?? null
      }
      return
    }

    if (!result.hasMore || items.length === 0) return
    page += 1
  }
}

function openNeighbor(item: FavoriteDto | null) {
  if (item?.uid) void router.push('/favorite/' + encodeURIComponent(item.uid))
}

async function loadFavorite(uid: string) {
  loading.value = true
  notFound.value = false
  favorite.value = null
  articleStore.favoriteTitle = ''
  releaseImageUrls()

  try {
    const result = await favoriteApi.apiFavoriteGet({ uID: uid, page: 1, pageSize: 1 })
    favorite.value = result.items?.find(item => item.uid === uid) ?? null
    articleStore.favoriteTitle = favorite.value?.title || '未命名收藏'
    try {
      const [tagResult, categoryResult] = await Promise.all([
        tagApi.apiTagGet({ page: 1, pageSize: 100, searchType: TagQueryType.Favorite }),
        categoryApi.apiCategoryGet({ searchType: CategoryQueryType.Favorite }),
      ])
      tags.value = tagResult.items ?? []
      categories.value = categoryResult.items ?? []
    } catch {
      tags.value = []
    }
    notFound.value = !favorite.value
    if (favorite.value) {
      await Promise.all([
        loadImages(),
        loadNeighbors(uid).catch(() => {
          previousFavorite.value = null
          nextFavorite.value = null
        }),
      ])
    }
  } catch (error) {
    notFound.value = true
    ElMessage.warning(error instanceof Error ? error.message : '收藏详情加载失败')
  } finally {
    loading.value = false
  }
}


watch(
  () => route.params.uid,
  value => {
    if (typeof value === 'string' && value) void loadFavorite(value)
  },
  { immediate: true },
)

onBeforeUnmount(() => {
  releaseImageUrls()
  articleStore.favoriteTitle = ''
})
</script>

<template>
  <section class="favorite-detail-page">
    

    <div v-if="loading" class="detail-state">
      <span>正在加载收藏详情…</span>
    </div>
    <ElEmpty v-else-if="notFound || !favorite" description="没有找到这条收藏，或它尚未公开">
      <ElButton type="primary" @click="router.push('/favorite')">返回收藏列表</ElButton>
    </ElEmpty>

    <div v-else-if="favorite" class="detail-content">
      <FavoriteDetailContent :favorite="favorite" :tags="tags" :categories="categories" :image-urls="imageUrls" web-presentation />
      <footer class="detail-footer">
        <ElButton class="neighbor-button" plain :icon="ArrowLeft" :disabled="!previousFavorite"
          :title="previousFavorite ? '上一篇：' + (previousFavorite.title || '未命名收藏') : '已经是第一篇'"
          @click="openNeighbor(previousFavorite)">
          {{ previousFavorite ? '上一篇：' + (previousFavorite.title || '未命名收藏') : '已经是第一篇' }}
        </ElButton>
        <ElButton class="neighbor-button" plain :icon="ArrowRight" :disabled="!nextFavorite"
          :title="nextFavorite ? '下一篇：' + (nextFavorite.title || '未命名收藏') : '已经是最后一篇'"
          @click="openNeighbor(nextFavorite)">
          {{ nextFavorite ? '下一篇：' + (nextFavorite.title || '未命名收藏') : '已经是最后一篇' }}
        </ElButton>
      </footer>
    </div>

  </section>
</template>

<style scoped>
.favorite-detail-page { height: 100%; min-height: 0; box-sizing: border-box; overflow-y: auto; overflow-x: hidden; overscroll-behavior-y: contain; padding: 26px clamp(16px, 4vw, 48px) 56px; background: var(--el-bg-color); color: var(--el-text-color-primary); }
.detail-content { width: min(100%, 920px); margin: 0 auto; }
.detail-state { display: grid; place-items: center; min-height: 240px; color: var(--el-text-color-secondary); }
.detail-header { padding: 10px 0 28px; border-bottom: 1px solid var(--el-border-color-lighter); }
.detail-eyebrow { display: flex; flex-wrap: wrap; gap: 14px; color: var(--el-text-color-placeholder); font-size: 12px; }
.detail-header h1 { margin: 14px 0 12px; font-family: Georgia, "Noto Serif SC", serif; font-size: clamp(28px, 4vw, 42px); font-weight: 500; line-height: 1.35; }
.detail-description { max-width: 760px; margin: 0; color: var(--el-text-color-secondary); font-size: 15px; line-height: 1.9; white-space: pre-wrap; }
.detail-tags { display: flex; flex-wrap: wrap; gap: 7px; margin-top: 18px; }
.detail-gallery-section, .detail-info { padding-top: 28px; }
.section-heading { display: flex; align-items: baseline; justify-content: space-between; gap: 12px; margin-bottom: 16px; }
.section-heading h2 { margin: 0; font-size: 18px; font-weight: 600; }
.section-heading > span { color: var(--el-text-color-placeholder); font-size: 12px; }
.detail-gallery { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 12px; }
.gallery-item { position: relative; overflow: hidden; min-width: 0; aspect-ratio: 4 / 3; border-radius: 8px; background: var(--el-fill-color-light); }
.gallery-image, .gallery-image :deep(.el-image__inner) { display: block; width: 100%; height: 100%; }
.gallery-image { cursor: zoom-in; }
.gallery-placeholder { display: grid; place-items: center; width: 100%; height: 100%; color: var(--el-text-color-placeholder); font-size: 12px; }
.gallery-label { position: absolute; left: 9px; bottom: 9px; padding: 4px 8px; border-radius: 4px; background: rgb(0 0 0 / 58%); color: #fff; font-size: 11px; pointer-events: none; }
.detail-info dl { margin: 0; border-top: 1px solid var(--el-border-color-lighter); }
.detail-info dl > div { display: grid; grid-template-columns: 112px minmax(0, 1fr); gap: 16px; padding: 13px 0; border-bottom: 1px solid var(--el-border-color-lighter); font-size: 13px; }
.detail-info dt { color: var(--el-text-color-placeholder); }
.detail-info dd { min-width: 0; margin: 0; overflow-wrap: anywhere; }
.detail-info dd a { color: var(--el-color-primary); text-decoration: none; }
.detail-footer { display: flex; justify-content: space-between; align-items: center; gap: 12px; padding-top: 28px; }
@media (max-width: 700px) { .detail-gallery { grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 9px; } }
@media (max-width: 420px) { .detail-gallery { grid-template-columns: minmax(0, 1fr); } .detail-info dl > div { grid-template-columns: 84px minmax(0, 1fr); } }


/* Shared AqLife guest UI theme */
.favorite-detail-page { background: var(--app-canvas); color: var(--app-text); }
.detail-state { color: var(--app-text-muted); }
.detail-header { border-bottom-color: var(--app-border); }
.detail-eyebrow { color: var(--app-text-subtle); }
.detail-header h1 { color: var(--app-text); letter-spacing: -.025em; }
.detail-description { color: var(--app-text-muted); }
.section-heading h2 { color: var(--app-text); }
.section-heading > span { color: var(--app-text-subtle); }
.gallery-item { border: 1px solid var(--app-border); border-radius: var(--app-radius-md); background: var(--app-surface-muted); }
.gallery-label { border-radius: 6px; }
.detail-info dl, .detail-info dl > div { border-color: var(--app-border); }
.detail-info dt { color: var(--app-text-subtle); }
.detail-info dd { color: var(--app-text); }
.detail-info dd a { color: var(--app-accent); }
@media (max-width: 700px) {
  .favorite-detail-page { padding: 20px 15px 36px; }
  .detail-header { padding-bottom: 22px; }
  .detail-header h1 { font-size: clamp(26px, 8vw, 34px); }
  .detail-description { font-size: 14px; line-height: 1.8; }
  .detail-gallery-section, .detail-info { padding-top: 22px; }
  .detail-footer {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    align-items: stretch;
    gap: 8px;
    padding-top: 22px;
  }
  .detail-footer :deep(.neighbor-button) {
    box-sizing: border-box;
    width: 100%;
    min-width: 0;
    height: 40px;
    margin: 0;
    padding: 0 9px;
    justify-content: center;
  }
  .detail-footer :deep(.neighbor-button .el-button__text),
  .detail-footer :deep(.neighbor-button > span:last-child) {
    display: block;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
  .detail-footer :deep(.neighbor-button .el-icon) { flex: 0 0 auto; }
}
</style>
