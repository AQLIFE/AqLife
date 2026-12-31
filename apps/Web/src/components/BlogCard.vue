<template>
  <ElCard class="blog-card" shadow="never" role="link" tabindex="0"
    :aria-label="'阅读文章：' + (blog.fileName || '未命名文章')"
    @click="handleClick" @keydown.enter.prevent="handleClick" @keydown.space.prevent="handleClick">
    <div class="blog-card-content">
      <div class="blog-card-meta-top">
        <span class="blog-card-type">{{ blog.category?.categoryName || 'ARTICLE' }}</span>
        <time>{{ formatDate(blog.uploadTime) }}</time>
      </div>
      <h2 class="blog-card-title">{{ blog.fileName || '未命名文章' }}</h2>
      <p class="blog-card-introduction">{{ introduction }}</p>
      <div v-if="blog.tags?.length" class="blog-card-tags">
        <ElTag v-for="(tag, index) in blog.tags" :key="tag.uid ?? index" size="small" effect="plain">{{ tag.name }}</ElTag>
      </div>
      <footer class="blog-card-footer">
        <span class="view-count"><ElIcon><Reading /></ElIcon>{{ blog.viewCount ?? 0 }} 次阅读</span>
        <span class="read-link">阅读全文 <ElIcon><ArrowRight /></ElIcon></span>
      </footer>
    </div>
  </ElCard>
</template>
<script setup lang="ts">
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { ArrowRight, Reading } from '@element-plus/icons-vue'
import { ElCard, ElIcon, ElTag } from 'element-plus'
import type { FileDto } from '@/api'
const props = defineProps<{ blog: FileDto }>()
const router = useRouter()
const introduction = computed(() => props.blog.fileIntroduction?.trim() || '暂无文章简介，点击查看文章内容。')
function formatDate(value?: string | null) {
  if (!value) return ''
  return value.slice(0, 10).replace(/-/g, '.')
}
function handleClick() {
  if (props.blog.uid) void router.push('/preview/' + props.blog.uid)
}
</script>
<style scoped>
.blog-card { position:relative; display:flex; height:100%; min-height:0; overflow:hidden; cursor:pointer; border:1px solid var(--app-border); border-radius:15px; background:var(--app-surface); box-shadow:none; transition:transform 180ms ease,border-color 180ms ease,box-shadow 180ms ease; }
.blog-card::after { position:absolute; top:-68px; right:-72px; width:150px; height:150px; border-radius:50%; background:radial-gradient(circle,var(--app-accent-soft),transparent 70%); content:""; opacity:.65; pointer-events:none; }
.blog-card:hover,.blog-card:focus-visible { transform:translateY(-3px); border-color:color-mix(in srgb,var(--app-accent) 48%,var(--app-border)); box-shadow:var(--app-shadow-md); }
.blog-card:focus-visible { outline:2px solid var(--app-accent); outline-offset:3px; }
.blog-card :deep(.el-card__body) { display:flex; flex:1 1 auto; height:100%; min-height:0; padding:0; }
.blog-card-content { position:relative; z-index:1; display:flex; width:100%; height:100%; min-height:0; flex:1 1 auto; flex-direction:column; padding:19px 20px 15px; }
.blog-card-meta-top { display:flex; align-items:center; justify-content:space-between; gap:8px; color:var(--app-text-subtle); font-size:10px; }
.blog-card-type { max-width:70%; overflow:hidden; padding:4px 7px; border-radius:6px; background:var(--app-accent-soft); color:var(--app-accent); font-size:9px; font-weight:800; letter-spacing:.1em; text-overflow:ellipsis; white-space:nowrap; }
.blog-card-title { display:-webkit-box; overflow:hidden; margin:14px 0 8px; color:var(--app-text); font-size:16px; font-weight:690; letter-spacing:-.02em; line-height:1.5; -webkit-box-orient:vertical; -webkit-line-clamp:2; }
.blog-card-introduction { display:-webkit-box; overflow:hidden; margin:0; color:var(--app-text-muted); font-size:12px; line-height:1.8; -webkit-box-orient:vertical; -webkit-line-clamp:3; }
.blog-card-tags { display:flex; flex-wrap:wrap; gap:7px; padding-top:13px; padding-bottom:14px; }
.blog-card-tags :deep(.el-tag) { height:23px; padding:0 9px; border:1px solid var(--app-border); border-radius:999px; background:var(--app-surface-muted); color:var(--app-text-muted); font-size:10px; font-weight:550; line-height:21px; }
.blog-card-footer { display:flex; align-items:center; justify-content:space-between; gap:10px; margin-top:auto; padding-top:11px; border-top:1px solid var(--app-border); color:var(--app-text-subtle); font-size:10px; }
.view-count,.read-link { display:inline-flex; align-items:center; gap:5px; }
.read-link { color:var(--app-accent); font-weight:750; }
.read-link :deep(.el-icon) { transition:transform 160ms ease; }
.blog-card:hover .read-link :deep(.el-icon) { transform:translateX(3px); }
@media (max-width:760px) { .blog-card,.blog-card-content { min-height:0; } .blog-card-content { padding:18px 18px 14px; } .blog-card-title { margin-top:11px; font-size:15px; } }
@media (prefers-reduced-motion:reduce) { .blog-card,.read-link :deep(.el-icon) { transition:none; } .blog-card:hover { transform:none; } }
</style>