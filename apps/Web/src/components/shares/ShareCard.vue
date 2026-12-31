<script setup lang="ts">
import type { ShareDto } from '@aqlife/api-contract'
import MusicShareCard from './MusicShareCard.vue'
import ArticleShareCard from './ArticleShareCard.vue'
import VideoShareCard from './VideoShareCard.vue'

defineProps<{ share: ShareDto }>()
</script>

<template>
  <MusicShareCard v-if="share.contentType === 0" :share="share" />
  <ArticleShareCard v-else-if="share.contentType === 1" :share="share" />
  <VideoShareCard v-else-if="share.contentType === 2" :share="share" />
</template>
