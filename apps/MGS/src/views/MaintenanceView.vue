<script setup lang="ts">
import { computed, onBeforeMount, ref } from 'vue'
import {
  ElAlert, ElButton, ElCard, ElEmpty, ElMessage, ElTable, ElTableColumn, ElTag,
} from 'element-plus'
import { Refresh, Search, FolderSearch, DocumentSearch } from '@element-plus/icons-vue'
import {
  MaintenanceApi,
  type BlogMediaReferenceDto,
  type BlogMediaScanReportDto,
  type StorageOrphanObjectDto,
  type StorageOrphanReportDto,
} from '@/api'
import { apiConfiguration } from '@/services/api'
import MgsPageHeader from '@/components/ui/MgsPageHeader.vue'
import MgsPageContainer from '@/components/ui/MgsPageContainer.vue'

const api = new MaintenanceApi(apiConfiguration)
const storageReport = ref<StorageOrphanReportDto | null>(null)
const mediaReport = ref<BlogMediaScanReportDto | null>(null)
const storageLoading = ref(false)
const mediaLoading = ref(false)
const hasStorageLoaded = ref(false)

const orphanObjects = computed(() => storageReport.value?.orphans ?? [])
const mediaReferences = computed(() => mediaReport.value?.references ?? [])
const mediaErrors = computed(() => mediaReport.value?.errors ?? [])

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

async function loadStorageOrphans() {
  storageLoading.value = true
  try {
    storageReport.value = await api.apiMaintenanceStorageOrphansGet()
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

onBeforeMount(loadStorageOrphans)
</script>

<template>
  <div class="maintenance-view">
    <MgsPageHeader
      title="运维工具"
      description="检查对象存储中的孤立文件，并扫描博文正文引用的图片与视频。扫描操作只生成报告，不会自动删除或修改数据。"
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
              <div class="heading-icon"><ElIcon><FolderSearch /></ElIcon></div>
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
            title="发现未登记对象。请核对上传时间和业务引用后再决定是否清理。"
          />
          <ElAlert
            v-else-if="storageReport"
            class="notice"
            type="success"
            :closable="false"
            show-icon
            title="未发现孤立对象。"
          />

          <ElTable
            v-if="orphanObjects.length"
            :data="orphanObjects"
            v-loading="storageLoading"
            row-key="key"
            class="report-table"
            max-height="360"
          >
            <ElTableColumn prop="key" label="对象 Key" min-width="240" show-overflow-tooltip />
            <ElTableColumn label="大小" width="110" align="right">
              <template #default="{ row }: { row: StorageOrphanObjectDto }">{{ formatSize(row.size) }}</template>
            </ElTableColumn>
            <ElTableColumn label="最后修改" min-width="170">
              <template #default="{ row }: { row: StorageOrphanObjectDto }">{{ formatDate(row.lastModified) }}</template>
            </ElTableColumn>
            <ElTableColumn label="状态" width="110">
              <template #default="{ row }: { row: StorageOrphanObjectDto }">
                <ElTag :type="row.isRecentUpload ? 'warning' : 'danger'">
                  {{ row.isRecentUpload ? '近期上传' : '待核查' }}
                </ElTag>
              </template>
            </ElTableColumn>
          </ElTable>
          <ElEmpty v-else-if="storageReport && !storageLoading" description="没有孤立对象" :image-size="64" />

          <template #footer>
            <div class="card-footer">
              <span>只读检查，不会删除 R2 或本地存储对象。</span>
              <ElButton type="primary" :icon="Refresh" :loading="storageLoading" @click="loadStorageOrphans">执行检查</ElButton>
            </div>
          </template>
        </ElCard>

        <ElCard shadow="never" class="tool-card">
          <template #header>
            <div class="card-heading">
              <div class="heading-icon"><ElIcon><DocumentSearch /></ElIcon></div>
              <div>
                <h2>博文媒体引用扫描</h2>
                <p>检查博文 Markdown / HTML 中的图片与视频引用，辅助排查媒体文件关联。</p>
              </div>
            </div>
          </template>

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

          <ElTable
            v-if="mediaReferences.length"
            :data="mediaReferences"
            v-loading="mediaLoading"
            row-key="sourceUrl"
            class="report-table"
            max-height="360"
          >
            <ElTableColumn label="博文" min-width="150" show-overflow-tooltip>
              <template #default="{ row }: { row: BlogMediaReferenceDto }">{{ referenceLabel(row) }}</template>
            </ElTableColumn>
            <ElTableColumn prop="mediaType" label="媒体类型" width="100" />
            <ElTableColumn label="文件登记" width="110">
              <template #default="{ row }: { row: BlogMediaReferenceDto }">
                <ElTag :type="row.isRegisteredFile ? 'success' : 'warning'">
                  {{ row.isRegisteredFile ? '已登记' : '未登记' }}
                </ElTag>
              </template>
            </ElTableColumn>
            <ElTableColumn prop="sourceUrl" label="引用地址" min-width="240" show-overflow-tooltip />
            <ElTableColumn prop="fileUid" label="文件 UID" min-width="180" show-overflow-tooltip />
          </ElTable>

          <ElTable
            v-if="mediaErrors.length"
            :data="mediaErrors"
            v-loading="mediaLoading"
            class="report-table error-table"
            max-height="220"
          >
            <ElTableColumn prop="blogTitle" label="博文" min-width="150" />
            <ElTableColumn prop="message" label="错误信息" min-width="220" show-overflow-tooltip />
          </ElTable>
          <ElEmpty v-else-if="mediaReport && !mediaReferences.length" description="没有发现媒体引用" :image-size="64" />

          <template #footer>
            <div class="card-footer">
              <span>扫描包含草稿，不会改写博文内容。</span>
              <ElButton type="primary" :icon="Search" :loading="mediaLoading" @click="scanBlogMedia">开始扫描</ElButton>
            </div>
          </template>
        </ElCard>
      </div>
    </MgsPageContainer>
  </div>
</template>

<style scoped>
.maintenance-content { min-height: 0; }
.tool-grid { display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:16px;align-items:start; }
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
.card-footer { display:flex;align-items:center;justify-content:space-between;gap:12px; }
.card-footer span { color:var(--mgs-muted);font-size:11px;line-height:1.5; }
@media (max-width: 1180px) { .tool-grid { grid-template-columns:1fr; } }
@media (max-width: 640px) { .metric-grid { gap:6px; }.metric { padding:9px; }.metric strong { font-size:19px; }.card-footer { align-items:flex-start;flex-direction:column; } }
</style>
