<template>
  <section class="timeline-page">
    <header class="timeline-heading">
      <div>
        <p class="eyebrow">PERSONAL ACTIVITY</p>
        <h1>时间线</h1>
        <p class="subtitle">每天的记录，按时间从左向右展开。</p>
      </div>
      <div class="heading-actions">
        <span class="range-note">{{ days.length }} 天 · 最新日期在右侧</span>
        <ElButton :icon="Refresh" circle plain :loading="loading" aria-label="刷新时间线" @click="loadTimeline" />
      </div>
    </header>

    <div v-if="error" class="timeline-state">
      <p>时间线暂时无法加载。</p>
      <ElButton @click="loadTimeline">重试</ElButton>
    </div>
    <div v-else-if="loading && !days.length" class="timeline-state">正在整理你的记录…</div>
    <div v-else-if="!days.length" class="timeline-state">还没有可展示的动态。</div>

    <div v-else ref="viewport" class="timeline-viewport">
      <div class="timeline-track">
        <div class="timeline-axis"></div>
        <section v-for="day in days" :key="day.date" class="timeline-day"
          :class="day.index % 2 === 0 ? 'is-above' : 'is-below'">
          <div class="day-connector"></div>
          <div class="day-pin" :class="{ 'is-today': day.date === today }"></div>
          <div class="day-label">
            <span v-if="day.date === today" class="today-pill">今天</span>
            <strong>{{ formatDay(day.date) }}</strong>
            <small>{{ formatWeekday(day.date) }}</small>
          </div>

          <div class="day-cards upper">
            <div v-for="event in day.upperEvents" :key="event.key" class="event-slot">
              <BlogCard v-if="event.kind === 'blog' && event.blog" :blog="event.blog" class="timeline-blog-card" />
              <article v-else-if="event.kind === 'blog'" class="type-placeholder blog-empty"><span>▣</span><strong>当天暂无博文</strong><p>新的记录会出现在这里。</p></article>
              <article v-else-if="event.kind === 'favorite' && event.favorite" class="favorite-card">
                <div class="favorite-cover"><img v-if="event.imageUrl" :src="event.imageUrl" :alt="event.favorite?.title || '收藏图片'" loading="lazy" /><span v-else class="cover-placeholder">COLLECTED NOTE</span></div>
                <div class="favorite-copy"><span class="event-kind">✦ 收藏</span><strong>{{ event.favorite?.title || '未命名收藏' }}</strong><p>{{ event.favorite?.description || '值得留存的一件小事。' }}</p><button class="event-link" @click="openFavorite(event.favorite?.uid)">查看收藏 <span>↗</span></button></div>
              </article>
              <article v-else-if="event.kind === 'favorite'" class="type-placeholder favorite-empty"><span>✦</span><strong>当天暂无收藏</strong><p>值得留存的内容会出现在这里。</p></article>
              <article v-else-if="event.kind === 'favorite'" class="type-placeholder favorite-empty"><span>✦</span><strong>当天暂无收藏</strong><p>值得留存的内容会出现在这里。</p></article>
              <article v-else class="share-placeholder"><span class="share-symbol">↗</span><strong>分享动态</strong><p>分享类型暂未实现，先预留展示位置。</p></article>
            </div>
          </div>
          <div v-if="day.overflow.blog || day.overflow.favorite" class="day-overflow overflow-up">
            <button v-if="day.overflow.blog" @click="openDay('blog', day.date)">还有 {{ day.overflow.blog }} 篇博文 <span>查看当天 →</span></button>
            <button v-if="day.overflow.favorite" @click="openDay('favorite', day.date)">还有 {{ day.overflow.favorite }} 条收藏 <span>查看当天 →</span></button>
          </div>
          <div class="day-cards lower">
            <div v-for="event in day.lowerEvents" :key="event.key" class="event-slot">
              <BlogCard v-if="event.kind === 'blog' && event.blog" :blog="event.blog" class="timeline-blog-card" />
              <article v-else-if="event.kind === 'blog'" class="type-placeholder blog-empty"><span>▣</span><strong>当天暂无博文</strong><p>新的记录会出现在这里。</p></article>
              <article v-else-if="event.kind === 'favorite' && event.favorite" class="favorite-card">
                <div class="favorite-cover"><img v-if="event.imageUrl" :src="event.imageUrl" :alt="event.favorite?.title || '收藏图片'" loading="lazy" /><span v-else class="cover-placeholder">COLLECTED NOTE</span></div>
                <div class="favorite-copy"><span class="event-kind">✦ 收藏</span><strong>{{ event.favorite?.title || '未命名收藏' }}</strong><p>{{ event.favorite?.description || '值得留存的一件小事。' }}</p><button class="event-link" @click="openFavorite(event.favorite?.uid)">查看收藏 <span>↗</span></button></div>
              </article>
              <article v-else class="share-placeholder"><span class="share-symbol">↗</span><strong>分享动态</strong><p>分享类型暂未实现，先预留展示位置。</p></article>
            </div>
          </div>
        </section>
      </div>
    </div>
    <footer v-if="days.length" class="timeline-footer">
      <span>← 更早的记录</span><span>从左到右：时间由旧到新</span><span>最新记录 →</span>
    </footer>
  </section>
