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
  <article class="music-share-card">
    <a class="music-main" :href="share.originalUrl || '#'" target="_blank" rel="noopener noreferrer">
      <div class="album-art">
        <img v-if="coverUrl && !coverBroken" :src="coverUrl" :alt="share.title || '专辑封面'" loading="lazy" @error="handleCoverError" />
        <span v-else class="music-disc">♫</span>
        <span class="play-mark" aria-hidden="true">▶</span>
      </div>
      <div class="music-info">
        <div class="music-kicker"><span class="equalizer">▮▮▮</span> MUSIC SHARE</div>
        <h3>{{ share.title || '未命名音乐' }}</h3>
        <p>{{ share.creator || '未知艺术家' }}</p>
        <span class="music-platform">{{ share.platform === 1 ? 'QQ 音乐' : share.platform === 2 ? '网易云音乐' : '音乐' }}</span>
      </div>
    </a>
    <footer><span>{{ formatDate(share.sharedAt) }}</span><a :href="share.originalUrl || '#'" target="_blank" rel="noopener noreferrer">前往收听 <span aria-hidden="true">↗</span></a></footer>
  </article>
</template>

<style scoped>
.music-share-card{display:flex;height:100%;min-height:190px;flex-direction:column;justify-content:space-between;overflow:hidden;border:1px solid var(--app-border);border-radius:12px;background:linear-gradient(145deg,var(--app-surface),var(--app-surface-muted));box-shadow:var(--app-shadow-sm)}
.music-main{display:flex;flex:1 1 auto;min-width:0;align-items:center;gap:16px;padding:17px 15px 14px;color:inherit;text-decoration:none}
.album-art{position:relative;width:120px;height:120px;flex:0 0 120px;overflow:hidden;border-radius:10px;background:var(--app-accent-soft);box-shadow:0 7px 18px rgb(0 0 0 / 12%)}
.album-art img{width:100%;height:100%;object-fit:cover}.music-disc{display:grid;width:100%;height:100%;place-items:center;color:var(--app-accent);font-size:48px}
.play-mark{position:absolute;right:7px;bottom:7px;display:grid;width:27px;height:27px;place-items:center;border:1px solid rgb(255 255 255 / 55%);border-radius:50%;background:rgb(20 30 25 / 68%);color:white;font-size:10px}
.music-info{min-width:0;flex:1 1 auto}.music-kicker{display:flex;align-items:center;gap:7px;color:var(--app-accent);font-size:8px;font-weight:850;letter-spacing:.16em}.equalizer{font-size:9px;letter-spacing:-2px}
.music-info h3{display:-webkit-box;overflow:hidden;margin:9px 0 5px;color:var(--app-text);font-size:16px;line-height:1.45;font-weight:750;-webkit-box-orient:vertical;-webkit-line-clamp:2}
.music-info p{overflow:hidden;margin:0;color:var(--app-text-muted);font-size:12px;text-overflow:ellipsis;white-space:nowrap}.music-platform{display:inline-block;margin-top:11px;padding:4px 8px;border-radius:5px;background:var(--app-accent-soft);color:var(--app-accent);font-size:9px;font-weight:700}
.music-share-card footer{display:flex;align-items:center;justify-content:space-between;gap:8px;padding:10px 15px;border-top:1px solid var(--app-border);color:var(--app-text-subtle);font-size:9px}
.music-share-card footer a{color:var(--app-accent);font-size:10px;font-weight:750;text-decoration:none}
@media(max-width:760px){.music-main{gap:10px;padding:12px}.album-art{width:82px;height:82px;flex-basis:82px}.music-info h3{font-size:13px}}
</style>