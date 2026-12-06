<template>
  <div class="dataview">
    <MgsPageHeader title="文件" description="管理文件, 编写草稿和发布文件"><template #actions>
        <ElButton :icon="Upload" @click="handleUploadFile">Upload</ElButton>
        <ElButton type="primary" :icon="Plus" @click="handleAddFile">New article</ElButton>
      </template>
    </MgsPageHeader>
    <MgsToolbar>
      <ElSegmented v-model="selectMode" :options="segmentedMode"/>

      <ElInput v-model="searchText" :disabled="filterDisabled || !searchField" @keyup.enter="onSearchEnter"
        placeholder="Search..." class="toolbar-control"><template #prepend>
          <ElSelect v-model="searchField" placeholder="Field" style="width:100px">
            <ElOption v-for="option in searchFieldOptions" :key="option.value" :label="option.label"
              :value="option.value" />
          </ElSelect>
        </template>
      </ElInput>

      <ElSelect v-model="selectedCategory" clearable filterable placeholder="全部分类" :disabled="filterDisabled"
        class="toolbar-control">
        <ElOption v-for="category in categories" :key="category.uid" :label="category.categoryName ?? '未命名分类'"
          :value="category.uid ?? ''" />
      </ElSelect>

      <ElSelect v-model="selectedTags" multiple collapse-tags filterable placeholder="Tags" :disabled="filterDisabled"
        class="toolbar-control" value-key="uid">
        <ElOption v-for="(tag, index) in tagOptions" :key="tag.uid ?? tag.name ?? index" :label="tag.name ?? ''"
          :value="tag" />
      </ElSelect>

      <ElDatePicker type="daterange" range-separator="to" start-placeholder="Start" end-placeholder="End"
        value-format="YYYY-MM-DD" format="YYYY-MM-DD" v-model="dateRange" :disabled="filterDisabled" />
    </MgsToolbar>

    <MgsPageContainer class="table-container">
    <ElTable :data="tableData" v-loading="isFileListLoading" element-loading-text="正在加载文件..." empty-text="暂无文件" highlight-current-row @row-click="activeRow" height="100%" class="data-table">
      <ElTableColumn v-for="column in tableColumns" :key="column.prop" :prop="column.prop" :label="column.label"
        :width="column.width" :sortable="column.sortable"
        :filters="column.filter?.options.map(option => ({ text: option.label, value: option.value.toString() }))"
        :filter-method="column.filter ? (value, row) => `${row[column.prop]}` === value : undefined"
        :filter-multiple="column.filter?.multiple ?? false">
        <template #default="{ row }">
          <FilePreviewCell
            v-if="column.renderer === FilePreviewCell"
            :row="row"
            :value="row[column.prop]"
            @preview-image="openImagePreview"
            @preview-video="openVideoPreview"
          />
          <component
            v-else-if="column.renderer"
            :is="column.renderer"
            :row="row"
            :value="row[column.prop]"
          />
          <template v-else-if="column.prop === 'category'">{{ row.category?.categoryName || '未分类' }}</template>
          <template v-else>{{ row[column.prop] }}</template>
        </template>
      </ElTableColumn>
    </ElTable>
    </MgsPageContainer>

    <div
      v-if="previewImageUrl || previewVideoUrl"
      class="image-preview-mask"
      role="presentation"
      @click="closeImagePreview"
    >
      <img v-if="previewImageUrl" class="image-preview-content" :src="previewImageUrl" alt="图片预览">
      <video v-else class="video-preview-content" :src="previewVideoUrl" controls autoplay playsinline preload="metadata" @click.stop />
      <section v-if="activeImageFile" class="image-management-panel" @click.stop>
        <div class="image-management-heading">
          <strong>{{ activeImageFile.fileName || '文件管理' }}</strong>
          <ElButton text @click="closeImagePreview">关闭预览</ElButton>
        </div>
        <label class="management-label">UUID</label>
        <div class="image-uid-row">
          <ElInput :model-value="activeImageFile.uid" readonly />
          <ElButton :icon="CopyDocument" :disabled="!activeImageFile.uid" @click="copyActiveFileUid">复制</ElButton>
        </div>
        <label class="management-label">分类</label>
        <ElSelect
          :model-value="imageSelectedCategory"
          clearable
          filterable
          placeholder="选择分类"
          class="image-category-select"
          :disabled="imageSaving || imageDeleting"
          @change="onImageCategoryChanged"
        >
          <ElOption
            v-for="category in categories"
            :key="category.uid"
            :label="category.categoryName ?? '未命名分类'"
            :value="category.uid ?? ''"
          />
        </ElSelect>
        <label class="management-label">标签</label>
        <TagSelect
          v-model:tag-list="imageSelectedTags"
          :select-disabled="imageSaving || imageDeleting"
          popper-class="image-tag-select-popper"
          @update:tag-list="onImageTagsChanged"
        />
        <label class="management-label">发布状态</label>
        <ElSegmented
          :model-value="imagePublishStatus"
          :options="imagePublishOptions"
          :disabled="imageSaving || imageDeleting"
          @change="onImagePublishStatusChanged"
        />
        <ElDatePicker
          v-model="imageScheduledAt"
          type="datetime"
          class="image-schedule-picker"
          popper-class="image-schedule-picker-popper"
          placeholder="预定发布时间"
          :disabled="imageSaving || imageDeleting || activeImageFile.publishStatus === FileStatus.Published"
          @change="onImageScheduledAtChanged"
        />
        <ElButton
          type="danger"
          :icon="Delete"
          :loading="imageDeleting"
          :disabled="imageSaving"
          @click="deleteImage"
        >删除文件</ElButton>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { notify, useLoadingTask } from '@aqlife/ui-shared'
