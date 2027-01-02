<script setup lang="ts">
import { computed, onBeforeMount, ref } from 'vue'
import {
  ElAlert, ElButton, ElCard, ElCheckbox, ElEmpty, ElImage, ElMessage, ElMessageBox,
  ElTable, ElTableColumn, ElTabs, ElTabPane, ElTag,
} from 'element-plus'
import {
  Refresh, Search, FolderOpened, Document, Picture, VideoCamera, Delete,
} from '@element-plus/icons-vue'
import {
  MaintenanceApi,
  type DeleteOrphanObjectItemResult,
  type DeleteUnreferencedFileItemResult,
  type BlogMediaReferenceDto,
  type BlogMediaScanReportDto,
  type StorageOrphanObjectDto,
  type StorageOrphanReportDto,
  type UnreferencedFileDto,
  type UnreferencedFileReportDto,
} from '@/api'
import { apiConfiguration } from '@/services/api'
import MgsPageHeader from '@/components/ui/MgsPageHeader.vue'
import MgsPageContainer from '@/components/ui/MgsPageContainer.vue'

const api = new MaintenanceApi(apiConfiguration)
const storageReport = ref<StorageOrphanReportDto | null>(null)
const mediaReport = ref<BlogMediaScanReportDto | null>(null)
const unreferencedReport = ref<UnreferencedFileReportDto | null>(null)
const selectedOrphans = ref<StorageOrphanObjectDto[]>([])
const orphanDeleteResults = ref<DeleteOrphanObjectItemResult[]>([])
const selectedFiles = ref<UnreferencedFileDto[]>([])
const deleteResults = ref<DeleteUnreferencedFileItemResult[]>([])
const activeRightTab = ref('media')
const storageLoading = ref(false)
const mediaLoading = ref(false)
const cleanupLoading = ref(false)
const deleteLoading = ref(false)
const hasStorageLoaded = ref(false)
const hasCleanupLoaded = ref(false)

const orphanObjects = computed(() => storageReport.value?.orphans ?? [])
const mediaReferences = computed(() => mediaReport.value?.references ?? [])
const mediaErrors = computed(() => mediaReport.value?.errors ?? [])
const unreferencedFiles = computed(() => (unreferencedReport.value?.files ?? []).filter(file => !isMarkdownFile(file)))
const selectedOrphanCount = computed(() => selectedOrphans.value.length)
const selectedCount = computed(() => selectedFiles.value.length)
const allSelected = computed(() => unreferencedFiles.value.length > 0 && selectedCount.value === unreferencedFiles.value.length)

function formatDate(value?: Date | string | null) {
  if (!value) return '—'
  const date = value instanceof Date ? value : new Date(value)
  return Number.isNaN(date.getTime()) ? '—' : date.toLocaleString()
}

function formatSize(size?: number | null) {
  if (size == null || !Number.isFinite(size)) return '—'
  if (size < 1024) return `${size} B`
  if (size < 1024 ** 2) return `${(size / 1024).toFixed(1)} KB`
  if (size < 1024 ** 3) return `${(size / 1024 ** 2).toFixed(1)} MB`
  return `${(size / 1024 ** 3).toFixed(2)} GB`
}

function referenceLabel(item: BlogMediaReferenceDto) {
  return item.blogTitle?.trim() || item.blogUid || '未命名博文'
}

function isImageType(value?: string | null) {
  return /^(image|图片)/i.test(value ?? '')
}

function isVideoType(value?: string | null) {
  return /^(video|视频)/i.test(value ?? '')
}

function isMarkdownFile(file: UnreferencedFileDto) {
  const name = `${file.fileName ?? ''}${file.extension ?? ''}`
  return /\.(md|markdown)$/i.test(name)
}

function isImageFile(file: UnreferencedFileDto) {
  return /\.(avif|bmp|gif|jpe?g|png|svg|tiff?|webp|ico)$/i.test(`${file.fileName ?? ''}${file.extension ?? ''}`)
}

function isImageObject(item: StorageOrphanObjectDto) {
  return /\.(avif|bmp|gif|jpe?g|png|svg|tiff?|webp|ico)$/i.test(item.key ?? '')
}

