<template>
  <div class="blog-page">
    <header class="blog-page-header">
      <div>
        <div class="blog-page-eyebrow">THE JOURNAL</div>

        <h1 class="blog-page-title">最新文章</h1>
        <p class="blog-page-intro">记录想法、经验与正在探索的事。</p>
      </div>

      <span class="blog-page-count">
        {{ blogStore.cacheBlogList.length }} 篇文章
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
  padding: clamp(18px, 3vw, 36px) clamp(14px, 3vw, 32px) 28px;
  box-sizing: border-box;
}
.blog-page-header {
  flex: 0 0 auto;
  width: min(100%, 1120px);
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 20px;
  margin: 0 auto 24px;
  padding: 0 2px;
}
.blog-page-eyebrow {
  margin-bottom: 7px;
  color: var(--app-accent);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.16em;
}
.blog-page-title {
  margin: 0;
  color: var(--app-text);
  font-size: clamp(25px, 3vw, 32px);
  font-weight: 650;
  letter-spacing: -0.035em;
  line-height: 1.25;
}
.blog-page-intro {
  margin: 9px 0 0;
  color: var(--app-text-muted);
  font-size: 13px;
  line-height: 1.7;
}
.blog-page-count {
  flex: 0 0 auto;
  padding: 7px 11px;
  border: 1px solid var(--app-border);
  border-radius: 999px;
  background: var(--app-surface);
  color: var(--app-text-muted);
  font-size: 12px;
  font-variant-numeric: tabular-nums;
}
.blog-scrollbar {
  flex: 1 1 0;
  width: min(100%, 1124px);
  height: 0;
  min-width: 0;
  min-height: 0;
  margin: 0 auto;
  padding: 0 2px;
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
  min-height: 240px;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 12px;
  padding: 28px 14px;
  color: var(--app-text-muted);
  text-align: center;
}
.blog-empty-title {
  color: var(--app-text);
  font-size: 16px;
  font-weight: 650;
}
.blog-empty-description {
  font-size: 13px;
  line-height: 1.7;
}
.blog-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  align-content: start;
  gap: 18px;
  padding: 2px 2px 16px;
  box-sizing: border-box;
}
@media (max-width: 900px) {
  .blog-page {
    padding: 20px 14px 18px;
  }
  .blog-page-header {
    margin-bottom: 17px;
  }
  .blog-page-title {
    font-size: 25px;
  }
  .blog-scrollbar {
    padding: 0;
  }
  .blog-grid {
    grid-template-columns: minmax(0, 1fr);
    gap: 12px;
    padding: 2px 1px 14px;
  }
}
@media (min-width: 901px) and (max-width: 1200px) {
  .blog-grid {
    gap: 14px;
  }
}
@media (max-width: 360px) {
  .blog-page-count {
    padding: 6px 8px;
    font-size: 11px;
  }
}
</style>