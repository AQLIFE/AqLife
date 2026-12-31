<script setup lang="ts">
import { computed, ref } from 'vue'
import type { ShareDto } from '@aqlife/api-contract'

const props = defineProps<{ share: ShareDto }>()
const coverFailed = ref(false)
const coverBroken = ref(false)
const coverUrl = computed(() => coverFailed.value ? props.share.coverSourceUrl || '' : props.share.coverUrl || props.share.coverSourceUrl || '')
function handleCoverError() {
  if (!coverFailed.value && props.share.coverUrl && props.share.coverSourceUrl && props.share.coverUrl !== props.share.coverSourceUrl) coverFailed.value = true
  else coverBroken.value = true
}

function formatDate(value?: Date) {
  if (!value) return ''
  const date = value instanceof Date ? value : new Date(value)
  return Number.isNaN(date.getTime()) ? '' : new Intl.DateTimeFormat('zh-CN', { year: 'numeric', month: 'short', day: 'numeric' }).format(date)
}
</script>

<template>
  <article class="article-share-card">
    <a class="article-cover" :href="share.originalUrl || '#'" target="_blank" rel="noopener noreferrer">
      <img v-if="coverUrl && !coverBroken" :src="coverUrl" :alt="share.title || '文章封面'" loading="lazy" @error="handleCoverError" />
      <span v-else class="cover-placeholder">READING NOTES</span>
      <span class="article-type">ARTICLE</span>
    </a>
    <div class="article-body">
      <div class="article-source">{{ share.platform === 3 ? '博客园' : '外部文章' }} <span>·</span> {{ formatDate(share.sharedAt) }}</div>
      <h3><a :href="share.originalUrl || '#'" target="_blank" rel="noopener noreferrer">{{ share.title || '未命名文章' }}</a></h3>
      <p v-if="share.description">{{ share.description }}</p>
      <div class="article-footer"><span>{{ share.creator || '作者未注明' }}</span><a :href="share.originalUrl || '#'" target="_blank" rel="noopener noreferrer">阅读原文 ↗</a></div>
    </div>
  </article>
</template>

<style scoped>
.article-share-card{display:flex;height:100%;min-height:190px;flex-direction:column;overflow:hidden;border:1px solid var(--app-border);border-radius:12px;background:var(--app-surface);box-shadow:var(--app-shadow-sm)}
.article-cover{position:relative;display:grid;height:108px;flex:0 0 108px;place-items:center;overflow:hidden;background:linear-gradient(135deg,var(--app-accent-soft),var(--app-surface-muted));text-decoration:none}
.article-cover img{width:100%;height:100%;object-fit:cover;transition:transform .35s ease}.article-cover:hover img{transform:scale(1.035)}
.cover-placeholder{color:var(--app-accent);font-family:Georgia,serif;font-size:13px;font-weight:700;letter-spacing:.18em}
.article-type{position:absolute;top:9px;left:10px;padding:4px 7px;border:1px solid rgb(255 255 255 / 25%);border-radius:4px;background:rgb(20 30 25 / 62%);color:white;font-size:8px;font-weight:800;letter-spacing:.14em}
.article-body{display:flex;min-height:0;flex:1;flex-direction:column;padding:11px 13px 10px}
.article-source{color:var(--app-text-subtle);font-size:9px}.article-source span{padding:0 4px;color:var(--app-accent)}
.article-body h3{display:-webkit-box;overflow:hidden;margin:7px 0 5px;font-family:Georgia,"Noto Serif SC",serif;font-size:14px;line-height:1.45;font-weight:750;-webkit-box-orient:vertical;-webkit-line-clamp:2}
.article-body h3 a{color:var(--app-text);text-decoration:none}.article-body h3 a:hover{color:var(--app-accent)}
.article-body p{display:-webkit-box;overflow:hidden;margin:0 0 8px;color:var(--app-text-muted);font-size:10px;line-height:1.55;-webkit-box-orient:vertical;-webkit-line-clamp:2}
.article-footer{display:flex;align-items:center;justify-content:space-between;gap:6px;margin-top:auto;padding-top:7px;border-top:1px solid var(--app-border);color:var(--app-text-subtle);font-size:9px}
.article-footer span{overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.article-footer a{flex:0 0 auto;color:var(--app-accent);font-weight:750;text-decoration:none}
@media(max-width:760px){.article-cover{height:92px;flex-basis:92px}.article-body h3{font-size:12px}}
</style>