function fileIcon(extension?: string | null) {
  if (/\.(mp4|mov|webm|mkv|avi)$/i.test(extension ?? '')) return VideoCamera
  if (/\.(avif|bmp|gif|jpe?g|png|svg|tiff?|webp|ico)$/i.test(extension ?? '')) return Picture
  return Document
}

async function loadStorageOrphans() {
  storageLoading.value = true
  try {
    storageReport.value = await api.apiMaintenanceStorageOrphansGet()
    selectedOrphans.value = []
    hasStorageLoaded.value = true
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '存储孤立文件扫描失败')
  } finally {
    storageLoading.value = false
  }
}

async function scanBlogMedia() {
  mediaLoading.value = true
  try {
    mediaReport.value = await api.apiMaintenanceBlogsMediaScanPost()
    ElMessage.success('博文媒体引用扫描完成')
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '博文媒体扫描失败')
  } finally {
    mediaLoading.value = false
  }
}

async function loadUnreferencedFiles() {
  cleanupLoading.value = true
  try {
    unreferencedReport.value = await api.apiMaintenanceStorageUnreferencedFilesGet()
    hasCleanupLoaded.value = true
    selectedFiles.value = []
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '未引用文件扫描失败')
  } finally {
    cleanupLoading.value = false
  }
}

function onOrphanSelectionChange(rows: StorageOrphanObjectDto[]) {
  if (rows.length > 100) {
    const table = orphanTableRef.value
    const overflow = rows.slice(100)
    overflow.forEach(row => table?.toggleRowSelection(row, false))
    ElMessage.warning('单次最多选择 100 个对象，请分批删除。')
    selectedOrphans.value = rows.slice(0, 100)
    return
  }
  selectedOrphans.value = rows
}

function canSelectOrphan(row: StorageOrphanObjectDto) {
  return selectedOrphans.value.length < 100 || selectedOrphans.value.some(item => item.key === row.key)
}

type TableSelectionRef<T> = {
  toggleRowSelection: (row: T, selected?: boolean) => void
  clearSelection: () => void
}

const orphanTableRef = ref<TableSelectionRef<StorageOrphanObjectDto>>()

function onSelectionChange(rows: UnreferencedFileDto[]) {
  selectedFiles.value = rows
}

function toggleSelectAll(checked: boolean | string | number) {
  const table = unreferencedTableRef.value
  if (!table) return
  table.clearSelection()
  if (Boolean(checked)) {
    if (unreferencedFiles.value.length > 100) {
      ElMessage.warning('单次最多选择 100 个文件，请分批清理。')
    }
    unreferencedFiles.value.slice(0, 100).forEach(file => table.toggleRowSelection(file, true))
  }
}

const unreferencedTableRef = ref<TableSelectionRef<UnreferencedFileDto>>()

async function deleteSelectedOrphans() {
  const keys = [...new Set(selectedOrphans.value.map(item => item.key).filter((key): key is string => !!key))]
  if (!keys.length) return
  if (keys.length > 100) {
    ElMessage.warning('单次最多删除 100 个对象，请分批操作。')
    return
  }

  try {
    await ElMessageBox.confirm(
      `即将请求删除 ${keys.length} 个存储对象。后端会再次检查对象是否仍未登记到数据库；如果发现数据库记录或对象已不存在，该对象将不会被删除。此操作不可撤销，是否继续？`,
      '确认删除孤立对象',
      { type: 'warning', confirmButtonText: '确认删除', cancelButtonText: '取消', distinguishCancelAndClose: true },
    )
  } catch {
    return
  }

  deleteLoading.value = true
  try {
    const result = await api.apiMaintenanceStorageOrphansDeletePost({
      deleteOrphanObjectsRequest: { keys },
    })
    orphanDeleteResults.value = result.results ?? []
    const deleted = result.deletedCount ?? 0
    const failed = orphanDeleteResults.value.filter(item => !item.deleted)
    if (failed.length) ElMessage.warning(`已删除 ${deleted} 个，${failed.length} 个未删除；请查看结果明细。`)
    else ElMessage.success(`成功删除 ${deleted} 个存储对象。`)
    await loadStorageOrphans()
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '孤立对象批量删除失败')
  } finally {
    deleteLoading.value = false
  }
}

