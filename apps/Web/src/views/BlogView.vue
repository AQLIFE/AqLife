<template>
  <div class="blog-page">
    <ElScrollbar class="blog-scrollbar" @end-reached="loadBlogs" v-loading="isLoading || filterLoading"
      element-loading-text="正在加载文章...">
      <div class="blog-content">
        <section class="welcome">
          <div>
            <div class="eyebrow">PERSONAL JOURNAL</div>
            <h1>记录思考，分享热爱。</h1>
            <p class="lead">关于技术、创造，以及日常生活里的小小发现。</p>
          </div>
          <div class="welcome-note"><span>✦</span> 每一次记录，都是一次积累</div>
        </section>

        <section class="thought-card" aria-label="每日思考">
          <div class="thought-kicker"><i></i> 写在这里 <span>· NOTES & IDEAS</span></div>
          <p>把想法写下来，让经验留下来。</p>
          <div class="thought-caption">AQ LIFE · 持续记录，持续创造</div>
        </section>

        <section class="article-section">
          <header class="section-head">
            <div><h2>最新文章</h2><p>精选记录与技术笔记</p></div>
            <ElButton class="refresh-button" :icon="Refresh" circle plain
              aria-label="刷新文章列表" title="刷新文章列表" @click="retryLoad" />
          </header>

          <div class="filters" aria-label="文章分类筛选">
            <button class="filter-pill" :class="{ active: activeCategory === '' }" @click="selectCategory('')">
              全部文章
            </button>
            <button v-for="category in categories" :key="category.uid" class="filter-pill"
              :class="{ active: activeCategory === (category.uid ?? '') }"
              @click="selectCategory(category.uid ?? '')">
              {{ category.categoryName }}
            </button>
          </div>

          <div class="article-summary">
            <span>{{ activeCategory ? '分类文章' : '全部公开文章' }}</span>
            <span>{{ visibleBlogs.length }} 篇{{ dateFilter ? '当天记录' : '已加载' }}</span>
          </div>

          <div v-if="!isLoading && !filterLoading && visibleBlogs.length === 0" class="blog-empty">
            <div class="blog-empty-title">暂时没有可展示的文章</div>
            <div class="blog-empty-description">如果网络请求失败，请稍后重试。</div>
            <ElButton size="small" @click="retryLoad">重新加载</ElButton>
          </div>
          <div v-else class="blog-grid">
            <BlogCard v-for="item in visibleBlogs" :key="item.uid" :blog="item" />
          </div>
        </section>
      </div>
    </ElScrollbar>
  </div>
</template>

