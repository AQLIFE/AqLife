<template>
  <div class="blog-page">
    <header class="blog-page-header">
      <div>
        <div class="blog-page-eyebrow">
          LATEST ARTICLES
        </div>

        <h1 class="blog-page-title">
          最新文章
        </h1>
      </div>

      <span class="blog-page-count">
        {{ blogStore.cacheBlogList.length }}
      </span>
    </header>

    <ElScrollbar class="blog-scrollbar" @end-reached="loadBlogs" v-loading="isLoading" element-loading-text="正在加载文章...">
      <div v-if="!isLoading && blogStore.cacheBlogList.length === 0" class="blog-empty">
        <div class="blog-empty-title">暂时没有可展示的文章</div>
        <div class="blog-empty-description">如果网络请求失败，请稍后重试。</div>
        <ElButton size="small" @click="retryLoad">重新加载</ElButton>
      </div>
      <div v-else class="blog-grid">
        <BlogCard v-for="item in blogStore.cacheBlogList" :key="item.uid" :blog="item" />
      </div>
    </ElScrollbar>
  </div>
</template>

<script setup lang="ts">
import { notify, useLoadingTask } from '@aqlife/ui-shared'
import { FileApi } from '@/api'
import BlogCard from '@/components/BlogCard.vue'
import { apiConfiguration } from '@/services/api'
import { useBlogStore } from '@/stores/fileStore'
import { ElButton, ElScrollbar } from 'element-plus'
import { onBeforeMount } from 'vue'

const blogStore = useBlogStore()
const { isLoading, run: withBlogLoading } = useLoadingTask('web:blog:list')


async function loadBlogs() {
  if (isLoading.value || !blogStore.hasMore) return

  await withBlogLoading(async () => {
    const fileApi = new FileApi(apiConfiguration)
    const result = await fileApi.apiFileGet({ page: blogStore.page, categoryUID: blogStore.categoryUID })
    blogStore.setBlogList([...blogStore.cacheBlogList, ...(result.items ?? [])])
    blogStore.page = (result.page ?? blogStore.page) + 1
    blogStore.hasMore = result.hasMore ?? false
  })
}

async function retryLoad() {
  blogStore.reset()
  try {
    await loadBlogs()
  } catch {
    blogStore.clearBlogList()
    notify.warning('请求数据失败')
  }
}

onBeforeMount(async () => {
  if (blogStore.cacheBlogList.length > 0) {
    return
  }

  try {
    await loadBlogs()
  } catch {
    blogStore.clearBlogList()
    notify.warning('请求数据失败')
  }
})
</script>

<style lang="css" scoped>
.blog-page {
  width: 100%;
  height: 100%;

  min-width: 0;
  min-height: 0;

  display: flex;
  flex-direction: column;

  overflow: hidden;

  padding: 28px 32px 32px;

  box-sizing: border-box;
}

/* =========================
   Header
   ========================= */

.blog-page-header {
  flex: 0 0 auto;

  display: flex;

  padding: 0 20px;

  align-items: flex-end;
  justify-content: space-between;

  margin-bottom: 22px;
}

.blog-page-eyebrow {
  margin-bottom: 5px;

  color: var(--el-color-primary);

  font-size: 11px;
  font-weight: 600;

  letter-spacing: 0.12em;
}

.blog-page-title {
  margin: 0;

  color: var(--el-text-color-primary);

  font-size: 24px;
  font-weight: 650;

  line-height: 1.3;
}

.blog-page-count {
  color: var(--el-text-color-placeholder);

  font-size: 12px;
}

/* =========================
   Scroll Area
   ========================= */

.blog-scrollbar {
  /*
   * 作为纵向 flex 子项时显式清除固有高度，
   * 让滚动区域严格占据标题下方的剩余空间。
   */
  flex: 1 1 0;
  height: 0;

  min-width: 0;
  min-height: 0;

  padding: 0 20px;

  box-sizing: border-box;
}

.blog-scrollbar :deep(.el-scrollbar__wrap) {
  height: 100%;
  overflow-x: hidden;
}

.blog-scrollbar :deep(.el-scrollbar__view) {
  min-height: 100%;
}

.blog-empty {
  min-height: 220px;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 12px;
  padding: 24px 12px;
  color: var(--el-text-color-secondary);
  text-align: center;
}

.blog-empty-title {
  color: var(--el-text-color-primary);
  font-size: 15px;
  font-weight: 600;
}

.blog-empty-description {
  font-size: 13px;
}

/* =========================
   Article Grid
   ========================= */

.blog-grid {
  min-width: 0;

  display: grid;

  grid-template-columns: repeat(2, minmax(0, 1fr));

  align-content: start;

  gap: 16px;

  padding: 2px;

  box-sizing: border-box;
}

@media (max-width: 900px) {
  .blog-page {
    padding: 18px 12px 16px;
  }

  .blog-page-header {
    padding: 0 4px;
    margin-bottom: 14px;
  }

  .blog-page-title {
    font-size: 21px;
  }

  .blog-scrollbar {
    padding: 0 4px;
  }

  .blog-grid {
    grid-template-columns: minmax(0, 1fr);
    gap: 12px;
    padding: 2px 0 12px;
  }
}

@media (min-width: 901px) and (max-width: 1200px) {
  .blog-page {
    padding: 24px 18px;
  }

  .blog-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>