async function handleTabChange(name: string | number) {
  if (name === 'cleanup' && !hasCleanupLoaded.value) {
    await loadUnreferencedFiles()
  }
}

async function deleteSelectedFiles() {
  const fileUids = [...new Set(selectedFiles.value.map(file => file.uid).filter((uid): uid is string => !!uid))]
  if (!fileUids.length) return
  if (fileUids.length > 100) {
    ElMessage.warning('单次最多删除 100 个文件，请分批操作。')
    return
  }

  try {
    await ElMessageBox.confirm(
      `即将请求删除 ${fileUids.length} 个文件。后端会再次检查每个文件是否同时未被博文和收藏引用；如果发现任何引用或校验失败，该文件将不会被删除。此操作不可撤销，是否继续？`,
      '确认清理未引用文件',
      {
        type: 'warning',
        confirmButtonText: '确认删除',
        cancelButtonText: '取消',
        distinguishCancelAndClose: true,
      },
    )
  } catch {
    return
  }

  deleteLoading.value = true
  try {
    const result = await api.apiMaintenanceStorageUnreferencedFilesDeletePost({
      deleteUnreferencedFilesRequest: { fileUids },
    })
    const deleted = result.deletedCount ?? 0
    deleteResults.value = result.results ?? []
    const failed = (result.results ?? []).filter(item => !item.deleted)
    if (failed.length) {
      ElMessage.warning(`已删除 ${deleted} 个，${failed.length} 个未删除；请查看结果明细。`)
    } else {
      ElMessage.success(`成功删除 ${deleted} 个文件。`)
    }
    await loadUnreferencedFiles()
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '批量删除失败')
  } finally {
    deleteLoading.value = false
  }
}

onBeforeMount(loadStorageOrphans)
</script>