import {
  ElTable,
  ElDatePicker,
  ElMessageBox,
  ElTableColumn,
  ElInput,
  ElSelect,
  ElOption,
  ElButton,
  ElSegmented
} from 'element-plus'
import { CategoryApi, CategoryQueryType, FileApi, FileScope, FileStatus, type CategoryDto, type FileDto, type TagDto } from '@/api'
import { apiConfiguration } from '@/services/api'
import { tokenStore } from '@aqlife/api-client'
import { onBeforeMount, onMounted, onBeforeUnmount, ref, computed, watch, type Component } from 'vue'
import { useFileStore } from '@/stores/useFileStore'
import { CopyDocument, Delete, Plus, Upload } from '@element-plus/icons-vue'
import MgsPageHeader from '@/components/ui/MgsPageHeader.vue'
import MgsPageContainer from '@/components/ui/MgsPageContainer.vue'
import MgsToolbar from '@/components/ui/MgsToolbar.vue'
import { useRouter, useRoute } from 'vue-router'
import FilePreviewCell from '@/components/FilePreviewCell.vue'
import TagsCell from '@/components/TagsCell.vue'
import FileSizeCell from './FileSizeCell.vue'
import PublishStatusCell from './PublishStatusCell.vue'
import TagSelect from '@/components/TagSelect.vue'
import { FileDeleteWorkflow, FileDraftWorkflow, FilePublishWorkflow, FileScheduledWorkflow, FileTagUpdateWorkflow } from '@/workflow'
import { publishStatusOptions, type TableFilterOption } from '@/types/TableFilterOption.ts'

// 组件核心
type FileTableColumn = {
  prop: keyof FileDto
  label: string,
  renderer?: Component,
  sortable?: boolean,
  width?: number | string,
  filter?: {
    options: TableFilterOption[]
    multiple?: boolean
  }
}

