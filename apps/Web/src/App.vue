<script setup lang="ts">
import { RouterLink, RouterView, useRoute } from 'vue-router'
import NavigationBar from '@/components/NavigationBar.vue'
import FAuthorCard from '@/components/skeletons/FAuthorCard.vue'
import SearchBox from '@/components/SearchBox.vue'
import { SidebarType } from '@/types/sidebarType'
import BlogOverview from '@/components/BlogOverview.vue'
import { computed, onMounted, ref, watch, type Component } from 'vue'
import { ElButton, ElDrawer, ElSkeletonItem, ElMessage } from 'element-plus'
import { Grid, Menu, Moon, Search, Share, Sunny, User } from '@element-plus/icons-vue'
import TocTree from './components/TocTree.vue'
import { useArticleStore } from './stores/articleStore.ts'

const articleStore = useArticleStore()
const route = useRoute()
const hideNavigation = computed(() => route.meta.hideNavigation === true)
const isArticlePreview = computed(() => route.meta.sidebarType === SidebarType.Preview)
const isFavoriteDetail = computed(() => /^\/favorite\/[^/]+/.test(route.path))
const mobileDrawerOpen = ref(false)
const mobileNavigationOpen = ref(false)
const mobilePanel = ref<'search' | 'sidebar' | 'account'>('search')
const isDark = ref(false)
const isShareablePage = computed(() => isArticlePreview.value || isFavoriteDetail.value)
watch(() => route.fullPath, () => { mobileNavigationOpen.value = false })

function applyTheme(dark: boolean) {
  isDark.value = dark
  document.documentElement.dataset.theme = dark ? 'dark' : 'light'
  try { localStorage.setItem('AQLIFE_THEME', dark ? 'dark' : 'light') } catch { /* optional persistence */ }
}
function toggleTheme() { applyTheme(!isDark.value) }
async function copyCurrentPageUrl(url: string): Promise<boolean> {
  try {
    if (navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(url)
      return true
    }
  } catch (error) {
    console.warn('Clipboard API 复制失败，尝试兼容方式:', error)
  }

  const textarea = document.createElement('textarea')
  textarea.value = url
  textarea.setAttribute('readonly', '')
  textarea.style.position = 'fixed'
  textarea.style.left = '-9999px'
  textarea.style.top = '0'
  textarea.style.opacity = '0'
  document.body.appendChild(textarea)

  try {
    textarea.focus()
    textarea.select()
    return document.execCommand('copy')
  } catch (error) {
    console.error('兼容方式复制页面链接失败:', error)
    return false
  } finally {
    document.body.removeChild(textarea)
  }
}

async function shareArticle() {
  const url = window.location.href
  // Start copying first, then invoke share synchronously within the click's user activation.
  const copyPromise = copyCurrentPageUrl(url)

  if (typeof navigator.share === 'function') {
    let sharePromise: Promise<void>
    try {
      sharePromise = navigator.share({ title: document.title, url })
    } catch (error) {
      const copied = await copyPromise
      console.warn('调用浏览器分享功能失败:', error)
      if (copied) ElMessage.warning('分享未完成，链接已复制，可粘贴到其他地方')
      else ElMessage.error('分享和复制都未能完成，请手动复制当前页面地址')
      return
    }

    const [copied, shareResult] = await Promise.all([
      copyPromise,
      sharePromise.then(
        () => ({ success: true as const }),
        error => ({ success: false as const, error })
      )
    ])

    if (shareResult.success) {
      if (!copied) ElMessage.warning('分享面板已打开，但链接未能复制到剪贴板')
      return
    }

    if (shareResult.error instanceof DOMException && shareResult.error.name === 'AbortError') {
      if (copied) ElMessage.info('已复制链接，可粘贴到其他地方')
      else ElMessage.warning('你已取消分享，且链接复制失败')
      return
    }

    console.warn('调用浏览器分享功能失败:', shareResult.error)
    if (copied) ElMessage.warning('分享未完成，链接已复制，可粘贴到其他地方')
    else ElMessage.error('分享和复制都未能完成，请手动复制当前页面地址')
    return
  }

  const copied = await copyPromise
  if (copied) ElMessage.success('链接已复制，可粘贴到其他地方')
  else ElMessage.error('浏览器不支持复制，请手动复制当前页面地址')
}
onMounted(() => {
  try { applyTheme(localStorage.getItem('AQLIFE_THEME') === 'dark') }
  catch { applyTheme(false) }
})
function openMobilePanel(panel: 'search' | 'sidebar' | 'account') {
  mobilePanel.value = panel
  mobileDrawerOpen.value = true
}
const sideManager = computed((): { component: Component; props: object } | null => {
  if (route.meta.sidebarType === SidebarType.Preview) {
    return { component: TocTree, props: { items: articleStore.toc, title: articleStore.blogTitle } }
  }
  return null
})
</script>