<script setup lang="ts">
import { notify, useLoadingTask } from '@aqlife/ui-shared'
import { CategoryApi, CategoryQueryType, FileApi, FileScope, type CategoryDto } from '@/api'
import BlogCard from '@/components/BlogCard.vue'
import { apiConfiguration } from '@/services/api'
import { useBlogStore } from '@/stores/fileStore'
import { ElButton, ElScrollbar } from 'element-plus'
import { Refresh } from '@element-plus/icons-vue'
import { computed, onBeforeMount, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import type { FileDto } from '@/api'

const route = useRoute()
const dateFilter = computed(() => typeof route.query.date === 'string' ? route.query.date : '')
const blogStore = useBlogStore()
const visibleBlogs = computed(() => dateFilter.value ? blogStore.cacheBlogList.filter(item => getDateKey(item.publishAt ?? item.uploadTime) === dateFilter.value) : blogStore.cacheBlogList)
function getDateKey(value?: string | Date | null) {
  if (!value) return ''
  if (typeof value === 'string' && value.length >= 10 && value[4] === '-') return value.slice(0, 10)
  const date = value instanceof Date ? value : new Date(value)
  return Number.isNaN(date.getTime()) ? '' : date.toLocaleDateString('sv-SE')
}
const { isLoading, run: withBlogLoading } = useLoadingTask('web:blog:list')
const categories = ref<CategoryDto[]>([])
const activeCategory = ref(blogStore.categoryUID ?? '')
const filterLoading = ref(false)
let listRequestVersion = 0

watch(() => blogStore.categoryUID, uid => {
  activeCategory.value = uid ?? ''
  listRequestVersion++
  filterLoading.value = false
}, { flush: 'sync' })

async function loadCategories() {
  try {
    const categoryApi = new CategoryApi(apiConfiguration)
    const result = await categoryApi.apiCategoryGet({ searchType: CategoryQueryType.File })
    categories.value = result.items ?? []
  } catch (error) {
    console.warn('加载文章分类失败:', error)
  }
}

async function loadBlogs() {
  if (isLoading.value || filterLoading.value || !blogStore.hasMore) return
  const currentVersion = ++listRequestVersion
  const categoryUID = blogStore.categoryUID
  await withBlogLoading(async () => {
    const fileApi = new FileApi(apiConfiguration)
    const result = await fileApi.apiFileGet({ page: blogStore.page, categoryUID })
    if (currentVersion !== listRequestVersion || categoryUID !== blogStore.categoryUID) return
    blogStore.setBlogList([...blogStore.cacheBlogList, ...(result.items ?? [])])
    blogStore.page = (result.page ?? blogStore.page) + 1
    blogStore.hasMore = result.hasMore ?? false
  })
}

async function loadDateFilteredBlogs() {
  const currentVersion = ++listRequestVersion
  const categoryUID = blogStore.categoryUID
  await withBlogLoading(async () => {
    const fileApi = new FileApi(apiConfiguration)
    const all: FileDto[] = []
    let page = 1
    let hasMore = true
    while (hasMore && page <= 50) {
      const result = await fileApi.apiFileGet({ page, pageSize: 100, categoryUID, scope: FileScope.Blog })
      all.push(...(result.items ?? []))
      hasMore = result.hasMore ?? false
      page++
    }
    if (currentVersion !== listRequestVersion) return
    blogStore.setBlogList(all.filter(item => getDateKey(item.publishAt ?? item.uploadTime) === dateFilter.value))
    blogStore.page = page
    blogStore.hasMore = false
  })
}

async function selectCategory(uid: string) {
  if (uid === activeCategory.value && blogStore.cacheBlogList.length) return
  activeCategory.value = uid
  blogStore.reset(uid || undefined)
  if (dateFilter.value) {
    await loadDateFilteredBlogs()
    return
  }
  const currentVersion = listRequestVersion
  filterLoading.value = true
  try {
    const fileApi = new FileApi(apiConfiguration)
    const result = await fileApi.apiFileGet({ page: 1, categoryUID: uid || undefined })
    if (currentVersion !== listRequestVersion || blogStore.categoryUID !== (uid || undefined)) return
    blogStore.setBlogList(result.items ?? [])
    blogStore.page = (result.page ?? 1) + 1
    blogStore.hasMore = result.hasMore ?? false
  } catch {
    if (currentVersion === listRequestVersion) notify.warning('分类文章加载失败，请重试')
  } finally {
    if (currentVersion === listRequestVersion) filterLoading.value = false
  }
}

async function retryLoad() {
  blogStore.reset(activeCategory.value || undefined)
  try {
    if (dateFilter.value) await loadDateFilteredBlogs()
    else await loadBlogs()
  } catch { blogStore.clearBlogList(); notify.warning('请求数据失败') }
}

onBeforeMount(async () => {
  void loadCategories()
  if (dateFilter.value) {
    try { await loadDateFilteredBlogs() }
    catch { blogStore.clearBlogList(); notify.warning('当天文章加载失败') }
    return
  }
  if (blogStore.cacheBlogList.length > 0) return
  try { await loadBlogs() }
  catch { blogStore.clearBlogList(); notify.warning('请求数据失败') }
})
</script>

<style scoped>
.blog-page { width:100%; height:100%; min-width:0; min-height:0; overflow:hidden; background:var(--app-canvas); }
.blog-scrollbar { width:100%; height:100%; }
.blog-scrollbar :deep(.el-scrollbar__wrap) { overflow-x:hidden; }
.blog-scrollbar :deep(.el-scrollbar__view) { min-height:100%; }
.blog-content { width:min(100%,1020px); margin:0 auto; padding:36px 38px 68px; }
.welcome { display:flex; align-items:flex-end; justify-content:space-between; gap:22px; margin-bottom:26px; }
.eyebrow { color:var(--app-accent); font-size:10px; font-weight:800; letter-spacing:.18em; }
.welcome h1 { margin:9px 0; color:var(--app-text); font-size:clamp(29px,3.2vw,40px); font-weight:720; letter-spacing:-.05em; line-height:1.18; }
.lead { margin:0; color:var(--app-text-muted); font-size:13px; line-height:1.75; }
.welcome-note { flex:0 0 auto; padding:9px 13px; border:1px solid var(--app-border); border-radius:11px; background:var(--app-surface); color:var(--app-text-muted); font-size:11px; }
.welcome-note span { margin-right:5px; color:var(--app-accent); }
.thought-card { position:relative; overflow:hidden; margin-bottom:34px; padding:25px 29px 22px; border:1px solid var(--app-border); border-radius:20px; background:var(--app-surface); box-shadow:var(--app-shadow-sm); }
.thought-card::after { position:absolute; top:-105px; right:-60px; width:230px; height:230px; border-radius:50%; background:radial-gradient(circle,var(--app-accent-soft),transparent 68%); content:""; pointer-events:none; }
.thought-kicker { position:relative; z-index:1; color:var(--app-accent); font-size:10px; font-weight:800; letter-spacing:.14em; }
.thought-kicker i { display:inline-block; width:6px; height:6px; margin-right:7px; border-radius:50%; background:var(--app-accent); vertical-align:1px; }
.thought-kicker span { margin-left:5px; color:var(--app-text-subtle); font-weight:550; letter-spacing:.04em; }
.thought-card p { position:relative; z-index:1; max-width:660px; margin:15px 0 10px; color:var(--app-text); font-size:clamp(19px,2.2vw,25px); font-weight:680; letter-spacing:-.025em; line-height:1.55; }
.thought-caption { position:relative; z-index:1; color:var(--app-text-subtle); font-size:11px; }
.section-head { display:flex; align-items:flex-end; justify-content:space-between; gap:14px; margin-bottom:14px; }
.section-head h2 { margin:0; color:var(--app-text); font-size:20px; font-weight:700; letter-spacing:-.025em; }
.section-head p { margin:5px 0 0; color:var(--app-text-subtle); font-size:11px; }
.refresh-button { width:34px; height:34px; border-color:var(--app-border); background:var(--app-surface); color:var(--app-text-muted); }
.refresh-button:hover { border-color:var(--app-accent); color:var(--app-accent); }
.filters { display:flex; flex-wrap:wrap; gap:7px; margin:0 0 13px; }
.filter-pill { min-height:31px; padding:6px 12px; border:1px solid var(--app-border); border-radius:999px; background:var(--app-surface); color:var(--app-text-muted); font:inherit; font-size:11px; cursor:pointer; transition:background 160ms ease,border-color 160ms ease,color 160ms ease; }
.filter-pill:hover,.filter-pill.active { border-color:var(--app-accent); background:var(--app-accent); color:#fff; }
.article-summary { display:flex; justify-content:space-between; gap:12px; margin-bottom:12px; color:var(--app-text-subtle); font-size:10px; }
.blog-grid { display:grid; min-width:0; grid-template-columns:repeat(2,minmax(0,1fr)); align-items:stretch; gap:14px; padding:1px 2px 18px; }
.blog-empty { min-height:240px; display:flex; flex-direction:column; align-items:center; justify-content:center; gap:12px; padding:28px 14px; color:var(--app-text-muted); text-align:center; }
.blog-empty-title { color:var(--app-text); font-size:16px; font-weight:650; }
.blog-empty-description { font-size:13px; line-height:1.7; }
@media (max-width:1120px) { .blog-content { padding-right:30px; padding-left:30px; } }
@media (max-width:760px) {
  .blog-content { padding:26px 17px 44px; }
  .welcome { align-items:flex-start; flex-direction:column; gap:13px; margin-bottom:22px; }
  .welcome h1 { font-size:clamp(27px,7vw,34px); }
  .welcome-note { display:none; }
  .thought-card { margin-bottom:27px; padding:21px 20px 19px; border-radius:16px; }
  .thought-card p { font-size:19px; }
  .section-head h2 { font-size:18px; }
  .blog-grid { grid-template-columns:minmax(0,1fr); gap:12px; padding-right:1px; padding-left:1px; }

}
@media (prefers-reduced-motion:reduce) { .filter-pill { transition:none; } }
@media (max-width:360px) { .blog-content { padding-right:13px; padding-left:13px; } .filter-pill { padding-right:9px; padding-left:9px; } }
</style>