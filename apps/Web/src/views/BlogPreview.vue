<template>
  <div class="blog-preview">
    <ElPageHeader class="header" :icon="ArrowLeft" @back="handleBack">
      <template #content>
        <div class="article-header">
          <div class="article-title-row">
            <span v-if="articleStore.isLoading" class="article-title-skeleton" />
            <span v-else class="article-title">
              {{ fileMeta?.fileName }}
            </span>

            <div v-if="articleTags.length" class="article-tags">
              <ElTag v-for="tag in articleTags" :key="tag.uid!">
                {{ tag.name }}
              </ElTag>
            </div>
          </div>

          <div v-if="fileMeta?.uploadTime" class="article-upload-time">
            发布于 {{ fileMeta.uploadTime }}
          </div>
        </div>
      </template>

      <template #extra>
        <ElButton :icon="Share" link title="分享文章" @click="shareArticle" />
      </template>
    </ElPageHeader>

    <ElScrollbar class="markdown-scrollbar" height="100%" @scroll="handleMarkdownScroll" @end-reached="handleEndReached">
      <div v-if="articleStore.isLoading" class="preview-skeleton" aria-label="正在加载文章">
        <div class="skeleton-meta"><span /><span /></div>
        <div class="skeleton-line skeleton-line-title" />
        <div class="skeleton-line skeleton-line-wide" />
        <div class="skeleton-line skeleton-line-medium" />
        <div class="skeleton-block" />
        <div class="skeleton-line skeleton-line-wide" />
        <div class="skeleton-line skeleton-line-medium" />
        <div class="skeleton-line skeleton-line-short" />
        <div class="skeleton-block skeleton-block-large" />
        <div class="skeleton-line skeleton-line-wide" />
        <div class="skeleton-line skeleton-line-medium" />
      </div>
      <div v-else ref="markdownContainer" class="markdown-content" v-loading="markdownRenderRef?.loading">
        <MarkdownRender ref="markdownRenderRef" :markdown="sourceMarkdown" :baseurl="baseurl" :file-resolver="markdownFileResolver" :theme="markdownTheme" />
      </div>
    </ElScrollbar>
  </div>
</template>

<script setup lang="ts">
import {
  ElButton,
  ElPageHeader,
  ElTag,
  ElMessage,
} from 'element-plus'
import {
  ArrowLeft,
  Share,
} from '@element-plus/icons-vue'
import {
  onBeforeUnmount,
  ref,
  computed,
  watch,
  onMounted,
  nextTick,
} from 'vue'
import {
  useRoute,
  useRouter,
} from 'vue-router'

import {
  FileApi,
  FileScope,
  type FileDto,
} from '@/api'
import { apiConfiguration } from '@/services/api'
import { useArticleStore } from '@/stores/articleStore'
import { useBlogStore } from '@/stores/fileStore'
import { MarkdownRender } from '@aqlife/ui-shared'
import { extractTocTree } from '@aqlife/domain'

