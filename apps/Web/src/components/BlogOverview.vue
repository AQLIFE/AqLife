<script setup lang="ts">
import { computed, onBeforeMount, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { ElButton } from 'element-plus'
import { FileOrder, FileScope, TagApi, CategoryApi, FileApi, CategoryQueryType, type CategoryDto, type FileDto } from '@/api'
import { apiConfiguration } from '@/services/api'
import { useTagStore } from '@/stores/tagStore'
import { useBlogStore } from '@/stores/fileStore'

const BlogCategoryView = ref<CategoryDto[]>([])
const hotList = ref<FileDto[]>([])
const fileApi = new FileApi(apiConfiguration)
const fileStore = useBlogStore()
const route = useRoute()
let filterRequestVersion = 0

const maxCategoryCount = computed(() => Math.max(1, ...BlogCategoryView.value.map(item => item.count ?? 0)))

function progressWidth(item: CategoryDto) {
  return Math.max(5, Math.round(((item.count ?? 0) / maxCategoryCount.value) * 100)) + '%'
}

async function loadAllPublishedBlogCount(): Promise<number> {
  let page = 1
  const pageSize = 100
  let count = 0
  while (true) {
    const result = await fileApi.apiFileGet({ scope:FileScope.Blog, page, pageSize })
    count += result.items?.length ?? 0
    if (!result.hasMore) break
    page = (result.page ?? page) + 1
  }
  return count
}

async function handleFilter(tagId: string) {
  const currentVersion = ++filterRequestVersion
  fileStore.reset(tagId || undefined)
  try {
    const result = await fileApi.apiFileGet({ scope:FileScope.Blog, categoryUID:tagId || undefined })
    if (currentVersion !== filterRequestVersion) return
    fileStore.setBlogList(result.items ?? [])
    fileStore.page = (result.page ?? 1) + 1
    fileStore.hasMore = result.hasMore ?? false
  } catch {
    if (currentVersion === filterRequestVersion) fileStore.clearBlogList()
  }
}

onBeforeMount(async () => {
  const tagApi = new TagApi(apiConfiguration)
  const categoryApi = new CategoryApi(apiConfiguration)
  const tagStore = useTagStore()
  try {
    if (tagStore.tagList.length === 0) tagStore.tagList = (await tagApi.apiTagGet()).items ?? []
    const [categories, popular] = await Promise.all([
      categoryApi.apiCategoryGet({ searchType:CategoryQueryType.File }),
      fileApi.apiFileGet({ scope:FileScope.Blog, order:FileOrder.MostViewed, pageSize:3 }),
    ])
    // const [categories, allPublishedBlogCount, popular] = await Promise.all([
    //   categoryApi.apiCategoryGet({ searchType:CategoryQueryType.File }),
    //   loadAllPublishedBlogCount(),
    //   fileApi.apiFileGet({ scope:FileScope.Blog, order:FileOrder.MostViewed, pageSize:3 }),
    // ])
    // BlogCategoryView.value = [
    //   ...(categories.items ?? []),
    //   { uid:'', categoryName:'ALL', count:allPublishedBlogCount },
    // ]
    BlogCategoryView.value = categories.items ?? []
    hotList.value = popular.items ?? []
  } catch (error) {
    console.warn('加载博文概览失败:', error)
  }
})

watch(() => route.path, async (path, previousPath) => {
  if (previousPath?.startsWith('/preview/') && path === '/blog') {
    try {
      const result = await fileApi.apiFileGet({ scope:FileScope.Blog, order:FileOrder.MostViewed, pageSize:3 })
      hotList.value = result.items ?? []
    } catch (error) {
      console.warn('刷新热门文章失败:', error)
    }
  }
})
</script>

<template>
  <div class="overview">
    <section class="overview-section">
      <h3 class="overview-title">内容分布</h3>
      <div v-for="item in BlogCategoryView" :key="item.uid!" class="topic-row">
        <div class="overview-item">
          <ElButton type="info" link @click="handleFilter(item.uid ?? '')">
            {{ item.categoryName === 'ALL' ? '全部文章' : item.categoryName }}
          </ElButton>
          <span class="topic-count">{{ item.count ?? 0 }} 篇</span>
        </div>
        <div class="progress-track"><i :style="{ width:progressWidth(item) }"></i></div>
      </div>
    </section>

    <section class="overview-section">
      <h3 class="overview-title">热门文章</h3>
      <div v-for="(item,index) in hotList" :key="item.uid!" class="hot-item">
        <span class="rank-no">{{ String(index + 1).padStart(2,'0') }}</span>
        <div class="hot-copy">
          <ElButton class="blog-title" :title="item.fileName" type="info" link
            @click="$router.push({ path:'/preview/' + item.uid })">
            {{ item.fileName }}
          </ElButton>
          <span class="blog-view-count">{{ item.viewCount ?? 0 }} 次阅读</span>
        </div>
      </div>
      <div v-if="!hotList.length" class="overview-empty">暂时没有热门文章</div>
    </section>

    <div class="overview-note">这里是一个持续生长的个人知识角落。愿每一篇文章，都能留下值得回看的东西。</div>
  </div>
</template>

<style scoped>
.overview { padding:21px 18px 26px; }
.overview-section { padding-bottom:23px; }
.overview-section + .overview-section { padding-top:2px; }
.overview-title { margin:0 0 13px; color:var(--app-text-subtle); font-size:10px; font-weight:800; letter-spacing:.14em; text-transform:uppercase; }
.topic-row + .topic-row { margin-top:12px; }
.overview-item { display:flex; min-width:0; min-height:24px; align-items:center; justify-content:space-between; gap:8px; color:var(--app-text-muted); font-size:11px; }
.overview-item :deep(.el-button) { min-width:0; justify-content:flex-start; overflow:hidden; color:var(--app-text-muted); font-size:11px; }
.overview-item :deep(.el-button span) { overflow:hidden; text-overflow:ellipsis; white-space:nowrap; }
.topic-count { flex:0 0 auto; color:var(--app-text-subtle); font-size:10px; font-variant-numeric:tabular-nums; }
.progress-track { height:4px; margin-top:5px; overflow:hidden; border-radius:999px; background:var(--app-surface-muted); }
.progress-track i { display:block; height:100%; border-radius:inherit; background:var(--app-accent); }
.hot-item { display:grid; grid-template-columns:20px minmax(0,1fr); gap:8px; align-items:start; padding:7px 0; }
.rank-no { padding-top:2px; color:var(--app-accent); font-size:10px; font-weight:800; font-variant-numeric:tabular-nums; }
.hot-copy { display:flex; min-width:0; flex-direction:column; gap:3px; }
.hot-copy .blog-title { max-width:100%; min-width:0; justify-content:flex-start; overflow:hidden; color:var(--app-text); font-size:11px; font-weight:600; }
.hot-copy .blog-title :deep(span) { overflow:hidden; text-overflow:ellipsis; white-space:nowrap; }
.blog-view-count { color:var(--app-text-subtle); font-size:10px; }
.overview-empty { padding:14px 0; color:var(--app-text-subtle); font-size:11px; }
.overview-note { padding:12px 13px; border:1px solid var(--app-border); border-radius:11px; background:var(--app-surface-muted); color:var(--app-text-muted); font-size:10px; line-height:1.75; }
</style>