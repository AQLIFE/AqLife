<script setup lang="ts">
import { RouterView, useRoute } from 'vue-router'
import NavigationBar from '@/components/NavigationBar.vue'
// import DevPlan from './components/DevPlan.vue'
import FAuthorCard from '@/components/skeletons/FAuthorCard.vue'
import SearchBox from '@/components/SearchBox.vue'
import { SidebarType } from '@/types/sidebarType'
import BlogOverview from '@/components/BlogOverview.vue'
import { computed, ref, watch, type Component } from 'vue'
import { ElButton, ElDrawer, ElSkeletonItem } from 'element-plus'
import { Grid, Menu, Search, User } from '@element-plus/icons-vue'
import TocTree from './components/TocTree.vue'
import { useArticleStore } from './stores/articleStore.ts'

const articleStore = useArticleStore()
const route = useRoute()
const hideNavigation = computed(() => route.meta.hideNavigation === true)
const mobileDrawerOpen = ref(false)
const mobileNavigationOpen = ref(false)
const mobilePanel = ref<'search' | 'sidebar' | 'account'>('search')

watch(() => route.fullPath, () => {
  mobileNavigationOpen.value = false
})

function openMobilePanel(panel: 'search' | 'sidebar' | 'account') {
  mobilePanel.value = panel
  mobileDrawerOpen.value = true
}
const sideManager = computed(():{component:Component,props:object}|null => {
    switch (route.meta.sidebarType) {
        case SidebarType.Preview:
            return {
                component: TocTree,
                props: {
                    items: articleStore.toc,
                    title: articleStore.blogTitle,
                },
            }

        // case SidebarType.About:
        //     return {
        //         component: DevPlan,
        //         props: {},
        //     }

        default:
            return null
    }
})

</script>

<template>
  <div id="baseLayout" :class="{ 'is-navigation-hidden': hideNavigation }">
    <aside id="tools">
     <div class="tools-search">
      <SearchBox/>
     </div>
     <div class="tools-content">
        <div v-if="route.meta.sidebarType === SidebarType.Preview && articleStore.isLoading" class="toc-skeleton">
          <ElSkeletonItem variant="text" class="toc-skeleton-title" />
          <ElSkeletonItem v-for="index in 7" :key="index" variant="text" class="toc-skeleton-item" />
        </div>
        <component v-else :is="sideManager?.component" v-bind="sideManager?.props"/>
      </div>
    </aside>
    <main id="content">
      <div class="mobile-toolbar" aria-label="移动端工具栏">
        <ElButton :icon="Search" text @click="openMobilePanel('search')">
          搜索
        </ElButton>
        <ElButton v-if="!hideNavigation" :icon="Grid" text :aria-expanded="mobileNavigationOpen" aria-controls="navigation" @click="mobileNavigationOpen = !mobileNavigationOpen">
          菜单
        </ElButton>
        <ElButton v-if="sideManager" :icon="Menu" text @click="openMobilePanel('sidebar')">
          {{ route.meta.sidebarType === SidebarType.Preview ? '目录' : '工具' }}
        </ElButton>
        <ElButton :icon="User" text @click="openMobilePanel('account')">
          个人
        </ElButton>
      </div>
      <div v-if="!hideNavigation" id="navigation" :class="{ 'is-open': mobileNavigationOpen }">
        <NavigationBar/>
      </div>
      <div id="mainViewport">
        <RouterView/>
      </div>
    </main>
    <aside id="account">
      <div class="account-author">
        <FAuthorCard/>
      </div>
      <div class="account-content">
        <BlogOverview/>
      </div>
    </aside>

    <ElDrawer
      v-model="mobileDrawerOpen"
      class="mobile-drawer"
      :title="mobilePanel === 'search' ? '搜索' : mobilePanel === 'sidebar' ? (route.meta.sidebarType === SidebarType.Preview ? '文章目录' : '工具') : '个人与博文'"
      :size="mobilePanel === 'account' ? 'min(92vw, 420px)' : 'min(90vw, 360px)'"
      :append-to-body="true"
      destroy-on-close
    >
      <div v-if="mobilePanel === 'search'" class="mobile-drawer-search">
        <SearchBox />
      </div>
      <div v-else-if="mobilePanel === 'sidebar'" class="mobile-drawer-sidebar">
        <div v-if="route.meta.sidebarType === SidebarType.Preview && articleStore.isLoading" class="toc-skeleton">
          <ElSkeletonItem variant="text" class="toc-skeleton-title" />
          <ElSkeletonItem v-for="index in 7" :key="index" variant="text" class="toc-skeleton-item" />
        </div>
        <component v-else :is="sideManager?.component" v-bind="sideManager?.props" />
      </div>
      <div v-else class="mobile-drawer-account">
        <FAuthorCard />
        <BlogOverview />
      </div>
    </ElDrawer>
  </div>
</template>

<style scoped>
#baseLayout {
  width: 100%;
  height: 100%;

  min-width: 0;
  min-height: 0;

  display: grid;

  grid-template-columns:
    clamp(220px, 22vw, 300px) minmax(0, 1fr) clamp(220px, 22vw, 300px);

  overflow: hidden;

  background-color: var(--back_color_lv1);

  -webkit-user-drag: none;
  overscroll-behavior: none;
}