const segmentedMode = [
  { label: 'Markdown', value: 'md' },
  { label: 'Images', value: 'image' },
  { label: 'Videos', value: 'video' },
]
const route = useRoute()
const initialType = typeof route.query.type === 'string' ? route.query.type : 'md'
const selectMode = ref<string>(['md', 'image', 'video'].includes(initialType) ? initialType : 'md')
const previewImageUrl = ref('')
const previewVideoUrl = ref('')
let videoPreviewRequestVersion = 0
const activeImageFile = ref<FileDto | null>(null)
const imageSelectedTags = ref<TagDto[]>([])
const imageSelectedCategory = ref<string>('')
const imagePublishStatus = ref<FileStatus>(FileStatus.Draft)
const imageScheduledAt = ref<Date | null>(null)
const imageSaving = ref(false)
const imageDeleting = ref(false)
const { isLoading: isFileListLoading, run: withFileListLoading } = useLoadingTask('mgs:table:file-list')
let modeLoadVersion = 0
const tableColumns: FileTableColumn[] = [
  {
    prop: 'uid',
    label: 'ID & 预览',
    renderer: FilePreviewCell,
    width: '130',
  },
  {
    prop: 'fileName',
    label: '文件名',
    width: 200
  },
  {
    prop: 'category',
    label: '分类',
    width: 150,
  },
  {
    prop: 'tags',
    label: '标签',
    renderer: TagsCell,
    width: 350
  },
  {
    prop: 'publishStatus',
    label: '发布状态',
    renderer: PublishStatusCell,
    width: 120,
    sortable: true,
    filter: { options: publishStatusOptions, multiple: true }
  },
  {
    prop: 'fileSize',
    label: '文件大小',
    renderer: FileSizeCell,
    sortable: true,
    width: 120
  },
  {
    prop: 'uploadTime',
    label: '上传时间',
    width: 120,
    sortable: true
  },
  {
    prop: 'fileHash',
    label: '文件哈希',
  },
]

// 检索参数
const searchField = ref<keyof FileDto | null>(null)
const searchText = ref<string>('')
const searchTerm = ref<string>('')
const selectedTags = ref<TagDto[]>([])
const dateRange = ref<string[] | null>(null)

// ---组件属性
const fileApi = new FileApi(apiConfiguration)
const categoryApi = new CategoryApi(apiConfiguration)
const fileStore = useFileStore()
const categories = ref<CategoryDto[]>([])
const selectedCategory = ref('')
const router = useRouter()

const imagePublishOptions = computed(() =>
  publishStatusOptions.map(item => ({
    ...item,
    disabled:
      item.value === FileStatus.Scheduled &&
      activeImageFile.value?.publishStatus === FileStatus.Published,
  })),
)

const activeRow = (row: FileDto) => {
  // In image mode, clicking a row should not navigate to the Markdown editor.
  if (selectMode.value === 'image' || selectMode.value === 'video' || !row.uid) return
  router.push(`/file/${row.uid}`)
}

function parseImagePublishAt(value: FileDto['publishAt']): Date | null {
  if (!value) return null
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? null : date
}

function openImagePreview(uid: string) {
  const url = fileStore.previewUrl.get(uid)
  const file = fileStore.fileList.find(item => item.uid === uid)
  if (!url || !file) return

  activeImageFile.value = file
  previewImageUrl.value = url
  imageSelectedTags.value = file.tags ?? []
  imageSelectedCategory.value = file.category?.uid ?? ''
  imagePublishStatus.value = file.publishStatus ?? FileStatus.Draft
  imageScheduledAt.value = parseImagePublishAt(file.publishAt)
}

