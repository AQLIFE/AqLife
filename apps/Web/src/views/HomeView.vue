<template>
  <div id="Home">{{ corpus }}</div>
</template>

<script setup lang="ts">
import { onBeforeMount, ref, type Ref } from 'vue'
import { CorpusApi } from '@/api'
import { apiConfiguration } from '@/services/api'

const corpusAPI = new CorpusApi(apiConfiguration)
const corpus: Ref<string|undefined> = ref()

onBeforeMount(async () => {
  corpus.value = await corpusAPI.apiCorpusRandomGet()
})
</script>

<style scoped>
#Home {
  display: flex;
  justify-content: center;
  align-items: center;
  height:100%;
  /* text-align: center;    */
}


/* Shared AqLife guest UI theme */
#Home { position: relative; width: min(100% - 32px, 820px); min-height: 220px; height: auto; margin: clamp(28px, 8vh, 80px) auto; padding: clamp(28px, 5vw, 58px); border: 1px solid var(--app-border); border-radius: var(--app-radius-lg); background: var(--app-surface); box-shadow: var(--app-shadow-sm); color: var(--app-text); font-family: Georgia, "Noto Serif SC", serif; font-size: clamp(19px, 2.5vw, 26px); line-height: 1.9; text-align: center; }
#Home::before,
#Home::after { display: block; color: var(--app-accent); font-family: Georgia, serif; font-size: 52px; line-height: .8; }
#Home::before { content: "“"; }
#Home::after { content: "”"; }
@media (max-width: 600px) { #Home { width: calc(100% - 28px); min-height: 180px; margin: 34px auto; padding: 28px 20px; font-size: 18px; } }
</style>