const route = useRoute()
const router = useRouter()
const articleStore = useArticleStore()
const blogStore = useBlogStore()
const fileApi = new FileApi(apiConfiguration)
const baseurl = apiConfiguration.basePath
const markdownTheme = ref<'light' | 'dark'>(document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light')
let themeObserver: MutationObserver | null = null
async function shareArticle() {
  const url = window.location.href

  try {
    if (navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(url)
    } else {
      const textarea = document.createElement('textarea')
      textarea.value = url
      textarea.setAttribute('readonly', '')
      textarea.style.position = 'fixed'
      textarea.style.opacity = '0'
      document.body.appendChild(textarea)
      textarea.select()
      const copied = document.execCommand('copy')
      document.body.removeChild(textarea)
      if (!copied) throw new Error('浏览器不支持复制')
    }

    ElMessage.success('文章链接已复制')
  } catch (error) {
    console.error('复制文章链接失败:', error)
    ElMessage.error('复制失败，请手动复制当前页面地址')
  }
}

async function getDirectFileUrl(uid: string, scope: FileScope): Promise<string | undefined> {
  const basePath = apiConfiguration.basePath.replace(/\/+$/, '')
  try {
    const response = await fetch(
      `${basePath}/api/File/access?uid=${encodeURIComponent(uid)}&scope=${encodeURIComponent(String(scope))}`,
      { credentials: 'include' },
    )
    if (!response.ok) return undefined
    const result = await response.json() as { url?: string }
    return result.url
  } catch {
    return undefined
  }
}

const markdownFileResolver = {
  async getFile(uid: string): Promise<FileDto | undefined> {
    const image = await fileApi.apiFileGet({ uID: uid, scope: FileScope.Image })
    if (image.items?.[0]) return image.items[0]

    const video = await fileApi.apiFileGet({ uID: uid, scope: FileScope.Video })
    return video.items?.[0]
  },
  async getPreviewUrl(uid: string): Promise<string | undefined> {
    return getDirectFileUrl(uid, FileScope.Image)
  },
  async getVideoUrl(uid: string): Promise<string | undefined> {
    return getDirectFileUrl(uid, FileScope.Video)
  },
}
const sourceMarkdown = ref('')
const fileMeta = ref<FileDto | null>(null)

const articleTags = computed(() =>
  fileMeta.value?.tags ?? [],
)

const hasViewed = ref(false)
let viewingPromise: { uid: string; promise: Promise<void> } | null = null

function completePreview(): Promise<void> {
  const uid = fileMeta.value?.uid

  if (!uid || (hasViewed.value && fileMeta.value?.uid === uid)) {
    return Promise.resolve()
  }

  // 滚动到底部和 Back 对同一篇文章复用请求；切换文章后不能复用旧文章的请求。
  if (viewingPromise?.uid === uid) {
    return viewingPromise.promise
  }

  let promise!: Promise<void>
  promise = (async () => {
    try {
      await fileApi.apiFilePreviewCompletePatch({ uID: uid })

      // 旧文章的请求完成时，不得污染当前文章的已读状态或浏览量。
      if (fileMeta.value?.uid === uid) {
        hasViewed.value = true
        fileMeta.value.viewCount = (fileMeta.value.viewCount ?? 0) + 1
      }
    } catch (error) {
      console.error('更新文章阅览量失败:', error)
    } finally {
      if (viewingPromise?.promise === promise) {
        viewingPromise = null
      }
    }
  })()

  viewingPromise = { uid, promise }
  return promise
}

async function handleEndReached() {
  await completePreview()
}

async function handleBack() {
  await completePreview()

  const uid = fileMeta.value?.uid
  if (uid && hasViewed.value) {
    blogStore.cacheBlogList = blogStore.cacheBlogList.map(blog =>
      blog.uid === uid
        ? { ...blog, viewCount: fileMeta.value?.viewCount }
        : blog,
    )
  }

  await router.push('/blog')
}
const markdownContainer = ref<HTMLElement | null>(null)
let requestVersion = 0

const markdownRenderRef = ref<{
  loading: boolean
} | null>(null)

async function getPreview(uid: string): Promise<string> {
  // 优先尝试直连预览地址；移动端 WebView/浏览器可能无法读取该地址，
  // 直连失败时必须回退到同源 API，不能把一次传输失败当成空文章。
  try {
    const directUrl = await getDirectFileUrl(uid, FileScope.Blog)
    if (directUrl) {
      try {
        const response = await fetch(directUrl)
        if (response.status === 204) return ''
        if (response.ok) {
          const content = await response.text()
          if (content.length > 0) return content
        } else {
          console.warn('直连文章预览失败，尝试 API 回退:', response.status)
        }
      } catch (error) {
        console.warn('直连文章预览请求失败，尝试 API 回退:', error)
      }
    }

    const response = (await fileApi.apiFilePreviewGetRaw({ uID: uid })).raw
    if (response.status === 204) return ''
    if (!response.ok) {
      console.error('文章预览 API 请求失败:', response.status, await response.text())
      return ''
    }
    return await response.text()
  } catch (error) {
    console.error('获取文章内容失败:', error)
    return ''
  }
}

async function loadArticle(id: string) {
  const currentVersion = ++requestVersion
  articleStore.isLoading = true
  articleStore.activeAnchor = ''
  articleStore.toc = []

  try {
    const [markdown, meta] = await Promise.all([
      getPreview(id),
      fileApi.apiFileGet({ uID: id }),
    ])

    if (currentVersion !== requestVersion) {
      return
    }

    const file = meta.items?.[0] ?? null

    sourceMarkdown.value = markdown
    fileMeta.value = file
    hasViewed.value = false
    articleStore.activeAnchor = ''

    if (file) {
      articleStore.blogTitle = file.fileName ?? ''
    } else {
      articleStore.blogTitle = ''
    }

    await nextTick()
    if (currentVersion === requestVersion) articleStore.isLoading = false
  } catch (error) {
    if (currentVersion !== requestVersion) {
      return
    }

    console.error('获取文章信息失败:', error)
    sourceMarkdown.value = ''
    fileMeta.value = null
    articleStore.blogTitle = ''
    articleStore.activeAnchor = ''
    articleStore.toc = []
    articleStore.isLoading = false
  }
}

watch(
  () => route.params.id,
  id => {
    if (typeof id !== 'string' || !id) {
      return
    }

    loadArticle(id)
  },
  {
    immediate: true,
  },
)
watch(
  () => sourceMarkdown.value,
  async markdown => {
    articleStore.markdown = markdown
    articleStore.toc = extractTocTree(markdown)
    articleStore.activeAnchor = ''
    await nextTick()
    handleMarkdownScroll()
  },
  {
    immediate: true,
  },
)
let scrollFrame: number | null = null
let markdownResizeObserver: ResizeObserver | null = null
let markdownMutationObserver: MutationObserver | null = null

function getScrollViewport(): HTMLElement | null {
  return markdownContainer.value
    ?.closest('.el-scrollbar')
    ?.querySelector<HTMLElement>('.el-scrollbar__wrap') ?? null
}

function updateActiveAnchor() {
  const container = markdownContainer.value

  if (!container) {
    return
  }

  const headings = Array.from(
    container.querySelectorAll<HTMLElement>(
      'h2[id], h3[id], h4[id], h5[id], h6[id]',
    ),
  )

  if (!headings.length) {
    articleStore.activeAnchor = ''
    return
  }

  // Element Plus 的实际滚动容器是 scrollbar__wrap，不是 Markdown 内容节点。
  const viewportRect = (
    getScrollViewport() ?? container
  ).getBoundingClientRect()
  const activationLine = viewportRect.top + 32

  // 当前章节取滚动激活线之前最近的标题；尚未滚到第一个标题时取第一个可见标题。
  let activeHeading: HTMLElement | undefined

  for (const heading of headings) {
    if (heading.getBoundingClientRect().top <= activationLine) {
      activeHeading = heading
    } else {
      break
    }
  }

  if (!activeHeading) {
    activeHeading = headings.find(
      heading => heading.getBoundingClientRect().bottom > viewportRect.top,
    )
  }

  if (activeHeading) {
    articleStore.activeAnchor = activeHeading.id
  }
}

function handleMarkdownScroll() {
  if (scrollFrame !== null) {
    return
  }

  scrollFrame = requestAnimationFrame(() => {
    scrollFrame = null
    updateActiveAnchor()
  })
}

onMounted(async () => {
  themeObserver = new MutationObserver(() => {
    markdownTheme.value = document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light'
  })
  themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] })

  await nextTick()
  const container = markdownContainer.value

  if (container) {
    // Markdown 节点可能异步替换，图片加载也会改变标题位置。
    markdownMutationObserver = new MutationObserver(handleMarkdownScroll)
    markdownMutationObserver.observe(container, {
      childList: true,
      subtree: true,
    })

    if (typeof ResizeObserver !== 'undefined') {
      markdownResizeObserver = new ResizeObserver(handleMarkdownScroll)
      markdownResizeObserver.observe(container)

      const viewport = getScrollViewport()
      if (viewport) {
        markdownResizeObserver.observe(viewport)
      }
    }
  }

  handleMarkdownScroll()
})

