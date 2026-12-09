<template>
  <ElCard
    class="blog-card"
    shadow="never"
    role="link"
    tabindex="0"
    :aria-label="`阅读文章：${blog.fileName || '未命名文章'}`"
    @click="handleClick"
    @keydown.enter.prevent="handleClick"
    @keydown.space.prevent="handleClick"
  >
    <div class="blog-card-content">

      <div class="blog-card-type">
        .MD
      </div>

      <h2 class="blog-card-title">
        {{ blog.fileName || '未命名文章' }}
      </h2>

      <p class="blog-card-introduction">
        {{ introduction }}
      </p>

      <div class="blog-card-tags">
        <ElTag size="small" type="success">{{ blog.category?.categoryName }}</ElTag>
        <ElTag v-for="(tag, index) in blog.tags" :key="index" size="small" effect="plain" :type="'info'">
          {{ tag.name }}
        </ElTag>
      </div>

      <footer class="blog-card-footer">

        <div class="blog-card-date">
          <ElIcon>
            <Clock />
          </ElIcon>

          <span>
            {{ formatDate(blog.uploadTime) }}
          </span>
        </div>

        <div class="blog-card-meta">

          <span>
            <ElIcon>
              <View />
            </ElIcon>

            {{ blog.viewCount }}
          </span>

          <ElIcon class="blog-card-arrow">
            <ArrowRight />
          </ElIcon>

        </div>

      </footer>

    </div>
  </ElCard>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRouter } from 'vue-router'

import {
  ArrowRight,
  Clock,
  View,
} from '@element-plus/icons-vue'

import {
  ElCard,
  ElIcon,
  ElTag,
} from 'element-plus'

import type { FileDto } from '@/api'
const props = defineProps<{
  blog: FileDto
}>()

const router = useRouter()

const demo =
  '暂无文章简介，点击查看文章内容。'

const introduction = computed(() => {
  const value =
    props.blog.fileIntroduction?.trim()

  return value || demo
})

function formatDate(
  value?: string | null,
) {
  if (!value) {
    return ''
  }

  return value.slice(0, 10)
}

function handleClick() {
  router.push(
    `/preview/${props.blog.uid}`,
  )
}
</script>

<style scoped>
.blog-card {
  position: relative;
  min-height: 238px;
  overflow: hidden;
  cursor: pointer;
  border: 1px solid var(--app-border);
  border-radius: var(--app-radius-md);
  background: var(--app-surface);
  transition:
    transform var(--app-transition),
    border-color var(--app-transition),
    box-shadow var(--app-transition);
}
.blog-card:hover,
.blog-card:focus-visible {
  transform: translateY(-3px);
  border-color: var(--el-color-primary-light-5);
  box-shadow: var(--app-shadow-md);
}
.blog-card:focus-visible {
  outline: 2px solid var(--app-accent);
  outline-offset: 3px;
}
.blog-card :deep(.el-card__body) {
  height: 100%;
  padding: 0;
}
.blog-card-content {
  min-height: 238px;
  display: flex;
  flex-direction: column;
  padding: 22px 24px 17px;
  box-sizing: border-box;
}
.blog-card-type {
  margin-bottom: 9px;
  color: var(--app-accent);
  font-size: 10px;
  font-weight: 750;
  letter-spacing: 0.14em;
}
.blog-card-title {
  display: -webkit-box;
  overflow: hidden;
  margin: 0 0 10px;
  color: var(--app-text);
  font-size: 17px;
  font-weight: 650;
  line-height: 1.5;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 2;
}
.blog-card-introduction {
  display: -webkit-box;
  overflow: hidden;
  margin: 0;
  color: var(--app-text-muted);
  font-size: 13px;
  line-height: 1.8;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 3;
}
.blog-card-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  padding-top: 15px;
}
.blog-card-tags :deep(.el-tag) {
  border-radius: 5px;
}
.blog-card-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-top: auto;
  padding-top: 12px;
  border-top: 1px solid var(--app-border);
  color: var(--app-text-subtle);
  font-size: 11px;
}
.blog-card-date,
.blog-card-meta,
.blog-card-meta > span {
  display: flex;
  align-items: center;
  gap: 6px;
}
.blog-card-meta {
  gap: 12px;
}
.blog-card-arrow {
  color: var(--app-text-subtle);
  transition: color var(--app-transition), transform var(--app-transition);
}
.blog-card:hover .blog-card-arrow,
.blog-card:focus-visible .blog-card-arrow {
  color: var(--app-accent);
  transform: translateX(3px);
}
@media (max-width: 900px) {
  .blog-card,
  .blog-card-content {
    min-height: 218px;
  }
  .blog-card-content {
    padding: 19px 19px 15px;
  }
}
@media (prefers-reduced-motion: reduce) {
  .blog-card,
  .blog-card-arrow {
    transition: none;
  }
  .blog-card:hover {
    transform: none;
  }
}
</style>