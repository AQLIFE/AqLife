import type { TocNode } from '@aqlife/domain'
import { defineStore } from 'pinia'
import { ref } from 'vue'

export const useArticleStore = defineStore('article', () => {
  const markdown = ref('')
  const blogTitle = ref('')
  const favoriteTitle = ref('')
  const toc = ref<TocNode[]>([])
  const activeAnchor = ref('')
  const isLoading = ref(false)

  return {
    markdown,
    blogTitle,
    favoriteTitle,
    toc,
    activeAnchor,
    isLoading,
  }
})