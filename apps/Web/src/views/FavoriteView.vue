<script setup lang="ts">
import { computed, onBeforeMount, ref } from 'vue'
import { storeToRefs } from 'pinia'
import { useFavoriteStore } from '@/stores/favoriteStore'
import { useRoute, useRouter } from 'vue-router'
import { ElButton, ElEmpty, ElMessage, ElOption, ElSelect, ElTag, ElScrollbar } from 'element-plus'
import { ArrowRight, Refresh } from '@element-plus/icons-vue'
import { FavoriteApi, FileApi, FileScope, TagApi, CategoryApi, CategoryQueryType, TagQueryType, type FavoriteDto } from '@/api'
import { apiConfiguration } from '@/services/api'

const router = useRouter()
const route = useRoute()
const dateFilter = computed(() => typeof route.query.date === 'string' ? route.query.date : '')
const favoriteApi = new FavoriteApi(apiConfiguration)
const fileApi = new FileApi(apiConfiguration)
const tagApi = new TagApi(apiConfiguration)
const categoryApi = new CategoryApi(apiConfiguration)

const favoriteStore = useFavoriteStore()
const { items, tags, categories, loading, loadError, hasMore, page, selectedCategory, selectedTag, imageUrls, loaded, filtersLoaded } = storeToRefs(favoriteStore)
const videoUrls = ref<Record<string, string>>({})
let requestVersion = 0


function getDateKey(value?: Date | string) {
  if (!value) return ''
  if (typeof value === 'string' && value.length >= 10 && value[4] === '-') return value.slice(0, 10)
  const date = value instanceof Date ? value : new Date(value)
  return Number.isNaN(date.getTime()) ? '' : date.toLocaleDateString('sv-SE')
}

async function loadDateFilteredItems() {
  const currentVersion = ++requestVersion
  loading.value = true
  loadError.value = false
  try {
    const all: FavoriteDto[] = []
    let currentPage = 1
    let more = true
    while (more && currentPage <= 50) {
      const result = await favoriteApi.apiFavoriteGet({ page: currentPage, pageSize: 100, categoryId: selectedCategory.value || undefined, tagId: selectedTag.value || undefined })
      all.push(...(result.items ?? []))
      more = result.hasMore ?? false
      currentPage++
    }
    if (currentVersion !== requestVersion) return
    items.value = all.filter(item => getDateKey(item.createdAt) === dateFilter.value)
    hasMore.value = false
    page.value = currentPage
    loaded.value = true
    await loadImages(items.value, currentVersion)
  } catch (error) {
    if (currentVersion === requestVersion) {
      loadError.value = true
      ElMessage.warning(error instanceof Error ? error.message : '当天收藏加载失败')
    }
  } finally {
    if (currentVersion === requestVersion) loading.value = false
  }
}

async function refreshItems() {
  if (dateFilter.value) await loadDateFilteredItems()
  else await loadItems(true)
}

const tagName = (id: string) => tags.value.find(tag => tag.uid === id)?.name ?? '标签'

async function loadItems(reset = false) {
  if (loading.value && !reset) return
  const currentVersion = ++requestVersion
  if (reset) {
    page.value = 1
    items.value = []
    loadError.value = false
    loaded.value = false
  }
  loading.value = true
  try {
    const result = await favoriteApi.apiFavoriteGet({
      page: page.value,
      pageSize: 24,
      categoryId: selectedCategory.value || undefined,
      tagId: selectedTag.value || undefined,
    })
    if (currentVersion !== requestVersion) return
    const received = result.items ?? []
    items.value = reset ? received : [...items.value, ...received]
    hasMore.value = result.hasMore ?? false
    page.value = (result.page ?? page.value) + 1
    loaded.value = true
    await loadImages(received, currentVersion)
  } catch (error) {
    if (currentVersion !== requestVersion) return
    loadError.value = true
    loaded.value = false
    ElMessage.warning(error instanceof Error ? error.message : '收藏内容加载失败')
  } finally {
    if (currentVersion === requestVersion) loading.value = false
  }
}

