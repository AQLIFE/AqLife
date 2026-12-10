import { defineStore } from 'pinia'
import { ref } from 'vue'
import type { CategoryDto, FavoriteDto, TagDto } from '@/api'

export const useFavoriteStore = defineStore('favoriteArchive', () => {
  const items = ref<FavoriteDto[]>([])
  const tags = ref<TagDto[]>([])
  const categories = ref<CategoryDto[]>([])
  const loading = ref(false)
  const loadError = ref(false)
  const hasMore = ref(false)
  const page = ref(1)
  const selectedCategory = ref('')
  const selectedTag = ref('')
  const imageUrls = ref<Record<string, string>>({})
  const loaded = ref(false)
  const filtersLoaded = ref(false)

  return {
    items, tags, categories, loading, loadError, hasMore, page,
    selectedCategory, selectedTag, imageUrls, loaded, filtersLoaded,
  }
})