</template>

<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElButton } from 'element-plus'
import { Refresh } from '@element-plus/icons-vue'
import { FavoriteApi, FileApi, FileOrder, FileScope, type FavoriteDto, type FileDto } from '@/api'
import BlogCard from '@/components/BlogCard.vue'
import { apiConfiguration } from '@/services/api'

type EventKind = 'blog' | 'favorite' | 'share'
type TimelineEvent = {
  key: string
  kind: EventKind
  date: string
  blog?: FileDto
  favorite?: FavoriteDto
  imageUrl?: string
}
type TimelineDay = {
  date: string
  index: number
  upperEvents: TimelineEvent[]
  lowerEvents: TimelineEvent[]
  overflow: { blog: number; favorite: number }
}

const router = useRouter()
const fileApi = new FileApi(apiConfiguration)
const favoriteApi = new FavoriteApi(apiConfiguration)
const loading = ref(false)
const error = ref(false)
const events = ref<TimelineEvent[]>([])
const viewport = ref<HTMLElement>()
const today = new Date().toLocaleDateString('sv-SE')
const objectUrls: string[] = []

const days = computed<TimelineDay[]>(() => {
  const grouped = new Map<string, TimelineEvent[]>()
  for (const event of events.value) {
    if (!event.date) continue
    const list = grouped.get(event.date) ?? []
    list.push(event)
    grouped.set(event.date, list)
  }

  return [...grouped.entries()]
    .sort(([a], [b]) => a.localeCompare(b))
    .map(([date, items], index) => {
      const blogs = items.filter(item => item.kind === 'blog')
      const favorites = items.filter(item => item.kind === 'favorite')
      const shares = items.filter(item => item.kind === 'share')
      const selected: TimelineEvent[] = []
      selected.push(blogs[0] ?? { key: date + '-blog-placeholder', kind: 'blog', date })
      selected.push(favorites[0] ?? { key: date + '-favorite-placeholder', kind: 'favorite', date })
      selected.push(shares[0] ?? { key: date + '-share-placeholder', kind: 'share', date })

      const candidates = [...blogs.slice(1), ...favorites.slice(1)]
      while (selected.length < 6 && candidates.length) selected.push(candidates.shift()!)

      const visibleBlogIds = new Set(selected.filter(item => item.kind === 'blog').map(item => item.key))
      const visibleFavoriteIds = new Set(selected.filter(item => item.kind === 'favorite').map(item => item.key))
      return {
        date,
        index,
        upperEvents: selected.filter((_, eventIndex) => eventIndex % 2 === 0).slice(0, 3),
        lowerEvents: selected.filter((_, eventIndex) => eventIndex % 2 === 1).slice(0, 3),
        overflow: {
          blog: blogs.filter(item => !visibleBlogIds.has(item.key)).length,
          favorite: favorites.filter(item => !visibleFavoriteIds.has(item.key)).length,
        },
      }
    })
})

function dateKey(value?: string | Date | null) {
  if (!value) return ''
  if (typeof value === 'string' && value.length >= 10 && value[4] === '-') return value.slice(0, 10)
  const date = value instanceof Date ? value : new Date(value)
  if (Number.isNaN(date.getTime())) return ''
  return date.toLocaleDateString('sv-SE')
}
function formatDay(value: string) {
  const [, month, day] = value.split('-')
  return month + '月' + day + '日'
}
function formatWeekday(value: string) {
  return new Intl.DateTimeFormat('zh-CN', { weekday: 'long' }).format(new Date(value + 'T12:00:00'))
}
function openFavorite(uid?: string) {
  if (uid) void router.push('/favorite/' + encodeURIComponent(uid))
}
function openDay(kind: 'blog' | 'favorite', date: string) {
  void router.push({ path: kind === 'blog' ? '/blog' : '/favorite', query: { date } })
}