async function openVideoPreview(uid: string) {
  const file = fileStore.fileList.find(item => item.uid === uid)
  if (!file?.uid) return

  const requestVersion = ++videoPreviewRequestVersion

  try {
    await ElMessageBox.alert(
      '部分视频文件较大，首次加载、播放或拖动进度条时可能需要等待。加载速度会受到视频文件大小和当前网络速度影响，请耐心等待。',
      '视频加载提示',
      {
        confirmButtonText: '我知道了',
        type: 'info',
        autofocus: false,
      },
    )
  } catch {
    return
  }

  if (requestVersion !== videoPreviewRequestVersion) return

  const basePath = apiConfiguration.basePath.replace(/\/+$/, '')
  const token = tokenStore.get()
  previewImageUrl.value = ''
  previewVideoUrl.value = ''
  activeImageFile.value = file
  imageSelectedTags.value = file.tags ?? []
  imageSelectedCategory.value = file.category?.uid ?? ''
  imagePublishStatus.value = file.publishStatus ?? FileStatus.Draft
  imageScheduledAt.value = parseImagePublishAt(file.publishAt)

  try {
    const headers = new Headers()
    if (token) headers.set('Authorization', token.startsWith('Bearer ') ? token : `Bearer ${token}`)
    const accessResponse = await fetch(
      `${basePath}/api/File/access?uid=${encodeURIComponent(uid)}&scope=${encodeURIComponent(String(FileScope.Video))}`,
      { headers, credentials: 'include' },
    )

    if (requestVersion !== videoPreviewRequestVersion) return
    if (accessResponse.ok) {
      const access = await accessResponse.json() as { url?: string }
      if (!access.url) throw new Error('服务端未返回视频访问地址')
      previewVideoUrl.value = access.url
      return
    }

    if ([401, 403, 404].includes(accessResponse.status)) {
      notify.warning('该视频未发布或当前账号无权观看')
      activeImageFile.value = null
      return
    }

    // Compatibility fallback for local filesystem storage, which does not issue R2 URLs.
    const ticketResponse = await fetch(
      `${basePath}/api/File/video-preview-ticket?uid=${encodeURIComponent(uid)}`,
      { method: 'POST', headers, credentials: 'include' },
    )
    if (requestVersion !== videoPreviewRequestVersion) return
    if (!ticketResponse.ok) {
      notify.error(`视频预览凭证获取失败（HTTP ${ticketResponse.status}）`)
      activeImageFile.value = null
      return
    }

    const result = await ticketResponse.json() as { ticket?: string }
    if (!result.ticket) throw new Error('服务端未返回视频播放凭证')
    if (requestVersion !== videoPreviewRequestVersion) return

    const playbackUrl = new URL(`${basePath}/api/File/video-stream?UID=${encodeURIComponent(uid)}&ticket=${encodeURIComponent(result.ticket)}`, window.location.href)
    previewVideoUrl.value = playbackUrl.toString()
  } catch (error) {
    if (requestVersion === videoPreviewRequestVersion) {
      notify.error(error instanceof Error ? `视频预览请求失败：${error.message}` : '视频预览请求失败')
      activeImageFile.value = null
    }
  }
}

async function copyActiveFileUid() {
  const uid = activeImageFile.value?.uid
  if (!uid) return

  try {
    await navigator.clipboard.writeText(uid)
    notify.success('UUID 已复制')
  } catch {
    notify.error('复制失败，请检查浏览器剪贴板权限')
  }
}

function closeImagePreview() {
  videoPreviewRequestVersion++
  previewImageUrl.value = ''
  previewVideoUrl.value = ''
  activeImageFile.value = null
}

async function onImageCategoryChanged(value: string | undefined) {
  const current = activeImageFile.value
  if (!current?.uid || imageSaving.value) return

  const previousCategory = current.category?.uid ?? ''
  if ((value ?? '') === previousCategory) return

  const tagIds = (current.tags ?? [])
    .map(tag => tag.uid)
    .filter((uid): uid is string => !!uid && uid !== previousCategory)
  if (value) tagIds.push(value)

  try {
    imageSaving.value = true
    const uid = await fileApi.apiFileTagPatch({
      updateFileTagCommand: { uid: current.uid, tags: [...new Set(tagIds)] },
    })
    const latest = await fileApi.apiFileGet({ uID: uid })
    const updated = latest.items?.[0]
    if (!updated) throw new Error('文件分类更新失败')
    fileStore.upsertFile(updated)
    activeImageFile.value = updated
    imageSelectedCategory.value = updated.category?.uid ?? ''
    imageSelectedTags.value = updated.tags ?? []
    notify.success('文件分类已更新')
  } catch (error) {
    imageSelectedCategory.value = previousCategory
    notify.error(error instanceof Error ? error.message : '文件分类更新失败')
  } finally {
    imageSaving.value = false
  }
}