<template>
  <div id="baseLayout">
    <aside id="tools">
      <RouterLink class="brand" to="/blog" aria-label="AQ LIFE 文章首页">
        <img class="brand-logo" src="/favicon.svg" alt="" />
        <span class="brand-copy">AQ LIFE<small>NOTES & IDEAS</small></span>
      </RouterLink>
      <div class="tools-search"><SearchBox /></div>
      <section class="workspace-nav">
        <h2 class="side-title">工作空间</h2>
        <NavigationBar />
      </section>
      <div class="tools-content">
        <div v-if="route.meta.sidebarType === SidebarType.Preview && articleStore.isLoading" class="toc-skeleton">
          <ElSkeletonItem variant="text" class="toc-skeleton-title" />
          <ElSkeletonItem v-for="index in 7" :key="index" variant="text" class="toc-skeleton-item" />
        </div>
        <component v-else :is="sideManager?.component" v-bind="sideManager?.props" />
      </div>
      <div class="left-foot">保持好奇，持续记录。<br />© 2026 AQ LIFE</div>
    </aside>

    <main id="content" :class="{ 'has-mobile-navigation': mobileNavigationOpen && !hideNavigation }">
      <header class="desktop-topbar">
        <nav class="crumb" aria-label="面包屑导航">
          <RouterLink to="/home">个人空间</RouterLink>
          <span>/</span>
          <template v-if="isArticlePreview">
            <RouterLink to="/blog">建文</RouterLink>
            <span>/</span>
            <b>{{ articleStore.blogTitle || '文章加载中…' }}</b>
          </template>
          <template v-else-if="isFavoriteDetail">
            <RouterLink to="/favorite">收藏</RouterLink>
            <span>/</span>
            <b>{{ articleStore.favoriteTitle || '收藏加载中…' }}</b>
          </template>
          <b v-else>{{ route.meta.navTitle ?? '文章首页' }}</b>
        </nav>
        <div class="topbar-actions">
          <span class="topbar-note">保持好奇，持续创造</span>
          <ElButton class="theme-button" :icon="isDark ? Sunny : Moon" circle plain text
            :aria-label="isDark ? '切换浅色主题' : '切换深色主题'" @click="toggleTheme" />
          <ElButton v-if="isShareablePage" class="theme-button share-button" :icon="Share" circle plain text
            aria-label="分享当前页面" title="分享当前页面" @click="shareArticle" />
        </div>
      </header>

      <div class="mobile-toolbar" aria-label="移动端工具栏">
        <nav v-if="isArticlePreview || isFavoriteDetail" class="mobile-crumb" aria-label="面包屑导航">
          <template v-if="isArticlePreview">
            <RouterLink to="/blog">建文</RouterLink>
            <span>/</span>
            <b>{{ articleStore.blogTitle || '文章加载中…' }}</b>
          </template>
          <template v-else>
            <RouterLink to="/favorite">收藏</RouterLink>
            <span>/</span>
            <b>{{ articleStore.favoriteTitle || '收藏加载中…' }}</b>
          </template>
        </nav>
        <RouterLink v-else class="mobile-brand" to="/blog" aria-label="AQ LIFE 文章首页">
          <img class="brand-logo" src="/favicon.svg" alt="" /><span>AQ LIFE</span>
        </RouterLink>
        <div class="mobile-actions">
          <ElButton :icon="Search" text aria-label="搜索文章" @click="openMobilePanel('search')" />
          <ElButton v-if="!hideNavigation" :icon="Grid" text :aria-expanded="mobileNavigationOpen"
            aria-controls="navigation" aria-label="展开导航菜单" @click="mobileNavigationOpen = !mobileNavigationOpen" />
          <ElButton v-if="sideManager" :icon="Menu" text aria-label="打开文章目录" @click="openMobilePanel('sidebar')" />
          <ElButton :icon="User" text aria-label="查看作者信息" @click="openMobilePanel('account')" />
          <ElButton :icon="isDark ? Sunny : Moon" text
            :aria-label="isDark ? '切换浅色主题' : '切换深色主题'" @click="toggleTheme" />
          <ElButton v-if="isShareablePage" :icon="Share" text aria-label="分享当前页面" title="分享当前页面" @click="shareArticle" />
        </div>
      </div>

      <div v-if="!hideNavigation" id="navigation" :class="{ 'is-open': mobileNavigationOpen }"><NavigationBar /></div>
      <div id="mainViewport"><RouterView /></div>
    </main>

    <aside id="account">
      <div class="account-author"><FAuthorCard /></div>
      <div class="account-content"><BlogOverview /></div>
    </aside>

    <ElDrawer v-model="mobileDrawerOpen" class="mobile-drawer"
      :title="mobilePanel === 'search' ? '搜索文章' : mobilePanel === 'sidebar' ? '文章目录' : '作者与博文'"
      :size="mobilePanel === 'account' ? 'min(92vw, 420px)' : 'min(90vw, 360px)'"
      :append-to-body="true">
      <div v-if="mobilePanel === 'search'" class="mobile-drawer-search"><SearchBox /></div>
      <div v-else-if="mobilePanel === 'sidebar'" class="mobile-drawer-sidebar">
        <div v-if="route.meta.sidebarType === SidebarType.Preview && articleStore.isLoading" class="toc-skeleton">
          <ElSkeletonItem variant="text" class="toc-skeleton-title" />
          <ElSkeletonItem v-for="index in 7" :key="index" variant="text" class="toc-skeleton-item" />
        </div>
        <component v-else :is="sideManager?.component" v-bind="sideManager?.props" />
      </div>
      <div v-else class="mobile-drawer-account"><FAuthorCard /><BlogOverview /></div>
    </ElDrawer>
  </div>