<template>
  <div class="maintenance-view">
    <MgsPageHeader
      title="运维工具"
      description="检查对象存储孤立对象、博文媒体引用，并安全清理同时未被博文和收藏引用的文件。所有清理操作均由后端再次校验。"
    >
      <template #actions>
        <ElButton :icon="Refresh" :loading="storageLoading" @click="loadStorageOrphans">刷新存储扫描</ElButton>
      </template>
    </MgsPageHeader>

    <MgsPageContainer class="maintenance-content">
      <div class="tool-grid">
        <ElCard shadow="never" class="tool-card">
          <template #header>
            <div class="card-heading">
              <div class="heading-icon"><ElIcon><FolderOpened /></ElIcon></div>
              <div>
                <h2>存储孤立文件检查</h2>
                <p>对比对象存储与数据库文件记录，找出未登记的对象。</p>
              </div>
            </div>
          </template>

          <div v-if="storageReport" class="metric-grid">
            <div class="metric">
              <span>存储对象</span>
              <strong>{{ storageReport.storageObjectCount ?? 0 }}</strong>
            </div>
            <div class="metric">
              <span>数据库文件</span>
              <strong>{{ storageReport.databaseFileCount ?? 0 }}</strong>
            </div>
            <div class="metric" :class="{ 'metric-warning': (storageReport.orphanCount ?? 0) > 0 }">
              <span>孤立对象</span>
              <strong>{{ storageReport.orphanCount ?? 0 }}</strong>
            </div>
          </div>
          <ElEmpty v-else-if="!storageLoading && hasStorageLoaded" description="没有获得扫描报告" :image-size="64" />
          <div v-else-if="!storageLoading" class="empty-hint">正在等待首次扫描。</div>

          <div v-if="storageReport" class="report-meta">扫描时间：{{ formatDate(storageReport.scannedAt) }}</div>
          <ElAlert
            v-if="(storageReport?.orphanCount ?? 0) > 0"
            class="notice"
            type="warning"
            :closable="false"
            show-icon
            title="发现未登记对象。请核对上传时间和资源内容后再决定是否清理。"
          />
          <ElAlert
            v-else-if="storageReport"
            class="notice"
            type="success"
            :closable="false"
            show-icon
            title="未发现孤立对象。"
          />

          <div v-if="orphanObjects.length" class="cleanup-toolbar orphan-toolbar">
            <div class="selection-tools">
              <span>已选择 {{ selectedOrphanCount }} / {{ orphanObjects.length }} 项（单次最多 100 项）</span>
            </div>
            <div class="toolbar-actions">
              <ElButton type="danger" :icon="Delete" :disabled="selectedOrphanCount === 0" :loading="deleteLoading" @click="deleteSelectedOrphans">删除所选</ElButton>
            </div>
          </div>
          <ElTable
            v-if="orphanObjects.length"
            ref="orphanTableRef"
            :data="orphanObjects"
            v-loading="storageLoading"
            row-key="key"
            class="report-table"
            max-height="620"
            @selection-change="onOrphanSelectionChange"
          >
            <ElTableColumn type="selection" width="46" :selectable="canSelectOrphan" />
            <ElTableColumn label="预览" width="92" align="center">
              <template #default="{ row }: { row: StorageOrphanObjectDto }">
                <ElImage
                  v-if="row.previewUrl && isImageObject(row)"
                  :src="row.previewUrl"
                  :preview-src-list="[row.previewUrl]"
                  fit="cover"
                  class="file-thumb"
                />
                <div v-else class="file-placeholder">
                  <ElIcon><component :is="fileIcon(row.key)" /></ElIcon>
                </div>
              </template>
            </ElTableColumn>
            <ElTableColumn prop="key" label="对象 Key" min-width="220" show-overflow-tooltip />
            <ElTableColumn label="大小" width="100" align="right">
              <template #default="{ row }: { row: StorageOrphanObjectDto }">{{ formatSize(row.size) }}</template>
            </ElTableColumn>
            <ElTableColumn label="最后修改" min-width="160">
              <template #default="{ row }: { row: StorageOrphanObjectDto }">{{ formatDate(row.lastModified) }}</template>
            </ElTableColumn>
            <ElTableColumn label="状态" width="100">
              <template #default="{ row }: { row: StorageOrphanObjectDto }">
                <ElTag :type="row.isRecentUpload ? 'warning' : 'danger'">
                  {{ row.isRecentUpload ? '近期上传' : '待核查' }}
                </ElTag>
              </template>
            </ElTableColumn>
          </ElTable>
          <ElEmpty v-else-if="storageReport && !storageLoading" description="没有孤立对象" :image-size="64" />

          <div v-if="orphanDeleteResults.length" class="scan-errors delete-results">
            <strong>最近一次删除结果</strong>
            <div v-for="(item, index) in orphanDeleteResults" :key="`${item.key}-${index}`" class="delete-result-item">
              <ElTag size="small" :type="item.deleted ? 'success' : 'danger'">{{ item.deleted ? '已删除' : '未删除' }}</ElTag>
              <span class="result-uid">{{ item.key }}</span>
              <span v-if="item.error" class="scan-error-item">{{ item.error }}</span>
            </div>
          </div>

          <template #footer>
            <div class="card-footer">
              <span>删除前会由后端再次确认对象未登记到数据库。</span>
              <ElButton type="primary" :icon="Refresh" :loading="storageLoading" @click="loadStorageOrphans">执行检查</ElButton>
            </div>
          </template>
        </ElCard>

        <ElCard shadow="never" class="tool-card">
          <template #header>
            <div class="card-heading">
              <div class="heading-icon"><ElIcon><Document /></ElIcon></div>
              <div>
                <h2>媒体资源工作台</h2>
                <p>查看博文媒体引用，或筛选同时未被博文与收藏引用的文件并安全清理。</p>
              </div>
            </div>
          </template>

          <ElTabs v-model="activeRightTab" @tab-change="handleTabChange">
            <ElTabPane label="博文媒体引用" name="media">
              <div v-if="mediaReport" class="metric-grid">
                <div class="metric">
                  <span>扫描博文</span>
                  <strong>{{ mediaReport.blogCount ?? 0 }}</strong>
                </div>
                <div class="metric">
                  <span>媒体引用</span>
                  <strong>{{ mediaReport.referenceCount ?? 0 }}</strong>
                </div>
                <div class="metric" :class="{ 'metric-warning': mediaErrors.length > 0 }">
                  <span>扫描错误</span>
                  <strong>{{ mediaErrors.length }}</strong>
                </div>
              </div>
              <div v-else class="empty-hint">点击下方按钮手动启动扫描。草稿也会纳入扫描范围。</div>

              <div v-if="mediaReport" class="report-meta">扫描时间：{{ formatDate(mediaReport.scannedAt) }}</div>
              <ElAlert
                v-if="mediaErrors.length"
                class="notice"
                type="warning"
                :closable="false"
                show-icon
                :title="`有 ${mediaErrors.length} 篇博文扫描失败，请检查下方错误详情。`"
              />

              <div v-if="mediaReferences.length" class="media-reference-list" v-loading="mediaLoading">
                <div v-for="(item, index) in mediaReferences" :key="`${item.blogUid}-${item.sourceUrl}-${index}`" class="media-reference">
                  <div class="media-preview">
                    <ElImage
                      v-if="isImageType(item.mediaType) && item.previewUrl"
                      :src="item.previewUrl"
                      :preview-src-list="[item.previewUrl]"
                      fit="cover"
                      class="file-thumb"
                    />
                    <div v-else class="file-placeholder">
                      <ElIcon><component :is="isVideoType(item.mediaType) ? VideoCamera : isImageType(item.mediaType) ? Picture : Document" /></ElIcon>
                    </div>
                  </div>
                  <div class="media-info">
                    <div class="media-title">{{ referenceLabel(item) }}</div>
                    <div class="media-url" :title="item.sourceUrl ?? ''">{{ item.sourceUrl || '无引用地址' }}</div>
                    <div class="media-meta">
                      <ElTag size="small" effect="plain">{{ item.mediaType || '未知类型' }}</ElTag>
                      <ElTag size="small" :type="item.isRegisteredFile ? 'success' : 'danger'">
                        {{ item.isRegisteredFile ? '已登记' : '未登记 / 缺失' }}
                      </ElTag>
                      <span v-if="item.fileUid" class="uid-text">UID: {{ item.fileUid }}</span>
                    </div>
                  </div>
                </div>
              </div>
              <ElEmpty v-else-if="mediaReport && !mediaLoading" description="没有发现媒体引用" :image-size="64" />

              <ElTable
                v-if="mediaErrors.length"
                :data="mediaErrors"
                v-loading="mediaLoading"
                class="report-table error-table"
                max-height="180"
              >
                <ElTableColumn prop="blogTitle" label="博文" min-width="140" />
                <ElTableColumn prop="message" label="错误信息" min-width="200" show-overflow-tooltip />
              </ElTable>

              <div class="tab-actions">
                <span>扫描包含草稿，不会改写博文内容。</span>
                <ElButton type="primary" :icon="Search" :loading="mediaLoading" @click="scanBlogMedia">开始扫描</ElButton>
              </div>
            </ElTabPane>

            <ElTabPane label="未引用文件清理" name="cleanup">
              <div class="cleanup-summary" v-if="unreferencedReport">
                <div class="metric-grid">
                  <div class="metric">
                    <span>可清理文件</span>
                    <strong>{{ unreferencedFiles.length }}</strong>
                  </div>
                  <div class="metric">
                    <span>博文引用排除</span>
                    <strong>{{ unreferencedReport.excludedByBlogReferenceCount ?? 0 }}</strong>
                  </div>
                  <div class="metric">
                    <span>收藏引用排除</span>
                    <strong>{{ unreferencedReport.excludedByFavoriteReferenceCount ?? 0 }}</strong>
                  </div>
                </div>
                <div class="report-meta">扫描时间：{{ formatDate(unreferencedReport.scannedAt) }} · 扫描博文：{{ unreferencedReport.blogCount ?? 0 }}</div>
              </div>

              <ElAlert
                class="notice"
                type="warning"
                :closable="false"
                show-icon
                title="这里只列出同时未被博文和收藏引用的文件。删除时后端会再次检查引用关系，任何仍被引用的文件都会拒绝删除。"
              />
              <ElAlert
                v-if="(unreferencedReport?.errors?.length ?? 0) > 0"
                class="notice"
                type="error"
                :closable="false"
                show-icon
                :title="`扫描发现 ${unreferencedReport?.errors?.length ?? 0} 个错误；后端会采取安全策略，不提供不完整扫描的清理候选。`"
              />

              <div class="cleanup-toolbar">
                <div class="selection-tools">
                  <ElCheckbox :model-value="allSelected" :indeterminate="selectedCount > 0 && !allSelected" :disabled="!unreferencedFiles.length" @change="toggleSelectAll">
                    全选
                  </ElCheckbox>
                  <span>已选择 {{ selectedCount }} / {{ unreferencedFiles.length }} 项（单次最多 100 项）</span>
                </div>
                <div class="toolbar-actions">
                  <ElButton :icon="Refresh" :loading="cleanupLoading" @click="loadUnreferencedFiles">重新扫描</ElButton>
                  <ElButton type="danger" :icon="Delete" :disabled="selectedCount === 0" :loading="deleteLoading" @click="deleteSelectedFiles">
                    删除所选
                  </ElButton>
                </div>
              </div>

              <ElTable
                ref="unreferencedTableRef"
                :data="unreferencedFiles"
                v-loading="cleanupLoading || deleteLoading"
                row-key="uid"
                class="report-table cleanup-table"
                max-height="480"
                @selection-change="onSelectionChange"
              >
                <ElTableColumn type="selection" width="46" :selectable="() => !deleteLoading" />
                <ElTableColumn label="文件" min-width="230">
                  <template #default="{ row }: { row: UnreferencedFileDto }">
                    <div class="cleanup-file-cell">
                      <ElImage
                        v-if="row.previewUrl && isImageFile(row)"
                        :src="row.previewUrl"
                        :preview-src-list="[row.previewUrl]"
                        fit="cover"
                        class="file-thumb"
                      />
                      <div v-else class="file-placeholder small-placeholder">
                        <ElIcon><component :is="fileIcon(row.fileName || row.extension)" /></ElIcon>
                      </div>
                      <div class="cleanup-file-name">
                        <strong>{{ row.fileName || '未命名文件' }}</strong>
                        <small>{{ row.extension || '未知类型' }} · {{ row.uid }}</small>
                      </div>
                    </div>
                  </template>
                </ElTableColumn>
                <ElTableColumn label="大小" width="95" align="right">
                  <template #default="{ row }: { row: UnreferencedFileDto }">{{ formatSize(row.size) }}</template>
                </ElTableColumn>
                <ElTableColumn label="上传时间" min-width="155">
                  <template #default="{ row }: { row: UnreferencedFileDto }">{{ formatDate(row.uploadTime) }}</template>
                </ElTableColumn>
              </ElTable>
              <ElEmpty v-if="hasCleanupLoaded && !cleanupLoading && !unreferencedFiles.length" description="没有发现可清理文件" :image-size="64" />

              <div v-if="unreferencedReport?.errors?.length" class="scan-errors">
                <strong>扫描错误详情</strong>
                <div v-for="(error, index) in unreferencedReport.errors" :key="index" class="scan-error-item">
                  {{ error.blogTitle || '未知博文' }}：{{ error.message || '未知错误' }}
                </div>
              </div>

              <div v-if="deleteResults.length" class="scan-errors delete-results">
                <strong>最近一次删除结果</strong>
                <div v-for="item in deleteResults" :key="item.fileUid" class="delete-result-item">
                  <ElTag size="small" :type="item.deleted ? 'success' : 'danger'">{{ item.deleted ? '已删除' : '未删除' }}</ElTag>
                  <span class="result-uid">{{ item.fileUid }}</span>
                  <span v-if="item.error" class="scan-error-item">{{ item.error }}</span>
                </div>
              </div>
            </ElTabPane>
          </ElTabs>
        </ElCard>
      </div>
    </MgsPageContainer>
  </div>