async function onImageTagsChanged(value: FileDto['tags']) {
  const current = activeImageFile.value
  if (!current?.uid || !value) return

  try {
    imageSaving.value = true
    const tagsWithCategory = current.category?.uid
      ? [...value, { uid: current.category.uid } as TagDto]
      : value
    const updated = await new FileTagUpdateWorkflow(current, tagsWithCategory, fileApi, fileStore).run()
    activeImageFile.value = updated
    imageSelectedTags.value = updated.tags ?? []
    notify.success('文件标签已更新')
  } catch (error) {
    imageSelectedTags.value = current.tags ?? []
    notify.error(error instanceof Error ? error.message : '文件标签更新失败')
  } finally {
    imageSaving.value = false
  }
}

async function onImagePublishStatusChanged(value: FileStatus) {
  const current = activeImageFile.value
  if (!current?.uid || current.publishStatus === value) return

  try {
    imageSaving.value = true
    let updated: FileDto

    switch (value) {
      case FileStatus.Draft:
        updated = await new FileDraftWorkflow(current, fileApi, fileStore).run()
        break
      case FileStatus.Published:
        updated = await new FilePublishWorkflow(current, fileApi, fileStore).run()
        break
      case FileStatus.Scheduled:
        if (current.publishStatus === FileStatus.Published) {
          throw new Error('禁止从已发布状态修改为预定发布状态')
        }
        if (!current.publishAt) {
          notify.warning('请先设置预定发布时间')
          return
        }
        updated = await new FileScheduledWorkflow(current, fileApi, fileStore).run()
        break
      default:
        return
    }

    activeImageFile.value = updated
    imagePublishStatus.value = updated.publishStatus ?? FileStatus.Draft
    imageScheduledAt.value = parseImagePublishAt(updated.publishAt)
    notify.success('文件发布状态已更新')
  } catch (error) {
    imagePublishStatus.value = current.publishStatus ?? FileStatus.Draft
    notify.error(error instanceof Error ? error.message : '图片发布状态更新失败')
  } finally {
    imageSaving.value = false
  }
}

async function onImageScheduledAtChanged(value: Date | null) {
  const current = activeImageFile.value
  if (!current?.uid || !value) return

  const previousPublishAt = current.publishAt
  current.publishAt = value.toISOString()
  imageScheduledAt.value = value

  if (current.publishStatus === FileStatus.Draft) {
    fileStore.upsertFile(current)
    notify.success('预定发布时间已设置')
    return
  }

  try {
    imageSaving.value = true
    const updated = await new FileScheduledWorkflow(current, fileApi, fileStore).run()
    activeImageFile.value = updated
    imagePublishStatus.value = updated.publishStatus ?? FileStatus.Draft
    imageScheduledAt.value = parseImagePublishAt(updated.publishAt)
    notify.success('预定发布时间已更新')
  } catch (error) {
    current.publishAt = previousPublishAt
    imageScheduledAt.value = parseImagePublishAt(previousPublishAt)
    notify.error(error instanceof Error ? error.message : '设置预定发布时间失败')
  } finally {
    imageSaving.value = false
  }
}

async function deleteImage() {
  const current = activeImageFile.value
  if (!current?.uid || imageDeleting.value) return

  // 先关闭预览遮罩，再显示确认框，避免确认框被预览层遮挡。
  closeImagePreview()

  try {
    await ElMessageBox.confirm(
      `确定删除文件「${current.fileName || '未命名文件'}」吗？删除后将无法恢复。`,
      '删除文件',
      {
        confirmButtonText: '删除',
        cancelButtonText: '取消',
        type: 'warning',
      },
    )

    imageDeleting.value = true
    await new FileDeleteWorkflow(current, fileApi, fileStore).run()
    notify.success('文件已删除')
  } catch (error) {
    if (error === 'cancel' || error === 'close') return
    notify.error(error instanceof Error ? error.message : '删除文件失败')
  } finally {
    imageDeleting.value = false
  }
}