async function loadAllBlogs() {
  const result: FileDto[] = []
  let page = 1
  let hasMore = true
  while (hasMore && page <= 50) {
    const response = await fileApi.apiFileGet({
      page, pageSize: 100, order: FileOrder.Earliest, scope: FileScope.Blog,
    })
    result.push(...(response.items ?? []))
    hasMore = response.hasMore ?? false
    page++
  }
  return result
}
async function loadAllFavorites() {
  const result: FavoriteDto[] = []
  let page = 1
  let hasMore = true
  while (hasMore && page <= 50) {
    const response = await favoriteApi.apiFavoriteGet({ page, pageSize: 100 })
    result.push(...(response.items ?? []))
    hasMore = response.hasMore ?? false
    page++
  }
  return result
}
async function loadTimeline() {
  loading.value = true
  error.value = false
  try {
    const [blogs, favorites] = await Promise.all([loadAllBlogs(), loadAllFavorites()])
    const nextEvents: TimelineEvent[] = [
      ...blogs.filter(item => item.publishStatus === 2).map(item => ({
        key: 'blog-' + item.uid, kind: 'blog' as const, date: dateKey(item.publishAt ?? item.uploadTime), blog: item,
      })),
      ...favorites.filter(item => item.isPublished !== false).map(item => ({
        key: 'favorite-' + item.uid, kind: 'favorite' as const, date: dateKey(item.createdAt), favorite: item,
      })),
    ]
    events.value = nextEvents.filter(item => item.date)
    const visibleFavorites = days.value.flatMap(day => [...day.upperEvents, ...day.lowerEvents])
      .filter(event => event.kind === 'favorite' && event.favorite)
    const imageTasks = visibleFavorites.map(async event => {
      const media = (event.favorite?.media ?? []).find(item => item.fileId && (item.role === 'Cover' || item.role === 'Image'))
      if (!event.favorite?.uid || !media?.fileId) return
      try {
        const blob = await fileApi.apiFilePreviewGet({ uID: media.fileId })
        const url = URL.createObjectURL(blob)
        objectUrls.push(url)
        const target = nextEvents.find(item => item.key === event.key)
        if (target) target.imageUrl = url
      } catch { /* Keep the text-only favorite card when its image is unavailable. */ }
    })
    await Promise.all(imageTasks)
    events.value = [...nextEvents.filter(item => item.date)]
    await nextTick()
    if (viewport.value) viewport.value.scrollLeft = viewport.value.scrollWidth
  } catch (cause) {
    console.error('[TimelineView] 加载时间线失败', cause)
    error.value = true
  } finally {
    loading.value = false
  }
}

onMounted(loadTimeline)
onBeforeUnmount(() => objectUrls.forEach(url => URL.revokeObjectURL(url)))
</script>