</template>

<style scoped>
:global(:root) {
  color-scheme: light;
  --app-font-sans: Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", "PingFang SC", "Microsoft YaHei", sans-serif;
  --app-canvas: #f4f6f3; --app-surface: #fff; --app-surface-muted: #f8faf7;
  --app-border: #e6ebe5; --app-border-strong: #d7e0d9;
  --app-text: #1d2924; --app-text-muted: #69766f; --app-text-subtle: #93a098;
  --app-accent: #187a59; --app-accent-soft: #dff1e8;
  --app-radius-sm: 8px; --app-radius-md: 13px; --app-radius-lg: 18px;
  --app-shadow-sm: 0 3px 12px rgb(27 48 37 / 5%); --app-shadow-md: 0 12px 32px rgb(27 48 37 / 8%);
  --el-color-primary: #187a59; --el-color-primary-light-3: #55a184;
  --el-color-primary-light-5: #8abda6; --el-color-primary-light-7: #bfddcd;
  --el-color-primary-light-8: #d1e8dc; --el-color-primary-light-9: #eaf5ee;
  --el-color-primary-dark-2: #126246; --el-bg-color: var(--app-surface);
  --el-bg-color-overlay: var(--app-surface); --el-bg-color-page: var(--app-canvas);
  --el-fill-color: var(--app-surface-muted); --el-fill-color-blank: var(--app-surface);
  --el-fill-color-light: var(--app-surface-muted); --el-fill-color-lighter: #f5f7f6;
  --el-fill-color-extra-light: #fafbfa; --el-border-color: var(--app-border-strong);
  --el-border-color-light: var(--app-border); --el-border-color-lighter: var(--app-border);
  --el-text-color-primary: var(--app-text); --el-text-color-regular: #46564e;
  --el-text-color-secondary: var(--app-text-muted); --el-text-color-placeholder: var(--app-text-subtle);
}
:global(html[data-theme='dark']) {
  color-scheme: dark;
  --app-canvas: #111815; --app-surface: #19221d; --app-surface-muted: #202b25;
  --app-border: #2c3931; --app-border-strong: #3a4a40;
  --app-text: #edf4ef; --app-text-muted: #b0beb5; --app-text-subtle: #819087;
  --app-accent: #63c69a; --app-accent-soft: #203c2e;
  --app-shadow-sm: 0 3px 12px rgb(0 0 0 / 12%); --app-shadow-md: 0 12px 32px rgb(0 0 0 / 24%);
  --el-color-primary: #63c69a; --el-color-primary-light-3: #80d0aa;
  --el-color-primary-light-5: #9bdcbb; --el-color-primary-light-7: #345b46;
  --el-color-primary-light-8: #294536; --el-color-primary-light-9: #203c2e;
  --el-color-primary-dark-2: #9be0bb; --el-bg-color: var(--app-surface);
  --el-bg-color-overlay: var(--app-surface); --el-bg-color-page: var(--app-canvas);
  --el-fill-color: var(--app-surface-muted); --el-fill-color-blank: var(--app-surface);
  --el-fill-color-light: var(--app-surface-muted); --el-fill-color-lighter: #26332b;
  --el-fill-color-extra-light: #222e27; --el-border-color: var(--app-border-strong);
  --el-border-color-light: var(--app-border); --el-border-color-lighter: var(--app-border);
  --el-text-color-primary: var(--app-text); --el-text-color-regular: var(--app-text-muted);
  --el-text-color-secondary: var(--app-text-muted); --el-text-color-placeholder: var(--app-text-subtle);
}
#baseLayout { display:grid; width:100%; height:100%; min-width:0; min-height:0; grid-template-columns:244px minmax(0,1fr) 276px; overflow:hidden; background:var(--app-canvas); color:var(--app-text); font-family:var(--app-font-sans); overscroll-behavior:none; }
#tools { display:flex; min-width:0; min-height:0; flex-direction:column; overflow:hidden; border-right:1px solid var(--app-border); background:var(--app-surface); }
.brand { display:flex; flex:0 0 auto; align-items:center; gap:11px; padding:25px 22px 22px; color:var(--app-text); font-size:16px; font-weight:800; letter-spacing:.02em; text-decoration:none; }
.brand-logo { display:block; width:36px; height:36px; flex:0 0 auto; object-fit:contain; }
.brand-copy { display:flex; flex-direction:column; line-height:1.15; }
.brand-copy small { margin-top:4px; color:var(--app-text-subtle); font-size:9px; font-weight:650; letter-spacing:.18em; }
.tools-search { height:300px; min-height:190px; max-height:38vh; overflow:hidden; border-bottom:1px solid var(--app-border); }
.tools-search :deep(.search-box) { height:100%; }
.workspace-nav { flex:0 0 auto; padding:19px 14px 15px; }
.side-title { margin:0 0 10px 8px; color:var(--app-text-subtle); font-size:10px; font-weight:800; letter-spacing:.16em; }
.tools-content { min-width:0; min-height:0; flex:1 1 auto; overflow:auto; border-top:1px solid var(--app-border); }
.left-foot { flex:0 0 auto; padding:16px 22px 20px; color:var(--app-text-subtle); font-size:10px; line-height:1.8; }
#content { display:grid; width:100%; height:100%; min-width:0; min-height:0; grid-template-rows:68px minmax(0,1fr); overflow:hidden; background:var(--app-canvas); }
.desktop-topbar { position:relative; z-index:4; display:flex; min-width:0; align-items:center; justify-content:space-between; padding:0 34px; border-bottom:1px solid var(--app-border); background:color-mix(in srgb,var(--app-canvas) 90%,transparent); backdrop-filter:blur(16px); }
.crumb { display:flex; min-width:0; align-items:center; gap:0; overflow:hidden; color:var(--app-text-subtle); font-size:12px; white-space:nowrap; }
.crumb a { overflow:hidden; color:var(--app-text-muted); text-decoration:none; text-overflow:ellipsis; }
.crumb a:hover { color:var(--app-accent); }
.crumb b { min-width:0; overflow:hidden; color:var(--app-text); font-weight:650; text-overflow:ellipsis; }
.crumb span { padding:0 8px; opacity:.7; }