async function loadImages(favorites: FavoriteDto[], version: number) {
  await Promise.all(favorites.map(async item => {
    const uid = item.uid
    const mediaItems = [...(item.media ?? [])].sort((a, b) =>
      (a.role === 'VideoCover' ? -1 : 0) - (b.role === 'VideoCover' ? -1 : 0) || (a.sortOrder ?? 0) - (b.sortOrder ?? 0))
    const video = mediaItems.find(value => value.fileId && (value.role === 'VideoCover' || value.role === 'Video'))
    if (!uid) return
    if (video?.fileId && !videoUrls.value[uid]) {
      try {
        const access = await fileApi.apiFileAccessGet({ uid: video.fileId, scope: FileScope.Video })
        if (access.url) {
          if (version === requestVersion) videoUrls.value[uid] = access.url
          return
        }
      } catch { /* If video access is unavailable, fall back to an image cover. */ }
    }
    const media = mediaItems.find(value => value.fileId && (value.role === 'Cover' || value.role === 'Image'))
    if (!media?.fileId || imageUrls.value[uid]) return
    try {
      const blob = await fileApi.apiFilePreviewGet({ uID: media.fileId })
      const url = URL.createObjectURL(blob)
      if (version !== requestVersion) {
        URL.revokeObjectURL(url)
        return
      }
      imageUrls.value[uid] = url
    } catch {
      // 收藏条目仍保留文字内容；文件可能已被删除或不再公开。
    }
  }))
}

function openDetail(uid?: string) {
  if (uid) void router.push('/favorite/' + encodeURIComponent(uid))
}

function changeCategory(value: string) {
  selectedCategory.value = value
  void refreshItems()
}
function changeTag(value: string) {
  selectedTag.value = value
  void refreshItems()
}

onBeforeMount(async () => {
  if (!filtersLoaded.value) {
    try {
      const [tagResult,categoryResult] = await Promise.all([
        tagApi.apiTagGet({ page: 1, pageSize: 100, searchType: TagQueryType.Favorite }),
        categoryApi.apiCategoryGet({ searchType: CategoryQueryType.Favorite }),
      ])
      tags.value = tagResult.items ?? []
      categories.value = categoryResult.items ?? []
      filtersLoaded.value = true
    } catch {
      // 标签筛选不可用时仍可浏览全部收藏。
    }
  }
  if (dateFilter.value) {
    await loadDateFilteredItems()
    return
  }
  if (loaded.value) return
  await loadItems(true)
})
</script>