.mobile-toolbar {
  display: none;
}

/* =========================================================
   左侧
   ========================================================= */

#tools {
  min-width: 0;
  min-height: 0;

  display: grid;
  border-right: 1px solid var(--el-border-color-lighter);
  grid-template-rows:
    auto minmax(0, 1fr);

  overflow: hidden;
  background: var(--el-bg-color);
}


/* 搜索框 */

.tools-search {
  min-width: 0;

  overflow: hidden;
  /* border-bottom: 1px solid #ddd; */
}


/* TOC / ADemo */

.tools-content {
  min-width: 0;
  min-height: 0;

  overflow: hidden;
}


/* =========================================================
   中间
   ========================================================= */

#content {
  min-width: 0;
  min-height: 0;

  display: grid;

  grid-template-rows:
    60px minmax(0, 1fr);
    

  overflow: hidden;

  background-color: var(--el-bg-color-page);
}


#baseLayout.is-navigation-hidden #content {
  grid-template-rows: minmax(0, 1fr);
}

/* =========================================================
   NavigationBar
   ========================================================= */

#navigation {
  min-width: 0;

  height: 60px;

  overflow: hidden;

  background-color: var(--el-bg-color);
  border-bottom: 1px solid var(--el-border-color-lighter);
}


/* =========================================================
   RouterView 容器
   ========================================================= */

#mainViewport {
  min-width: 0;
  min-height: 0;

  overflow: hidden;
}


/* =========================================================
   右侧
   ========================================================= */

#account {
  min-width: 0;
  min-height: 0;

  display: grid;

  grid-template-rows:
    auto 1fr;

  overflow: hidden;
  background: var(--el-bg-color);
  border-left: 1px solid var(--el-border-color-lighter);
}


/* 作者 */

.account-author {
  min-width: 0;
  min-height: 0;

  overflow: hidden;
  /* border-bottom:1px solid #ddd; */
}


/* BlogOverview / DevPlanCard */

.account-content {
  min-width: 0;
  min-height: 0;

  overflow: hidden;
}

.toc-skeleton { padding: 24px 20px; display: flex; flex-direction: column; gap: 16px; }
.toc-skeleton-title { width: 42%; height: 18px; margin-bottom: 8px; }
.toc-skeleton-item { width: 82%; height: 13px; }
.toc-skeleton-item:nth-child(3n) { width: 64%; margin-left: 16px; }

.mobile-drawer-search,
.mobile-drawer-sidebar,
.mobile-drawer-account {
  width: 100%;
  height: 100%;
  min-width: 0;
  min-height: 0;
  overflow: auto;
}

.mobile-drawer-search {
  display: flex;
  flex-direction: column;
}

.mobile-drawer-search :deep(.search-box) {
  min-height: 100%;
  overflow: visible;
}

.mobile-drawer-sidebar {
  padding-bottom: 16px;
}

.mobile-drawer-account {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.mobile-drawer-account :deep(.author-skeleton) {
  height: auto;
  flex: 0 0 auto;
}

@media (max-width: 900px) {
  #baseLayout {
    height: 100dvh;
    min-height: 100dvh;
    padding-top: env(safe-area-inset-top, 0px);
    padding-bottom: env(safe-area-inset-bottom, 0px);
    grid-template-columns: minmax(0, 1fr);
    grid-template-rows: minmax(0, 1fr);
  }

  #tools,
  #account {
    display: none;
  }

  #content {
    grid-template-rows: 44px max-content minmax(0, 1fr);
  }

  #baseLayout.is-navigation-hidden #content {
    grid-template-rows: 44px minmax(0, 1fr);
  }

  /* Keep the article viewport in the final flexible grid row even when
     the collapsed navigation is display:none and leaves row 2 empty. */
  #navigation {
    grid-row: 2;
  }

  #mainViewport {
    grid-row: 3;
  }

  #baseLayout.is-navigation-hidden #mainViewport {
    grid-row: 2;
  }

  .mobile-toolbar {
    display: flex;
    align-items: center;
    justify-content: space-around;
    gap: 8px;
    padding: 0 10px;
    border-bottom: 1px solid var(--el-border-color-lighter);
    background: var(--el-bg-color);
  }

  .mobile-toolbar :deep(.el-button) {
    min-height: 36px;
    margin: 0;
    padding: 8px 12px;
  }

  #navigation {
    display: none;
    height: auto;
    max-height: 50dvh;
    overflow-y: auto;
    border-bottom: 1px solid var(--el-border-color-lighter);
  }

  #navigation.is-open {
    display: block;
  }
}

@media (max-width: 480px) {
  #content {
    grid-template-rows: 44px max-content minmax(0, 1fr);
  }

  #baseLayout.is-navigation-hidden #content {
    grid-template-rows: 44px minmax(0, 1fr);
  }

  #navigation {
    max-height: 50dvh;
  }
}
</style>