<style scoped>
.timeline-page{width:100%;height:100%;min-height:0;display:flex;flex-direction:column;overflow:hidden;background:var(--app-canvas);color:var(--app-text);padding:30px 30px 18px}
.timeline-heading{display:flex;align-items:flex-end;justify-content:space-between;gap:18px;width:min(100%,1200px);margin:0 auto 22px}
.eyebrow{margin:0 0 7px;color:var(--app-accent);font-size:10px;font-weight:800;letter-spacing:.17em}
.timeline-heading h1{margin:0;color:var(--app-text);font-size:29px;letter-spacing:-.04em}
.subtitle{margin:7px 0 0;color:var(--app-text-muted);font-size:12px}
.heading-actions{display:flex;align-items:center;gap:12px}.range-note{color:var(--app-text-subtle);font-size:11px}
.timeline-viewport{width:100%;flex:1 1 auto;min-height:0;overflow-x:auto;overflow-y:hidden;scroll-behavior:smooth;overscroll-behavior-x:contain;scrollbar-color:var(--app-border) transparent;scrollbar-width:thin}
.timeline-track{position:relative;display:flex;align-items:stretch;gap:38px;width:max-content;min-width:100%;min-height:760px;padding:0 38px 18px}
.timeline-axis{position:absolute;top:50%;left:0;right:0;height:2px;background:linear-gradient(90deg,var(--app-border),var(--app-accent-soft),var(--app-border));transform:translateY(-50%)}
.timeline-day{position:relative;flex:0 0 900px;width:900px;min-height:760px}
.day-pin{position:absolute;z-index:3;top:calc(50% - 12px);left:50%;width:24px;height:24px;border:2px solid var(--app-accent);border-radius:50%;background:var(--app-surface);box-shadow:0 0 0 6px var(--app-surface);transform:translateX(-50%)}
.day-pin:after{position:absolute;inset:6px;border-radius:50%;background:var(--app-accent);content:""}
.day-pin.is-today{background:var(--app-accent)}.day-pin.is-today:after{background:white}
.day-connector{position:absolute;top:14px;left:50%;width:2px;height:calc(100% - 28px);background:linear-gradient(var(--app-border),var(--app-accent-soft));transform:translateX(-50%)}
.day-label{position:absolute;z-index:4;left:50%;width:120px;text-align:center;background:var(--app-canvas);transform:translateX(-50%)}
.is-above .day-label{top:calc(50% - 47px)}.is-below .day-label{top:calc(50% + 23px)}
.day-label strong{display:block;font-size:13px}.day-label small{color:var(--app-text-subtle);font-size:10px}
.today-pill{display:inline-block;margin-bottom:3px;padding:2px 7px;border-radius:5px;background:var(--app-accent-soft);color:var(--app-accent);font-size:9px;font-weight:800}
.day-cards{position:absolute;left:0;right:0;display:flex;justify-content:center;gap:9px;align-items:stretch}
.day-cards.upper{top:14px}.day-cards.lower{bottom:14px}
.event-slot{min-width:0;flex:0 1 calc((100% - 18px)/3)}.event-slot :deep(.timeline-blog-card){min-height:0;height:100%;border-radius:11px}.event-slot :deep(.timeline-blog-card .blog-card-content){min-height:0;padding:12px}.event-slot :deep(.timeline-blog-card .blog-card-title){margin:8px 0 5px;font-size:12px}.event-slot :deep(.timeline-blog-card .blog-card-introduction){font-size:10px;-webkit-line-clamp:2}.event-slot :deep(.timeline-blog-card .blog-card-tags){display:none}.event-slot :deep(.timeline-blog-card .blog-card-footer){font-size:9px}
.favorite-card,.share-placeholder,.type-placeholder{height:100%;min-height:155px;overflow:hidden;border:1px solid var(--app-border);border-radius:11px;background:var(--app-surface);box-shadow:var(--app-shadow-sm)}
.type-placeholder{display:flex;flex-direction:column;justify-content:center;gap:7px;padding:13px;border-style:dashed;background:var(--app-surface-muted);color:var(--app-text-muted)}
.type-placeholder>span{font-size:17px;color:var(--app-accent)}
.type-placeholder strong{font-size:11px}.type-placeholder p{margin:0;font-size:9px;line-height:1.5}
.favorite-cover{height:78px;display:grid;place-items:center;overflow:hidden;background:var(--app-surface-muted)}.favorite-cover img{width:100%;height:100%;object-fit:cover}.cover-placeholder{color:var(--app-text-subtle);font-size:8px;font-weight:750;letter-spacing:.12em}
.favorite-copy{display:flex;flex-direction:column;gap:5px;padding:9px 10px}.event-kind{color:#b17b31;font-size:9px;font-weight:800}.favorite-copy strong,.share-placeholder strong{font-size:11px;line-height:1.4}.favorite-copy p,.share-placeholder p{display:-webkit-box;overflow:hidden;margin:0;color:var(--app-text-muted);font-size:9px;line-height:1.5;-webkit-box-orient:vertical;-webkit-line-clamp:2}.event-link{display:flex;justify-content:space-between;margin-top:2px;padding:0;border:0;background:none;color:var(--app-accent);font-size:9px;text-align:left;cursor:pointer}
.share-placeholder{display:flex;flex-direction:column;justify-content:center;padding:12px;border-style:dashed;background:var(--app-surface-muted)}.share-symbol{display:grid;width:24px;height:24px;place-items:center;margin-bottom:8px;border-radius:7px;background:var(--app-accent-soft);color:var(--app-accent)}
.day-overflow{position:absolute;left:0;right:0;display:flex;flex-wrap:wrap;justify-content:center;gap:5px}
.overflow-up{top:calc(50% - 82px)}
.day-overflow button{padding:5px 8px;border:1px dashed color-mix(in srgb,var(--app-accent) 45%,var(--app-border));border-radius:7px;background:var(--app-accent-soft);color:var(--app-accent);font-size:9px;cursor:pointer}
.day-overflow button span{margin-left:4px;font-weight:750}
.timeline-footer{display:flex;justify-content:space-between;width:min(100%,1200px);margin:10px auto 0;color:var(--app-text-subtle);font-size:10px}
.timeline-state{display:grid;flex:1;place-content:center;gap:12px;color:var(--app-text-muted);text-align:center}
@media(max-width:760px){.timeline-page{padding:22px 14px 14px}.timeline-heading{align-items:flex-start}.timeline-heading h1{font-size:25px}.range-note{display:none}.timeline-track{min-height:720px;padding-right:24px;padding-left:24px}.timeline-day{flex-basis:760px;width:760px;min-height:720px}.event-slot{flex-basis:calc((100% - 18px)/3)}.timeline-footer{font-size:9px}}
@media(prefers-reduced-motion:reduce){.timeline-viewport{scroll-behavior:auto}}
</style>