<template>
  <ElScrollbar class="archive-scrollbar"><section class="archive-page">
    <header class="archive-heading">
      <div>
        <p class="eyebrow">PERSONAL ARCHIVE</p>
        <h1>一些留存</h1>
        <p class="intro">食物、书、游戏、工具，以及那些值得留下来的小东西。</p>
      </div>
      <span class="item-count">{{ items.length }} 件{{ dateFilter ? ' · 当天' : '' }}</span>
    </header>

    <div class="archive-toolbar">
      <ElSelect :model-value="selectedCategory" clearable placeholder="所有分类" @change="changeCategory">
        <ElOption v-for="category in categories" :key="category.uid" :label="category.categoryName ?? '未命名分类'" :value="category.uid ?? ''" />
      </ElSelect>
      <ElSelect :model-value="selectedTag" clearable filterable placeholder="所有标签" @change="changeTag">
        <ElOption v-for="tag in tags" :key="tag.uid ?? tag.name ?? 'tag'" :label="tag.name ?? '未命名标签'" :value="tag.uid ?? ''" />
      </ElSelect>
      <ElButton text :icon="Refresh" :loading="loading" @click="refreshItems">刷新</ElButton>
    </div>

    <div v-if="items.length" class="archive-grid">
      <article v-for="item in items" :key="item.uid" class="archive-card" role="link" tabindex="0" :aria-label="'查看收藏：' + (item.title || '未命名收藏')" @click="openDetail(item.uid)" @keydown.enter.self.prevent="openDetail(item.uid)" @keydown.space.self.prevent="openDetail(item.uid)">
        <div class="card-image" :class="{ 'is-placeholder': !imageUrls[item.uid ?? ''] && !videoUrls[item.uid ?? ''] }">
          <video v-if="videoUrls[item.uid ?? '']" :src="videoUrls[item.uid ?? '']" controls playsinline preload="metadata" :aria-label="item.title ?? '收藏视频'" @click.stop @pointerdown.stop />
          <img v-else-if="imageUrls[item.uid ?? '']" :src="imageUrls[item.uid ?? '']" :alt="item.title ?? '收藏图片'" loading="lazy">
          <span v-else>COLLECTED NOTE</span>
        </div>
        <div class="card-body">
          <div class="card-meta">
            <span>{{ categories.find(e=>e.uid == item.cid)?.categoryName ?? '未分类' }}</span>
            <span v-if="item.createdAt">{{ item.createdAt.toString().slice(0, 10) }}</span>
            <a v-if="item.sourceUrl" class="card-source" :href="item.sourceUrl" target="_blank" rel="noopener noreferrer" aria-label="打开收藏来源" @click.stop><ArrowRight /></a>
          </div>
          <h2>{{ item.title || '未命名收藏' }}</h2>
          <p v-if="item.description">{{ item.description }}</p>
          <div v-if="item.tagIds?.length" class="card-tags">
            <ElTag v-for="id in item.tagIds" :key="id" size="small" effect="plain">{{ tagName(id) }}</ElTag>
          </div>
          <span class="card-open-hint">查看详情<span v-if="item.media?.length"> · {{ item.media.length }} 项媒体</span> <ArrowRight /></span>
        </div>
      </article>
    </div>
    <div v-else-if="!loading && loadError" class="archive-state">
      <ElEmpty description="收藏暂时无法加载，请检查网络后重试">
        <ElButton type="primary" :icon="Refresh" @click="loadItems(true)">重新加载</ElButton>
      </ElEmpty>
    </div>
    <ElEmpty v-else-if="!loading" :description="selectedCategory || selectedTag ? '没有符合条件的收藏' : '这里还没有公开的收藏'" />
    <div class="archive-footer">
      <span v-if="loading">正在整理收藏…</span>
      <ElButton v-else-if="hasMore" plain @click="loadItems()">加载更多</ElButton>
      <span v-else-if="items.length">已经到底了</span>
    </div>
  </section></ElScrollbar>
</template>

