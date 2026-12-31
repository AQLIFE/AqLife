<script setup lang="ts">
import type { ShareDto } from '@aqlife/api-contract'
import MusicShareCard from './MusicShareCard.vue'
import ArticleShareCard from './ArticleShareCard.vue'
import VideoShareCard from './VideoShareCard.vue'

defineProps<{ share: ShareDto }>()
</script>

<template>
  <div class="timeline-share-card">
    <MusicShareCard v-if="share.contentType === 0" :share="share" />
    <ArticleShareCard v-else-if="share.contentType === 1" :share="share" />
    <VideoShareCard v-else-if="share.contentType === 2" :share="share" />
  </div>
</template>

<style scoped>
.timeline-share-card{width:100%;height:100%;min-height:190px}
.timeline-share-card :deep(.music-share-card),.timeline-share-card :deep(.article-share-card),.timeline-share-card :deep(.video-share-card){height:100%}
</style>