const searchFieldOptions = computed(() =>
  tableColumns.slice(0, 2).map(column => ({
    label: column.label,
    value: column.prop,
  })),
)

const filterDisabled = computed(() => !fileStore.fileList || fileStore.fileList.length === 0)

const tagOptions = computed<TagDto[]>(() => {
  const map = new Map<string, TagDto>()
  fileStore.fileList?.forEach((item: FileDto) => {
    item.tags?.forEach((tag: TagDto) => {
      if (!tag) return
      const key = tag.uid ?? tag.name ?? JSON.stringify(tag)
      if (!map.has(key)) {
        map.set(key, tag)
      }
    })
  })
  return Array.from(map.values())
})

function normalizeDateValue(value: string | Date | undefined | null) {
  if (!value) return ''
  if (typeof value === 'string') {
    return value.trim().slice(0, 10)
  }
  return value.toISOString().slice(0, 10)
}

function normalizeUploadTime(value: string | null | undefined) {
  if (!value) return ''
  return value.trim().slice(0, 10)
}

function onSearchEnter() {
  if (filterDisabled.value || !searchField.value) return
  searchTerm.value = searchText.value.trim()
}

function matchesSearch(row: FileDto) {
  if (!searchField.value || !searchTerm.value) return true
  const rawValue = (row as any)[searchField.value]
  const textValue = rawValue == null ? '' : String(rawValue)
  return textValue.toLowerCase().includes(searchTerm.value.toLowerCase())
}

function matchesCategory(row: FileDto) {
  return !selectedCategory.value || row.category?.uid === selectedCategory.value
}

function matchesTags(row: FileDto) {
  if (!selectedTags.value.length) return true
  const rowTags = row.tags ?? []
  return selectedTags.value.every(selected =>
    rowTags.some((tag: TagDto) => tag?.uid && selected.uid && tag.uid === selected.uid),
  )
}

function matchesDate(row: FileDto) {
  if (!dateRange.value || dateRange.value.length !== 2) return true
  const [start, end] = dateRange.value
  if (!start || !end) return true
  const startDate = normalizeDateValue(start)
  const endDate = normalizeDateValue(end)
  if (!startDate || !endDate) return true
  const uploadDate = normalizeUploadTime(row.uploadTime)
  if (!uploadDate) return false
  return uploadDate >= startDate && uploadDate <= endDate
}

const filteredFileList = computed(() =>
  fileStore.fileList?.filter((item: FileDto) =>
    matchesSearch(item) && matchesCategory(item) && matchesTags(item) && matchesDate(item),
  ) ?? [],
)

const tableData = computed(() => (filterDisabled.value ? [] : filteredFileList.value))


async function loadCategoriesForMode() {
  try {
    const result = await categoryApi.apiCategoryGet({ searchType: CategoryQueryType.File })
    categories.value = result.items ?? []
  } catch (error) {
    categories.value = []
    notify.error(error instanceof Error ? error.message : '分类列表加载失败')
  }
}

async function loadFilesForMode() {
  const version = ++modeLoadVersion
  await loadCategoriesForMode()
  const scope = selectMode.value === 'image'
    ? FileScope.Image
    : selectMode.value === 'video'
      ? FileScope.Video
      : FileScope.Blog

  fileStore.clearCache()

  try {
    await withFileListLoading(() => fileStore.fetchAllFiles(fileApi, scope))
    const previewUid = typeof route.query.preview === 'string' ? route.query.preview : ''
    if (previewUid && version === modeLoadVersion) {
      const target = fileStore.fileList.find(item => item.uid === previewUid)
      if (target) {
        if (selectMode.value === 'image') openImagePreview(previewUid)
        else if (selectMode.value === 'video') await openVideoPreview(previewUid)
      } else {
        notify.warning('未找到要预览的文件，可能已被删除或不属于当前文件分类')
      }
    }
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '文件列表加载失败')
  }
}