<style scoped>
.archive-scrollbar { display:block; width:100%; height:100%; }
.archive-scrollbar :deep(.el-scrollbar__wrap) { overflow-x:hidden; }
.archive-scrollbar :deep(.el-scrollbar__view) { min-height:100%; }
.archive-page {
  min-height: 100%;
  padding: 34px clamp(16px, 4vw, 48px) 48px;
  color: var(--app-text);
}
.archive-heading,
.archive-toolbar,
.archive-grid {
  width: min(100%, 1120px);
  margin-right: auto;
  margin-left: auto;
}
.archive-heading {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 20px;
  margin-bottom: 27px;
}
.eyebrow {
  margin: 0 0 8px;
  color: var(--app-accent);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: .16em;
}
.archive-heading h1 {
  margin: 0;
  font-family: Georgia, "Noto Serif SC", serif;
  font-size: clamp(28px, 4vw, 42px);
  font-weight: 500;
  letter-spacing: .02em;
}
.intro {
  margin: 12px 0 0;
  color: var(--app-text-muted);
  font-size: 14px;
  line-height: 1.8;
}
.item-count {
  padding: 7px 11px;
  border: 1px solid var(--app-border);
  border-radius: 999px;
  background: var(--app-surface);
  color: var(--app-text-muted);
  font-size: 12px;
  white-space: nowrap;
}
.archive-toolbar {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
  align-items: center;
  margin-bottom: 22px;
}
.archive-toolbar :deep(.el-select) {
  width: 170px;
}
.archive-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 17px;
  align-items: stretch;
}
.archive-card {
  position: relative;
  display: flex;
  min-width: 0;
  min-height: 100%;
  flex-direction: column;
  overflow: hidden;
  border: 1px solid var(--app-border);
  border-radius: var(--app-radius-md);
  background: var(--app-surface);
  transition: transform var(--app-transition), box-shadow var(--app-transition), border-color var(--app-transition);
}
.archive-card:hover,
.archive-card:focus-visible {
  transform: translateY(-3px);
  border-color: var(--el-color-primary-light-5);
  box-shadow: var(--app-shadow-md);
  outline: none;
  cursor: pointer;
}
.card-source {
  position: static;
  display: grid;
  place-items: center;
  width: 26px;
  height: 26px;
  flex: 0 0 26px;
  border: 1px solid var(--app-border);
  border-radius: 50%;
  background: var(--app-surface-muted);
  color: var(--app-text-muted);
}
.card-image {
  display: grid;
  aspect-ratio: 16 / 10;
  flex: 0 0 auto;
  place-items: center;
  overflow: hidden;
  background: var(--app-surface-muted);
  color: var(--app-text-subtle);
}
.card-image img, .card-image video {
  display: block;
  width: 100%;
  height: 100%;
  object-fit: cover;
}
.card-image video { background:#000; }
.card-image.is-placeholder {
  background: linear-gradient(135deg, var(--app-surface-muted), var(--app-canvas));
}
.card-image.is-placeholder span {
  font-size: 10px;
  font-weight: 700;
  letter-spacing: .18em;
}
.archive-card:hover .card-image img { transform: scale(1.035); }
.card-body { display: flex; min-width: 0; flex: 1 1 auto; flex-direction: column; padding: 17px 18px 16px; }
.card-meta {
  display: flex;
  justify-content: space-between;
  gap: 10px;
  color: var(--app-text-subtle);
  font-size: 11px;
}
.card-body h2 {
  margin: 10px 0 8px;
  color: var(--app-text);
  font-size: 17px;
  font-weight: 650;
  line-height: 1.45;
}
.card-body p {
  margin: 0;
  color: var(--app-text-muted);
  font-size: 13px;
  display: -webkit-box;
  overflow: hidden;
  line-height: 1.75;
  white-space: pre-wrap;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 3;
}
.card-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 5px;
  margin-top: 13px;
}
.card-tags :deep(.el-tag) {
  height: 22px;
  padding: 0 8px;
  border: 1px solid var(--app-border);
  border-radius: 999px;
  background: var(--app-surface-muted);
  color: var(--app-text-muted);
  font-size: 10px;
  font-weight: 550;
  line-height: 20px;
}
.card-open-hint {
  display: inline-flex;
  flex-wrap: nowrap;
  align-items: center;
  gap: 5px;
  margin-top: auto;
  padding-top: 15px;
  color: var(--app-accent);
  font-size: 12px;
  white-space: nowrap;
}
.card-open-hint :deep(svg) { display:block; width:12px; height:12px; min-width:12px; min-height:12px; flex:0 0 12px; }
.card-source :deep(svg) { display:block; width:13px; height:13px; flex:0 0 13px; }
.archive-state { display: grid; place-items: center; min-height: 260px; }
.archive-footer {
  display: flex;
  justify-content: center;
  padding: 28px 0 8px;
  color: var(--app-text-subtle);
  font-size: 12px;
}
@media (max-width: 900px) {
  .archive-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
}
@media (max-width: 600px) {
  .archive-page { padding: 22px 14px 32px; }
  .archive-grid { grid-template-columns: minmax(0, 1fr); gap: 12px; }
  .archive-heading { margin-bottom: 20px; }
  .archive-toolbar :deep(.el-select) { width: min(100%, 160px); }
}
@media (prefers-reduced-motion: reduce) {
  .archive-card, .card-image img { transition: none; }
  .archive-card:hover, .archive-card:focus-visible { transform: none; }
}
</style>
