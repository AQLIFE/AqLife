<script setup lang="ts">
import { computed, ref } from 'vue'
import type { ShareDto } from '@aqlife/api-contract'

const props = defineProps<{ share: ShareDto }>()
const isPlaying = ref(false)
const coverFailed = ref(false)
const coverBroken = ref(false)
const coverUrl = computed(() => coverFailed.value ? props.share.coverSourceUrl || '' : props.share.coverUrl || props.share.coverSourceUrl || '')
function handleCoverError() {
  if (!coverFailed.value && props.share.coverUrl && props.share.coverSourceUrl && props.share.coverUrl !== props.share.coverSourceUrl) coverFailed.value = true
  else coverBroken.value = true
}

const embedUrl = computed(() => {
  if (props.share.platform !== 5 || !props.share.originalUrl) return ''
  try {
    const url = new URL(props.share.originalUrl)
    const bvid = url.pathname.match(/\/video\/(BV[0-9A-Za-z]+)/i)?.[1]
    if (bvid) return `https://player.bilibili.com/player.html?bvid=${encodeURIComponent(bvid)}&autoplay=0&danmaku=0&high_quality=1`
    const aid = url.pathname.match(/\/video\/av(\d+)/i)?.[1]
    if (aid) return `https://player.bilibili.com/player.html?aid=${encodeURIComponent(aid)}&autoplay=0&danmaku=0&high_quality=1`
  } catch { /* Invalid or unsupported source URL falls back to the original page. */ }
  return ''
})

const platformName = computed(() => props.share.platform === 5 ? 'Bilibili' : props.share.platform === 6 ? 'X' : 'VIDEO')
function openOrPlay() {
  if (embedUrl.value) {
    isPlaying.value = true
    return
  }
  if (props.share.originalUrl) window.open(props.share.originalUrl, '_blank', 'noopener,noreferrer')
}
</script>

<template>
  <article class="video-share-card">
    <div class="video-stage">
      <iframe v-if="isPlaying && embedUrl" :src="embedUrl" title="Bilibili 视频播放器" loading="lazy"
        referrerpolicy="strict-origin-when-cross-origin"
        allow="accelerometer; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
        allowfullscreen />
      <template v-else>
        <img v-if="coverUrl && !coverBroken" class="video-cover" :src="coverUrl" :alt="share.title || '视频封面'" loading="lazy" @error="handleCoverError" />
        <div v-else class="video-cover-fallback"><span>▶</span><small>{{ platformName }}</small></div>
        <button class="video-play" type="button" @click="openOrPlay" :aria-label="embedUrl ? '播放视频' : '打开原视频'">
          <span>▶</span>
        </button>
        <span class="video-platform">{{ platformName }}</span>
      </template>
    </div>
    <div class="video-info">
      <h3>{{ share.title || '未命名视频' }}</h3>
      <div class="video-meta"><span>{{ share.creator || '创作者未注明' }}</span><a :href="share.originalUrl || '#'" target="_blank" rel="noopener noreferrer">观看原视频 ↗</a></div>
    </div>
  </article>
</template>

<style scoped>
.video-share-card{display:flex;height:100%;min-height:190px;flex-direction:column;overflow:hidden;border:1px solid var(--app-border);border-radius:12px;background:var(--app-surface);box-shadow:var(--app-shadow-sm)}
.video-stage{position:relative;min-height:0;flex:1 1 auto;overflow:hidden;background:#101512;aspect-ratio:16/9}
.video-stage iframe{position:absolute;inset:0;width:100%;height:100%;border:0;background:#101512}
.video-cover{position:absolute;inset:0;width:100%;height:100%;object-fit:cover;opacity:.9}
.video-cover-fallback{position:absolute;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:9px;background:radial-gradient(circle at center,#34473c,#111815);color:white}
.video-cover-fallback span{font-size:30px}.video-cover-fallback small{font-size:9px;letter-spacing:.2em;opacity:.7}
.video-play{position:absolute;top:50%;left:50%;display:grid;width:48px;height:48px;place-items:center;border:1px solid rgb(255 255 255 / 70%);border-radius:50%;background:rgb(12 18 15 / 65%);color:white;font-size:16px;cursor:pointer;transform:translate(-50%,-50%);transition:transform .18s ease,background .18s ease}
.video-play:hover{background:var(--app-accent);transform:translate(-50%,-50%) scale(1.08)}
.video-platform{position:absolute;top:9px;left:10px;padding:4px 7px;border-radius:4px;background:rgb(0 0 0 / 58%);color:white;font-size:8px;font-weight:800;letter-spacing:.12em}
.video-info{padding:10px 12px 11px}.video-info h3{display:-webkit-box;overflow:hidden;margin:0 0 7px;color:var(--app-text);font-size:12px;line-height:1.45;font-weight:750;-webkit-box-orient:vertical;-webkit-line-clamp:2}
.video-meta{display:flex;align-items:center;justify-content:space-between;gap:6px;color:var(--app-text-subtle);font-size:9px}.video-meta span{overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.video-meta a{flex:0 0 auto;color:var(--app-accent);font-weight:750;text-decoration:none}
</style>