function handlePreviewKeydown(event: KeyboardEvent) {
  if (event.key !== 'Escape' || (!previewImageUrl.value && !previewVideoUrl.value)) return
  closeImagePreview()
}

onMounted(() => {
  window.addEventListener('keydown', handlePreviewKeydown)
  window.addEventListener('keydown', handleCreateShortcut)
})

onBeforeUnmount(() => {
  window.removeEventListener('keydown', handlePreviewKeydown)
  window.removeEventListener('keydown', handleCreateShortcut)
})

onBeforeMount(loadFilesForMode)

watch(selectMode, async () => {
  searchText.value = ''
  searchTerm.value = ''
  selectedCategory.value = ''
  selectedTags.value = []
  dateRange.value = null
  await loadFilesForMode()
})

function handleUploadFile() {
  router.push(selectMode.value === 'video' ? '/file/upload?type=video' : '/file/upload')
}
function handleAddFile() {
  router.push('/file/new')
}

function handleCreateShortcut(event: KeyboardEvent) {
  if (!event.ctrlKey || event.shiftKey || event.altKey || event.key.toLowerCase() !== 'n') return
  event.preventDefault()
  handleAddFile()
}

</script>

<style lang="css" scoped>
.dataview {
  height: 100%;
  min-height: 0;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

 .table-container { flex:1; min-height:0; display:flex; flex-direction:column; }

.data-table {
  width: 100%;
  flex: 1;
  min-height: 0;
}

.toolbar-control {
  max-width: 260px;
}

.image-preview-mask {
  position: fixed;
  inset: 0;
  z-index: 3000;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 32px;
  background: rgb(0 0 0 / 78%);
  cursor: zoom-out;
}

.image-preview-content,
.video-preview-content {
  display: block;
  max-width: min(70vw, 1100px);
  max-height: 88vh;
  object-fit: contain;
  box-shadow: 0 8px 32px rgb(0 0 0 / 35%);
}

.video-preview-content {
  width: min(70vw, 1100px);
  background: #000;
  cursor: default;
}

:global(.image-tag-select-popper) {
  z-index: 4001 !important;
}

:global(.image-schedule-picker-popper) {
  z-index: 4100 !important;
}

.image-management-panel {
  position: fixed;
  top: 24px;
  right: 24px;
  bottom: 24px;
  display: flex;
  flex-direction: column;
  gap: 12px;
  width: min(340px, calc(100vw - 48px));
  padding: 20px;
  overflow-y: auto;
  color: var(--el-text-color-primary);
  background: var(--el-bg-color);
  border-radius: 12px;
  box-shadow: 0 8px 32px rgb(0 0 0 / 30%);
  cursor: default;
}

.image-management-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.image-management-heading strong {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.image-uid-row {
  display: flex;
  align-items: center;
  gap: 8px;
}

.image-uid-row :deep(.el-input) {
  min-width: 0;
}

.management-label {
  font-size: 13px;
  color: var(--el-text-color-secondary);
}

.image-category-select {
  width: 100%;
  margin-bottom: 10px;
}

.image-schedule-picker {
  width: 100%;
}

@media (max-width: 700px) {
  .image-preview-mask {
    align-items: flex-start;
    padding: 16px;
    overflow-y: auto;
  }

  .image-preview-content,
  .video-preview-content {
    width: 100%;
    max-width: 100%;
    max-height: 45vh;
    margin-top: 8px;
  }

  .image-management-panel {
    position: fixed;
    top: auto;
    right: 16px;
    bottom: 16px;
    left: 16px;
    width: auto;
    max-height: 48vh;
  }
}
</style>