</template>

<style scoped>
.maintenance-content { min-height: 0; }
.tool-grid { display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:16px;align-items:stretch; }
.tool-card { min-width:0;border-color:var(--mgs-border);border-radius:12px; }
.card-heading { display:flex;align-items:center;gap:12px; }
.heading-icon { width:38px;height:38px;display:grid;place-items:center;flex:none;border-radius:10px;background:var(--mgs-accent-soft);color:var(--mgs-accent);font-size:19px; }
.card-heading h2 { margin:0;color:var(--mgs-text);font-size:15px;font-weight:650; }
.card-heading p { margin:5px 0 0;color:var(--mgs-muted);font-size:12px;line-height:1.5; }
.metric-grid { display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px;margin:4px 0 14px; }
.metric { min-width:0;padding:12px;border:1px solid var(--mgs-border);border-radius:9px;background:var(--mgs-surface-soft); }
.metric span { display:block;color:var(--mgs-muted);font-size:11px; }
.metric strong { display:block;margin-top:5px;color:var(--mgs-text);font-size:23px;font-variant-numeric:tabular-nums; }
.metric-warning strong { color:var(--el-color-warning); }
.empty-hint { padding:24px 12px;color:var(--mgs-muted);font-size:13px;text-align:center; }
.report-meta { margin:0 0 12px;color:var(--mgs-muted);font-size:11px; }
.notice { margin:10px 0 14px; }
.report-table { width:100%;margin-top:12px; }
.error-table { margin-top:14px; }
.file-thumb,.file-placeholder { width:64px;height:52px;border-radius:7px;overflow:hidden; }
.file-thumb :deep(.el-image__inner) { width:100%;height:100%; }
.file-placeholder { display:grid;place-items:center;background:var(--mgs-surface-soft);border:1px solid var(--mgs-border);color:var(--mgs-muted);font-size:22px; }
.small-placeholder { width:54px;height:46px;flex:none; }
.media-reference-list { display:flex;flex-direction:column;gap:9px;max-height:590px;overflow:auto;padding-right:3px; }
.media-reference { display:flex;align-items:center;gap:12px;min-width:0;padding:10px;border:1px solid var(--mgs-border);border-radius:9px;background:var(--mgs-surface); }
.media-preview { flex:none; }
.media-info { min-width:0;flex:1; }
.media-title { color:var(--mgs-text);font-size:13px;font-weight:650; }
.media-url { margin-top:4px;color:var(--mgs-muted);font-size:11px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap; }
.media-meta { display:flex;align-items:center;gap:7px;flex-wrap:wrap;margin-top:7px; }
.uid-text { color:var(--mgs-muted);font-size:10px; }
.tab-actions { display:flex;align-items:center;justify-content:space-between;gap:12px;margin-top:16px;padding-top:12px;border-top:1px solid var(--mgs-border); }
.tab-actions span { color:var(--mgs-muted);font-size:11px; }
.cleanup-toolbar { display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap;margin:14px 0 8px; }
.selection-tools,.toolbar-actions { display:flex;align-items:center;gap:10px;flex-wrap:wrap; }
.selection-tools span { color:var(--mgs-muted);font-size:11px; }
.cleanup-file-cell { display:flex;align-items:center;gap:10px;min-width:0; }
.cleanup-file-name { display:flex;flex-direction:column;gap:4px;min-width:0; }
.cleanup-file-name strong { color:var(--mgs-text);font-size:12px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap; }
.cleanup-file-name small { color:var(--mgs-muted);font-size:10px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap; }
.scan-errors { display:flex;flex-direction:column;gap:7px;margin-top:14px;padding:12px;border:1px solid var(--el-color-danger-light-5);border-radius:8px;font-size:12px; }
.scan-errors strong { color:var(--el-color-danger); }
.scan-error-item { color:var(--mgs-muted);font-size:11px; }
.delete-result-item { display:flex;align-items:center;gap:8px;flex-wrap:wrap; }
.result-uid { color:var(--mgs-muted);font-size:10px;font-family:monospace; }
.card-footer { display:flex;align-items:center;justify-content:space-between;gap:12px; }
.card-footer span { color:var(--mgs-muted);font-size:11px;line-height:1.5; }
@media (max-width: 1180px) { .tool-grid { grid-template-columns:1fr; } }
@media (max-width: 640px) {
  .metric-grid { gap:6px; }.metric { padding:9px; }.metric strong { font-size:19px; }
  .card-footer,.tab-actions { align-items:flex-start;flex-direction:column; }
  .cleanup-toolbar { align-items:flex-start;flex-direction:column; }
  .orphan-toolbar { margin-bottom:8px; }
  .toolbar-actions { width:100%; }.toolbar-actions :deep(.el-button) { flex:1; }
}
</style>