onBeforeUnmount(() => {
  themeObserver?.disconnect()
  themeObserver = null
  articleStore.isLoading = false
  requestVersion++

  markdownResizeObserver?.disconnect()
  markdownMutationObserver?.disconnect()
  markdownResizeObserver = null
  markdownMutationObserver = null

  if (scrollFrame !== null) {
    cancelAnimationFrame(scrollFrame)
    scrollFrame = null
  }
})
</script>

<style scoped>
.blog-preview {
  display: flex;
  width: 100%;
  height: 0;
  min-width: 0;
  min-height: 0;
  flex: 1 1 0;
  flex-direction: column;
  overflow: hidden;
  background: var(--app-canvas);
}
.header {
  min-width: 0;
  flex: 0 0 auto;
  background: var(--app-surface);
}
.header :deep(.el-page-header__header) {
  min-height: 64px;
  padding: 8px clamp(14px, 2.5vw, 28px);
  border-bottom: 1px solid var(--app-border);
}
.header :deep(.el-page-header__left) {
  margin-right: 16px;
}
.header :deep(.el-page-header__title) {
  color: var(--app-text-muted);
  font-size: 12px;
}
.article-header {
  display: flex;
  min-width: 0;
  flex-direction: column;
  justify-content: center;
  gap: 4px;
}
.article-title-row {
  display: flex;
  min-width: 0;
  align-items: center;
  gap: 14px;
}
.article-title {
  overflow: hidden;
  color: var(--app-text);
  font-size: 15px;
  font-weight: 650;
  line-height: 1.4;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.article-title-skeleton {
  display: block;
  width: min(260px, 45vw);
  height: 16px;
  border-radius: 5px;
  background: linear-gradient(90deg, var(--el-fill-color-light) 25%, var(--el-fill-color) 50%, var(--el-fill-color-light) 75%);
  background-size: 200% 100%;
  animation: skeleton-shimmer 1.4s ease-in-out infinite;
}
.article-tags {
  display: flex;
  min-width: 0;
  align-items: center;
  gap: 6px;
}
.article-upload-time {
  color: var(--app-text-subtle);
  font-size: 11px;
  line-height: 1.5;
}
.markdown-scrollbar {
  width: 100%;
  height: 0 !important;
  min-width: 0;
  min-height: 0;
  flex: 1 1 0;
  overflow: hidden;
}
.markdown-scrollbar :deep(.el-scrollbar__wrap) {
  width: 100%;
  height: 100%;
  max-height: 100%;
  min-height: 0;
  overflow-x: hidden;
}
.markdown-scrollbar :deep(.el-scrollbar__view) {
  min-height: 100%;
}
.markdown-content {
  width: min(100%, 980px);
  min-width: 0;
  min-height: 100%;
  margin: 0 auto;
  padding: 34px clamp(18px, 5vw, 58px) 76px;
  overflow-x: hidden;
  color: var(--app-text);
  font-size: 15px;
  line-height: 1.9;
  overflow-wrap: anywhere;
}
.markdown-content :deep(h1),
.markdown-content :deep(h2),
.markdown-content :deep(h3),
.markdown-content :deep(h4) {
  color: var(--app-text);
  font-weight: 680;
  line-height: 1.4;
  letter-spacing: -0.02em;
  scroll-margin-top: 20px;
}
.markdown-content :deep(h1) {
  margin: 0 0 28px;
  font-size: clamp(28px, 4vw, 36px);
}
.markdown-content :deep(h2) {
  margin: 2.2em 0 .8em;
  padding-bottom: .45em;
  border-bottom: 1px solid var(--app-border);
  font-size: clamp(21px, 2.5vw, 25px);
}
.markdown-content :deep(h3) {
  margin: 1.8em 0 .65em;
  font-size: 19px;
}
.markdown-content :deep(p),
.markdown-content :deep(ul),
.markdown-content :deep(ol) {
  margin: 1em 0;
}
.markdown-content :deep(li) {
  padding-left: .2em;
}
.markdown-content :deep(a) {
  color: var(--app-accent);
  text-decoration: underline;
  text-decoration-color: var(--el-color-primary-light-5);
  text-underline-offset: 3px;
}
.markdown-content :deep(blockquote) {
  margin: 1.5em 0;
  padding: 10px 18px;
  border-left: 3px solid var(--app-accent);
  border-radius: 0 var(--app-radius-sm) var(--app-radius-sm) 0;
  background: var(--app-accent-soft);
  color: var(--app-text-muted);
}
.markdown-content :deep(blockquote > :first-child) { margin-top: 0; }
.markdown-content :deep(blockquote > :last-child) { margin-bottom: 0; }
.markdown-content :deep(code) {
  padding: .15em .38em;
  border: 1px solid var(--app-border);
  border-radius: 5px;
  background: var(--app-surface-muted);
  font-size: .88em;
}
/* Fenced code is rendered by MarkdownCode; keep the header and body as one unit. */
.markdown-content :deep(.code-block) {
  max-width: 100%;
  margin: 1.4em 0;
}
.markdown-content :deep(.code-block__body pre) {
  max-width: 100%;
  margin: 0;
  padding: 0;
  overflow: auto;
  border: 0;
  border-radius: 0;
  background: transparent;
  line-height: 1.65;
}
.markdown-content :deep(.code-block__body code.hljs) {
  padding: 1rem;
  border: 0;
  border-radius: 0;
  background: transparent;
  font-size: 13px;
}
.markdown-content :deep(img),
.markdown-content :deep(video) {
  display: block;
  max-width: 100%;
  height: auto;
  margin: 1.5em auto;
  border-radius: var(--app-radius-md);
}
.markdown-content :deep(.imageContainer) { margin: 1.5em auto; max-width: 100%; }
.markdown-content :deep(.imageContainer img) { margin: 0; border-radius: 0; }
.markdown-content :deep(table) {
  display: block;
  width: 100%;
  max-width: 100%;
  margin: 1.5em 0;
  overflow-x: auto;
  border-collapse: collapse;
  border-spacing: 0;
}
.markdown-content :deep(th),
.markdown-content :deep(td) {
  min-width: 100px;
  padding: 9px 12px;
  border: 1px solid var(--app-border-strong);
  text-align: left;
}
.markdown-content :deep(th) {
  background: var(--app-surface-muted);
  font-weight: 650;
}
.markdown-content :deep(hr) {
  margin: 2.2em 0;
  border: 0;
  border-top: 1px solid var(--app-border);
}
.preview-skeleton {
  max-width: 920px;
  margin: 0 auto;
  padding: 30px 32px 48px;
}
.skeleton-meta {
  display: flex;
  gap: 10px;
  margin-bottom: 28px;
}
.skeleton-meta span,
.skeleton-line,
.skeleton-block {
  display: block;
  border-radius: 5px;
  background: linear-gradient(90deg, var(--el-fill-color-light) 25%, var(--el-fill-color) 50%, var(--el-fill-color-light) 75%);
  background-size: 200% 100%;
  animation: skeleton-shimmer 1.4s ease-in-out infinite;
}
.skeleton-meta span { width: 64px; height: 18px; }
.skeleton-line { height: 14px; margin: 16px 0; }
.skeleton-line-title { width: 48%; height: 26px; margin-bottom: 26px; }
.skeleton-line-wide { width: 92%; }
.skeleton-line-medium { width: 72%; }
.skeleton-line-short { width: 38%; }
.skeleton-block { width: 100%; height: 190px; margin: 28px 0; }
.skeleton-block-large { height: 260px; }
@keyframes skeleton-shimmer {
  0% { background-position: 100% 0; }
  100% { background-position: -100% 0; }
}
@media (max-width: 900px) {
  .header :deep(.el-page-header__header) {
    min-height: 58px;
    height: auto;
    padding: 8px 12px;
    box-sizing: border-box;
    align-items: stretch;
  }
  .header :deep(.el-page-header__left) {
    display: flex;
    align-items: center;
    align-self: stretch;
    margin-right: 8px;
  }
  .header :deep(.el-page-header__content) {
    display: flex;
    min-width: 0;
    flex: 1;
    align-items: center;
    align-self: stretch;
  }
  .header :deep(.el-page-header__extra) {
    display: flex;
    align-items: center;
    align-self: stretch;
    margin-left: 4px;
  }
  .article-header { width: 100%; }
  .article-title-row {
    align-items: flex-start;
    flex-direction: column;
    gap: 6px;
  }
  .article-title {
    max-width: 100%;
    white-space: normal;
    overflow-wrap: anywhere;
  }
  .article-tags,
  .article-upload-time { display: none; }
  .article-tags { flex-wrap: wrap; gap: 4px; }
  .markdown-content {
    width: 100%;
    padding: 22px 16px 48px;
    font-size: 14px;
    line-height: 1.85;
  }
  .preview-skeleton { padding: 22px 16px 32px; }
  .skeleton-block { height: 150px; }
  .skeleton-block-large { height: 210px; }
}
@media (prefers-reduced-motion: reduce) {
  .article-title-skeleton,
  .skeleton-meta span,
  .skeleton-line,
  .skeleton-block { animation: none; }
}
</style>