.topbar-actions { display:flex; align-items:center; gap:12px; }
.topbar-note { color:var(--app-text-subtle); font-size:11px; }
.theme-button { width:36px; height:36px; color:var(--app-text-muted); }
#navigation { display:none; }
#mainViewport { display:flex; width:100%; height:100%; min-width:0; min-height:0; flex:1 1 0; flex-direction:column; overflow:hidden; }
#mainViewport :deep(.blog-preview) { width:100%; height:100%; min-height:0; flex:1 1 auto; }
#account { display:grid; min-width:0; min-height:0; grid-template-rows:auto minmax(0,1fr); overflow:hidden; border-left:1px solid var(--app-border); background:var(--app-surface); }
.account-author { min-width:0; border-bottom:1px solid var(--app-border); }
.account-content { min-width:0; min-height:0; overflow:auto; }
.toc-skeleton { display:flex; flex-direction:column; gap:16px; padding:24px 20px; }
.toc-skeleton-title { width:42%; height:18px; margin-bottom:8px; }
.toc-skeleton-item { width:82%; height:13px; }
.toc-skeleton-item:nth-child(3n) { width:64%; margin-left:16px; }
.mobile-toolbar { display:none; }
:global(.mobile-drawer .el-drawer__header) { border-bottom:0 !important; box-shadow:none !important; }
.mobile-drawer :deep(.el-drawer__body) { display:flex; height:auto; min-height:0; flex:1 1 auto; flex-direction:column; overflow:hidden; }
.mobile-drawer-search,.mobile-drawer-sidebar,.mobile-drawer-account { display:flex; width:100%; height:auto; min-width:0; min-height:0; flex:1 1 auto; flex-direction:column; overflow:hidden; }
.mobile-drawer-search :deep(.search-box) { min-height:0; flex:1 1 auto; overflow:auto; }
.mobile-drawer-sidebar { min-height:0; flex:1 1 0; padding-bottom:16px; }
.mobile-drawer-sidebar :deep(.toc) { width:100%; height:100%; min-height:0; flex:1 1 auto; }
.mobile-drawer-sidebar :deep(.toc-list) { min-height:0; flex:1 1 auto; overflow-y:auto; }
.mobile-drawer-account { gap:12px; overflow:auto; }
.mobile-drawer-account :deep(.author-skeleton) { height:auto; flex:0 0 auto; }
@media (max-width:1120px) { #baseLayout { grid-template-columns:224px minmax(0,1fr); } #account { display:none; } .desktop-topbar { padding:0 28px; } }
@media (max-width:760px) {
  #baseLayout { height:100dvh; min-height:100dvh; grid-template-columns:minmax(0,1fr); grid-template-rows:minmax(0,1fr); padding-top:env(safe-area-inset-top,0px); padding-bottom:env(safe-area-inset-bottom,0px); }
  #tools,#account,.desktop-topbar { display:none; }
  #content { height:100%; grid-template-rows:52px minmax(0,1fr); }
  .mobile-toolbar { display:flex; min-width:0; align-items:center; justify-content:space-between; gap:8px; padding:0 12px 0 15px; border-bottom:1px solid var(--app-border); background:var(--app-surface); }
  .mobile-brand { display:inline-flex; min-width:0; align-items:center; gap:8px; color:var(--app-text); font-size:13px; font-weight:800; text-decoration:none; }
  .mobile-brand .brand-logo { width:30px; height:30px; }
  .mobile-crumb { display:flex; min-width:0; flex:1 1 auto; align-items:center; gap:0; overflow:hidden; font-size:12px; white-space:nowrap; }
  .mobile-crumb a { flex:0 0 auto; color:var(--app-text-muted); text-decoration:none; }
  .mobile-crumb span { flex:0 0 auto; padding:0 7px; color:var(--app-text-subtle); }
  .mobile-crumb b { min-width:0; overflow:hidden; color:var(--app-text); font-weight:650; text-overflow:ellipsis; }
  .mobile-actions { display:flex; align-items:center; gap:1px; }
  .mobile-actions :deep(.el-button) { display:inline-flex; width:38px; min-width:38px; height:38px; flex:0 0 38px; align-items:center; justify-content:center; margin:0; padding:0; color:var(--app-text-muted); }
  .mobile-actions :deep(.el-button .el-icon) { width:22px; height:22px; font-size:22px; }
  .mobile-actions :deep(.el-button .el-icon svg) { width:22px; height:22px; }
  #navigation { display:none; grid-row:2; max-height:min(52dvh,390px); overflow:auto; border-bottom:1px solid var(--app-border); background:var(--app-surface); }
  #navigation.is-open { display:block; }
  #content.has-mobile-navigation { height:100%; grid-template-rows:52px max-content minmax(0,1fr); }
  #content.has-mobile-navigation #mainViewport { grid-row:3; }
  #mainViewport { grid-row:2; }
}
@media (max-width:380px) { .mobile-toolbar { padding-right:7px; padding-left:10px; } .mobile-brand { gap:6px; font-size:12px; } .mobile-actions :deep(.el-button) { width:35px; min-width:35px; flex-basis:35px; }
  .mobile-actions :deep(.el-button .el-icon), .mobile-actions :deep(.el-button .el-icon svg) { width:20px; height:20px; font-size:20px; } }
</style>