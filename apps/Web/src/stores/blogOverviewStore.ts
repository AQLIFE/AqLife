import { ref } from 'vue'
import { defineStore } from 'pinia'
import {
  CategoryApi,
  CategoryQueryType,
  FileApi,
  FileOrder,
  FileScope,
  TagApi,
  TagQueryType,
  type CategoryDto,
  type FileDto,
} from '@/api'
import { apiConfiguration } from '@/services/api'
import { useTagStore } from '@/stores/tagStore'

export const useBlogOverviewStore = defineStore('blog-overview', () => {
  const categories = ref<CategoryDto[]>([])
  const hotList = ref<FileDto[]>([])
  const loaded = ref(false)

  const tagApi = new TagApi(apiConfiguration)
  const categoryApi = new CategoryApi(apiConfiguration)
  const fileApi = new FileApi(apiConfiguration)

  let loadPromise: Promise<void> | null = null

  async function loadOverview(): Promise<void> {
    if (loaded.value) return
    if (loadPromise) return loadPromise

    loadPromise = (async () => {
      const tagStore = useTagStore()
      if (tagStore.tagList.length === 0) {
        tagStore.tagList = (await tagApi.apiTagGet({ searchType: TagQueryType.File })).items ?? []
      }

      const [categoryResult, popularResult] = await Promise.all([
        categoryApi.apiCategoryGet({ searchType: CategoryQueryType.File }),
        fileApi.apiFileGet({ scope: FileScope.Blog, order: FileOrder.MostViewed, pageSize: 3 }),
      ])

      categories.value = categoryResult.items ?? []
      hotList.value = popularResult.items ?? []
      loaded.value = true
    })()

    try {
      await loadPromise
    } finally {
      loadPromise = null
    }
  }

  async function refreshPopular(): Promise<void> {
    const result = await fileApi.apiFileGet({
      scope: FileScope.Blog,
      order: FileOrder.MostViewed,
      pageSize: 3,
    })
    hotList.value = result.items ?? []
  }

  return {
    categories,
    hotList,
    loaded,
    loadOverview,
    refreshPopular,
  }
})
