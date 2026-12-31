<script setup lang="ts">
import { computed, onBeforeMount, onBeforeUnmount, reactive, ref, watch } from 'vue'
import {
  ElButton, ElDialog, ElEmpty, ElForm, ElFormItem, ElInput, ElMessage,
  ElMessageBox, ElOption, ElSelect, ElTag,
} from 'element-plus'
import { Delete, Edit, Link, Plus, Refresh, Search, MagicStick } from '@element-plus/icons-vue'
import MgsPageHeader from '@/components/ui/MgsPageHeader.vue'
import MgsToolbar from '@/components/ui/MgsToolbar.vue'
import MgsPageContainer from '@/components/ui/MgsPageContainer.vue'
import {
  shareApi,
  type ShareBackupAccessMethod,
  type ShareBackupInput,
  type ShareBackupSource,
  type ShareContentType,
  type ShareInput,
  type ShareItem,
  type ShareMetadataPreview,
  type SharePlatform,
} from '@/services/shareService'

const contentTypes: Array<{ label: string; value: ShareContentType }> = [
  { label: '音乐', value: 0 },
  { label: '博文', value: 1 },
  { label: '视频', value: 2 },
]
const platforms: Array<{ label: string; value: SharePlatform; type: ShareContentType }> = [
  { label: 'QQ 音乐', value: 1, type: 0 },
  { label: '网易云音乐', value: 2, type: 0 },
  { label: '博客园', value: 3, type: 1 },
  { label: '其他博客', value: 4, type: 1 },
  { label: 'Bilibili', value: 5, type: 2 },
  { label: 'X', value: 6, type: 2 },
]
const backupMethods: Array<{ label: string; value: ShareBackupAccessMethod }> = [
  { label: 'RSS / Atom', value: 0 },
  { label: 'API', value: 1 },
  { label: '备用发布地址', value: 2 },
] 

const items = ref<ShareItem[]>([])
const loading = ref(false)
const saving = ref(false)
const resolving = ref(false)
const dialogVisible = ref(false)
const backupDialogVisible = ref(false)
const backupEditDialogVisible = ref(false)
const editingBackupSource = ref<ShareBackupSource | null>(null)
const page = ref(1)
const pageSize = 20
const hasNextPage = ref(false)
const backupEditForm = reactive<ShareBackupInput>({ accessMethod: 2, backupUrl: '', priority: 0 })
const editing = ref<ShareItem | null>(null)
const backupTarget = ref<ShareItem | null>(null)
const keyword = ref('')
const contentFilter = ref<ShareContentType | ''>('')
const platformFilter = ref<SharePlatform | ''>('')
const preview = ref<ShareMetadataPreview | null>(null)
const backupDrafts = ref<ShareBackupInput[]>([])
const backupForm = reactive<ShareBackupInput>({ accessMethod: 2, backupUrl: '', priority: 0 })

const form = reactive({
  title: '',
  originalUrl: '',
  contentType: 1 as ShareContentType,
  platform: 4 as SharePlatform,
  creator: '',
  description: '',
  publishedAt: '',
  sharedAt: toLocalDateTime(new Date().toISOString()),
  coverUrl: '',
  coverSourceUrl: '',
})

const availablePlatforms = computed(() => platforms.filter(item => item.type === form.contentType))
const filteredItems = computed(() => items.value)

let filterTimer: ReturnType<typeof setTimeout> | undefined
let latestLoad = 0

watch([keyword, contentFilter, platformFilter], () => {
  if (filterTimer) clearTimeout(filterTimer)
  page.value = 1
  filterTimer = setTimeout(() => {
    void loadData()
  }, 250)
})

onBeforeUnmount(() => {
  if (filterTimer) clearTimeout(filterTimer)
})

function toLocalDateTime(value?: string | null) {
  if (!value) return ''
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return ''
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000)
  return local.toISOString().slice(0, 16)
}

function toIso(value: string) {
  return value ? new Date(value).toISOString() : null
}

function isHttpUrl(value: string) {
  try {
    const url = new URL(value)
    return (url.protocol === 'http:' || url.protocol === 'https:')
      && !url.username
      && !url.password
  } catch {
    return false
  }
}

function contentLabel(type: ShareContentType) {
  return contentTypes.find(item => item.value === type)?.label ?? '未知类型'
}

function platformLabel(platform: SharePlatform) {
  return platforms.find(item => item.value === platform)?.label ?? '未知平台'
}

function backupMethodLabel(method: ShareBackupAccessMethod) {
  return backupMethods.find(item => item.value === method)?.label ?? '备用来源'
}

const failedCoverIds = ref(new Set<string>())

function onCoverError(event: Event, item: ShareItem) {
  const image = event.target as HTMLImageElement
  const fallbackUrl = item.coverSourceUrl?.trim()
  if (fallbackUrl && image.src !== fallbackUrl) {
    image.src = fallbackUrl
    return
  }
  failedCoverIds.value = new Set([...failedCoverIds.value, item.uid])
}

function formatDate(value?: string | null) {
  if (!value) return '—'
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? '—' : date.toLocaleString()
}

function resetForm() {
  form.title = ''
  form.originalUrl = ''
  form.contentType = 1
  form.platform = 4
  form.creator = ''
  form.description = ''
  form.publishedAt = ''
  form.sharedAt = toLocalDateTime(new Date().toISOString())
  form.coverUrl = ''
  form.coverSourceUrl = ''
  preview.value = null
  backupDrafts.value = []
}

function openCreate() {
  editing.value = null
  resetForm()
  dialogVisible.value = true
}

function openEdit(item: ShareItem) {
  editing.value = item
  form.title = item.title ?? ''
  form.originalUrl = item.originalUrl ?? ''
  form.contentType = item.contentType
  form.platform = item.platform
  form.creator = item.creator ?? ''
  form.description = item.description ?? ''
  form.publishedAt = toLocalDateTime(item.publishedAt)
  form.sharedAt = toLocalDateTime(item.sharedAt)
  form.coverUrl = item.coverUrl ?? ''
  form.coverSourceUrl = item.coverSourceUrl ?? ''
  preview.value = null
  backupDrafts.value = []
  dialogVisible.value = true
}

function onContentTypeChange(value: ShareContentType) {
  form.contentType = value
  const first = platforms.find(item => item.type === value)
  form.platform = first?.value ?? 4
  preview.value = null
}

async function resolveUrl() {
  const url = form.originalUrl.trim()
  if (!url) {
    ElMessage.warning('请先粘贴原内容链接')
    return
  }
  resolving.value = true
  try {
    const result = await shareApi.resolveUrl(url)
    preview.value = result
    if (result.isSupportedPlatform) {
      if (result.contentType != null) form.contentType = result.contentType
      if (result.platform != null) form.platform = result.platform
    }
    if (result.title) form.title = result.title
    if (result.creator) form.creator = result.creator
    if (result.description) form.description = result.description
    if (result.publishedAt) form.publishedAt = toLocalDateTime(result.publishedAt)
    if (result.coverUrl) form.coverUrl = result.coverUrl
    if (!result.isSupportedPlatform) {
      ElMessage.warning('暂不支持自动识别该平台，请手动选择内容类型和来源平台')
    } else if (result.metadataResolved) {
      ElMessage.success('已获取公开元数据，可继续检查并修改')
    } else {
      ElMessage.info('已识别来源，部分字段需要手动补充')
    }
  } catch (error) {
    preview.value = null
    ElMessage.error(error instanceof Error ? error.message : '链接解析失败')
  } finally {
    resolving.value = false
  }
}

function addBackupDraft() {
  if (!isHttpUrl(backupForm.backupUrl.trim())) {
    ElMessage.warning('请填写有效的 HTTP / HTTPS 备用来源 URL')
    return
  }
  backupDrafts.value.push({
    accessMethod: backupForm.accessMethod,
    backupUrl: backupForm.backupUrl.trim(),
    priority: Math.max(0, Number(backupForm.priority) || 0),
  })
  backupForm.backupUrl = ''
  backupForm.priority = backupDrafts.value.length
}

function removeBackupDraft(index: number) {
  backupDrafts.value.splice(index, 1)
}

function buildPayload(): ShareInput {
  return {
    title: form.title.trim(),
    originalUrl: form.originalUrl.trim(),
    contentType: form.contentType,
    platform: form.platform,
    creator: form.creator.trim() || null,
    description: form.description.trim() || null,
    publishedAt: toIso(form.publishedAt),
    sharedAt: toIso(form.sharedAt) ?? '',
    coverUrl: form.coverUrl.trim() || null,
    coverSourceUrl: form.coverSourceUrl.trim() || null,
  }
}

async function save() {
  if (!form.title.trim()) {
    ElMessage.warning('请填写分享标题')
    return
  }
  if (!isHttpUrl(form.originalUrl.trim())) {
    ElMessage.warning('原内容链接必须是有效的 HTTP / HTTPS 地址')
    return
  }
  if (form.coverUrl.trim() && !isHttpUrl(form.coverUrl.trim())) {
    ElMessage.warning('封面图片地址必须是有效的 HTTP / HTTPS 地址')
    return
  }
  if (form.coverSourceUrl.trim() && !isHttpUrl(form.coverSourceUrl.trim())) {
    ElMessage.warning('备用封面地址必须是有效的 HTTP / HTTPS 地址')
    return
  }
  if (!form.sharedAt) {
    ElMessage.warning('请选择分享时间')
    return
  }
  saving.value = true
  try {
    const payload = buildPayload()
    if (editing.value?.uid) {
      await shareApi.update(editing.value.uid, payload)
      ElMessage.success('分享内容已更新')
    } else {
      await shareApi.create({ ...payload, backupSources: backupDrafts.value })
      page.value = 1
      ElMessage.success('分享内容已创建')
    }
    dialogVisible.value = false
    await loadData()
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '保存分享内容失败')
  } finally {
    saving.value = false
  }
}

async function remove(item: ShareItem) {
  if (!item.uid) return
  try {
    await ElMessageBox.confirm(
      `确定删除「${item.title || '未命名分享'}」吗？关联的备用来源也会一并删除。`,
      '删除分享内容',
      { type: 'warning', confirmButtonText: '确认删除', cancelButtonText: '取消' },
    )
    await shareApi.remove(item.uid)
    ElMessage.success('分享内容已删除')
    if (items.value.length === 1 && page.value > 1) page.value -= 1
    await loadData()
  } catch (error) {
    if (error === 'cancel' || error === 'close') return
    ElMessage.error(error instanceof Error ? error.message : '删除分享内容失败')
  }
}

function openBackupManager(item: ShareItem) {
  backupTarget.value = item
  backupForm.accessMethod = 2
  backupForm.backupUrl = ''
  backupForm.priority = item.backupSources?.length ?? 0
  backupDialogVisible.value = true
}

async function addBackupSource() {
  const target = backupTarget.value
  if (!target?.uid) return
  if (!isHttpUrl(backupForm.backupUrl.trim())) {
    ElMessage.warning('请填写有效的 HTTP / HTTPS 备用来源 URL')
    return
  }
  saving.value = true
  try {
    await shareApi.addBackup(target.uid, {
      accessMethod: backupForm.accessMethod,
      backupUrl: backupForm.backupUrl.trim(),
      priority: Math.max(0, Number(backupForm.priority) || 0),
    })
    ElMessage.success('备用来源已添加')
    await loadData()
    backupTarget.value = items.value.find(item => item.uid === target.uid) ?? null
    backupForm.backupUrl = ''
    backupForm.priority = backupTarget.value?.backupSources.length ?? 0
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '添加备用来源失败')
  } finally {
    saving.value = false
  }
}

function editBackupSource(source: ShareBackupSource) {
  editingBackupSource.value = source
  backupEditForm.accessMethod = source.accessMethod
  backupEditForm.backupUrl = source.backupUrl
  backupEditForm.priority = source.priority
  backupEditDialogVisible.value = true
}

async function saveBackupSourceEdit() {
  const target = backupTarget.value
  const source = editingBackupSource.value
  if (!target?.uid || !source?.uid) return
  if (!isHttpUrl(backupEditForm.backupUrl.trim())) {
    ElMessage.warning('请填写有效的 HTTP / HTTPS 备用来源 URL')
    return
  }
  const priority = Number(backupEditForm.priority)
  if (!Number.isInteger(priority) || priority < 0) {
    ElMessage.warning('优先级必须是大于或等于 0 的整数')
    return
  }
  saving.value = true
  try {
    await shareApi.updateBackup(target.uid, source.uid, {
      accessMethod: backupEditForm.accessMethod,
      backupUrl: backupEditForm.backupUrl.trim(),
      priority,
    })
    ElMessage.success('备用来源已更新')
    backupEditDialogVisible.value = false
    await loadData()
    backupTarget.value = items.value.find(item => item.uid === target.uid) ?? null
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '更新备用来源失败')
  } finally {
    saving.value = false
  }
}

async function removeBackupSource(sourceId: string) {
  const target = backupTarget.value
  if (!target?.uid) return
  try {
    await ElMessageBox.confirm('确定删除这个备用来源吗？', '删除备用来源', {
      type: 'warning', confirmButtonText: '删除', cancelButtonText: '取消',
    })
    await shareApi.removeBackup(target.uid, sourceId)
    ElMessage.success('备用来源已删除')
    await loadData()
    backupTarget.value = items.value.find(item => item.uid === target.uid) ?? null
  } catch (error) {
    if (error === 'cancel' || error === 'close') return
    ElMessage.error(error instanceof Error ? error.message : '删除备用来源失败')
  }
}

async function loadData() {
  const requestId = ++latestLoad
  loading.value = true
  try {
    // Fetch one extra record to determine whether a next page exists.
    const result = await shareApi.list({
      contentType: contentFilter.value === '' ? undefined : contentFilter.value,
      platform: platformFilter.value === '' ? undefined : platformFilter.value,
      keyword: keyword.value.trim() || undefined,
      skip: (page.value - 1) * pageSize,
      take: pageSize + 1,
    })
    if (requestId === latestLoad) {
      items.value = result.slice(0, pageSize)
      failedCoverIds.value = new Set()
      hasNextPage.value = result.length > pageSize
    }
  } catch (error) {
    if (requestId === latestLoad) {
      ElMessage.error(error instanceof Error ? error.message : '分享列表加载失败')
    }
  } finally {
    if (requestId === latestLoad) loading.value = false
  }
}

async function changePage(nextPage: number) {
  if (nextPage < 1 || nextPage === page.value || (nextPage > page.value && !hasNextPage.value)) return
  page.value = nextPage
  await loadData()
}

onBeforeMount(loadData)
</script>

<template>
  <div class="share-view">
    <MgsPageHeader title="分享管理" description="统一管理音乐、博文与视频分享；粘贴链接可尝试自动识别并补全公开元数据">
      <template #actions>
        <ElButton :icon="Refresh" :loading="loading" @click="loadData">刷新</ElButton>
        <ElButton type="primary" :icon="Plus" @click="openCreate">新增分享</ElButton>
      </template>
    </MgsPageHeader>

    <MgsToolbar>
      <ElInput v-model="keyword" clearable :prefix-icon="Search" placeholder="搜索标题、作者、描述或链接" />
      <ElSelect v-model="contentFilter" clearable placeholder="全部类型" class="filter-select">
        <ElOption v-for="item in contentTypes" :key="item.value" :label="item.label" :value="item.value" />
      </ElSelect>
      <ElSelect v-model="platformFilter" clearable placeholder="全部平台" class="filter-select">
        <ElOption v-for="item in platforms" :key="item.value" :label="item.label" :value="item.value" />
      </ElSelect>
    </MgsToolbar>

    <MgsPageContainer class="share-container">
      <div v-loading="loading" class="share-grid">
        <article v-for="item in filteredItems" :key="item.uid" class="share-card">
          <div class="cover-wrap" :class="`type-${item.contentType}`">
            <img v-if="(item.coverUrl || item.coverSourceUrl) && !failedCoverIds.has(item.uid)" :src="item.coverUrl || item.coverSourceUrl || undefined" :alt="item.title" loading="lazy" @error="onCoverError($event, item)">
            <div v-else class="cover-placeholder" :class="{ 'article-cover-placeholder': item.contentType === 1 }">
              <span v-if="item.contentType === 1">READING NOTES</span>
              <template v-else>
                <span>{{ contentLabel(item.contentType) }}</span>
                <strong>{{ platformLabel(item.platform) }}</strong>
              </template>
            </div>
            <ElTag class="type-tag" effect="dark">{{ contentLabel(item.contentType) }}</ElTag>
          </div>
          <div class="card-body">
            <div class="card-meta">
              <span>{{ platformLabel(item.platform) }}</span>
              <span>{{ formatDate(item.sharedAt) }}</span>
            </div>
            <h3>{{ item.title }}</h3>
            <p v-if="item.creator" class="creator">{{ item.creator }}</p>
            <p v-if="item.description" class="description">{{ item.description }}</p>
            <div class="card-footer">
              <div class="card-actions">
                <a :href="item.originalUrl" target="_blank" rel="noopener noreferrer" class="original-link">
                  <ElButton link type="primary" :icon="Link">打开原内容</ElButton>
                </a>
                <ElButton link type="primary" :icon="Link" @click="openBackupManager(item)">备用源 {{ item.backupSources?.length ?? 0 }}</ElButton>
                <ElButton link type="primary" :icon="Edit" @click="openEdit(item)">编辑</ElButton>
                <ElButton link type="danger" :icon="Delete" @click="remove(item)">删除</ElButton>
              </div>
            </div>
          </div>
        </article>
        <ElEmpty v-if="!loading && filteredItems.length === 0" description="暂无分享内容，点击“新增分享”开始添加" />
      </div>
      <div v-if="items.length > 0 || page > 1" class="share-pagination">
        <span class="pagination-info">每页 {{ pageSize }} 条 · 第 {{ page }} 页</span>
        <div class="pagination-actions">
          <ElButton :disabled="page <= 1 || loading" @click="changePage(page - 1)">上一页</ElButton>
          <ElButton :disabled="!hasNextPage || loading" @click="changePage(page + 1)">下一页</ElButton>
        </div>
      </div>
    </MgsPageContainer>

    <ElDialog v-model="dialogVisible" :title="editing ? '编辑分享' : '新增分享'" width="min(760px, 94vw)" top="4vh" destroy-on-close>
      <ElForm label-position="top" class="share-form">
        <ElFormItem label="原内容链接" required>
          <div class="resolve-row">
            <ElInput v-model="form.originalUrl" placeholder="粘贴 QQ 音乐、网易云、博客、Bilibili 或 X 链接" clearable />
            <ElButton type="primary" :icon="MagicStick" :loading="resolving" @click="resolveUrl">识别链接</ElButton>
          </div>
          <div v-if="preview" class="resolve-result" :class="{ 'is-success': preview.metadataResolved }">
            <strong>{{ preview.metadataResolved ? '已获取公开元数据' : '已完成链接识别' }}</strong>
            <span>{{ preview.message || '请检查自动填充的字段，保存前可手动修改。' }}</span>
          </div>
        </ElFormItem>

        <div class="form-grid">
          <ElFormItem label="内容类型" required>
            <ElSelect :model-value="form.contentType" class="full-width" @update:model-value="onContentTypeChange">
              <ElOption v-for="item in contentTypes" :key="item.value" :label="item.label" :value="item.value" />
            </ElSelect>
          </ElFormItem>
          <ElFormItem label="来源平台" required>
            <ElSelect v-model="form.platform" class="full-width">
              <ElOption v-for="item in availablePlatforms" :key="item.value" :label="item.label" :value="item.value" />
            </ElSelect>
          </ElFormItem>
        </div>

        <ElFormItem label="标题" required>
          <ElInput v-model="form.title" maxlength="300" show-word-limit placeholder="分享内容标题" />
        </ElFormItem>
        <ElFormItem label="原内容创作者">
          <ElInput v-model="form.creator" maxlength="160" placeholder="作者、歌手或视频 UP 主" />
        </ElFormItem>
        <ElFormItem label="摘要 / 描述">
          <ElInput v-model="form.description" type="textarea" :rows="3" maxlength="4000" show-word-limit />
        </ElFormItem>

        <div class="form-grid">
          <ElFormItem label="发布时间">
            <input v-model="form.publishedAt" type="datetime-local" class="date-input">
          </ElFormItem>
          <ElFormItem label="分享时间" required>
            <input v-model="form.sharedAt" type="datetime-local" class="date-input">
          </ElFormItem>
        </div>

        <ElFormItem label="封面图片 URL">
          <ElInput v-model="form.coverUrl" placeholder="自动解析封面；也可手动填写 HTTPS 图片链接" clearable />
        </ElFormItem>
        <ElFormItem label="手动备用封面 URL">
          <ElInput v-model="form.coverSourceUrl" placeholder="自动封面不可用时使用的备用图片地址" clearable />
          <div class="field-hint">解析失败不会覆盖你手动填写的备用封面。建议使用长期稳定的图片地址。</div>
        </ElFormItem>

        <template v-if="!editing">
          <div class="backup-section">
            <div class="backup-heading">
              <strong>备用来源（可选）</strong>
              <span>为原内容添加 RSS / API 或其他发布地址</span>
            </div>
            <div v-for="(source, index) in backupDrafts" :key="index" class="backup-draft">
              <span>{{ backupMethodLabel(source.accessMethod) }} · 优先级 {{ source.priority }}</span>
              <span class="backup-url">{{ source.backupUrl }}</span>
              <ElButton link type="danger" :icon="Delete" @click="removeBackupDraft(index)">移除</ElButton>
            </div>
            <div class="backup-add-row">
              <ElSelect v-model="backupForm.accessMethod" class="method-select">
                <ElOption v-for="method in backupMethods" :key="method.value" :label="method.label" :value="method.value" />
              </ElSelect>
              <ElInput v-model="backupForm.backupUrl" placeholder="备用来源 URL" />
              <ElInput v-model.number="backupForm.priority" type="number" min="0" class="priority-input" />
              <ElButton :icon="Plus" @click="addBackupDraft">添加</ElButton>
            </div>
          </div>
        </template>
      </ElForm>
      <template #footer>
        <ElButton @click="dialogVisible = false">取消</ElButton>
        <ElButton type="primary" :loading="saving" @click="save">保存分享</ElButton>
      </template>
    </ElDialog>

    <ElDialog v-model="backupDialogVisible" title="备用来源管理" width="min(720px, 94vw)" destroy-on-close>
      <div v-if="backupTarget" class="backup-manager">
        <p class="backup-target-title">{{ backupTarget.title }}</p>
        <div v-if="backupTarget.backupSources?.length" class="backup-list">
          <div v-for="source in backupTarget.backupSources" :key="source.uid" class="backup-row">
            <div>
              <strong>{{ backupMethodLabel(source.accessMethod) }}</strong>
              <span>优先级 {{ source.priority }}</span>
              <a :href="source.backupUrl" target="_blank" rel="noopener noreferrer">{{ source.backupUrl }}</a>
            </div>
            <div class="backup-row-actions">
              <ElButton link type="primary" :icon="Edit" @click="editBackupSource(source)">编辑</ElButton>
              <ElButton link type="danger" :icon="Delete" @click="removeBackupSource(source.uid)">删除</ElButton>
            </div>
          </div>
        </div>
        <ElEmpty v-else description="尚未配置备用来源" />
        <div class="backup-add-row manager-add-row">
          <ElSelect v-model="backupForm.accessMethod" class="method-select">
            <ElOption v-for="method in backupMethods" :key="method.value" :label="method.label" :value="method.value" />
          </ElSelect>
          <ElInput v-model="backupForm.backupUrl" placeholder="备用来源 URL" />
          <ElInput v-model.number="backupForm.priority" type="number" min="0" class="priority-input" />
          <ElButton type="primary" :loading="saving" :icon="Plus" @click="addBackupSource">添加</ElButton>
        </div>
      </div>
    </ElDialog>

    <ElDialog v-model="backupEditDialogVisible" title="编辑备用来源" width="min(520px, 92vw)" destroy-on-close>
      <ElForm label-position="top" class="share-form">
        <ElFormItem label="访问方式" required>
          <ElSelect v-model="backupEditForm.accessMethod" class="full-width">
            <ElOption v-for="method in backupMethods" :key="method.value" :label="method.label" :value="method.value" />
          </ElSelect>
        </ElFormItem>
        <ElFormItem label="备用来源 URL" required>
          <ElInput v-model="backupEditForm.backupUrl" clearable />
        </ElFormItem>
        <ElFormItem label="优先级" required>
          <ElInput v-model.number="backupEditForm.priority" type="number" min="0" />
          <div class="field-hint">数字越小，尝试顺序越靠前；必须是大于或等于 0 的整数。</div>
        </ElFormItem>
      </ElForm>
      <template #footer>
        <ElButton @click="backupEditDialogVisible = false">取消</ElButton>
        <ElButton type="primary" :loading="saving" @click="saveBackupSourceEdit">保存修改</ElButton>
      </template>
    </ElDialog>
  </div>
</template>

<style scoped>
.share-view { min-height:100%;display:flex;flex-direction:column;gap:0; }
.share-container { flex:1;min-height:0; }
.share-pagination { display:flex;align-items:center;justify-content:space-between;gap:12px;padding:18px 2px 4px; }
.pagination-info { color:var(--mgs-muted);font-size:13px; }
.pagination-actions { display:flex;gap:8px; }
.filter-select { width:150px; }
.share-grid { display:grid;grid-template-columns:repeat(auto-fill,minmax(280px,1fr));gap:16px;align-content:start; }
.share-card { min-width:0;height:100%;display:flex;flex-direction:column;overflow:hidden;border:1px solid var(--mgs-border);border-radius:12px;background:var(--mgs-surface);transition:box-shadow .16s ease,transform .16s ease; }
.share-card:hover { transform:translateY(-2px);box-shadow:var(--mgs-shadow); }
.cover-wrap { position:relative;height:154px;overflow:hidden;background:var(--mgs-surface-soft); }
.cover-wrap.type-1 { height:108px; }
.cover-wrap img { width:100%;height:100%;object-fit:cover; }
.cover-placeholder { height:100%;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:7px;color:var(--mgs-muted); }
.cover-placeholder span { font-size:12px; }
.cover-placeholder strong { color:var(--mgs-text);font-size:20px; }
.article-cover-placeholder { background:linear-gradient(135deg,#e4f3eb 0%,#f3f7f3 100%);color:#16765f; }
.article-cover-placeholder span { color:#16765f;font-family:Georgia,serif;font-size:14px;font-weight:700;letter-spacing:.14em; }
.type-tag { position:absolute;top:10px;left:10px; }
.card-body { flex:1;min-height:0;display:flex;flex-direction:column;padding:13px 14px 12px; }
.card-meta { display:flex;justify-content:space-between;gap:8px;color:var(--mgs-muted);font-size:11px; }
.card-body h3 { margin:9px 0 4px;color:var(--mgs-text);font-size:15px;line-height:1.45;overflow-wrap:anywhere; }
.creator { margin:0;color:var(--mgs-secondary);font-size:12px; }
.description { display:-webkit-box;-webkit-line-clamp:3;-webkit-box-orient:vertical;overflow:hidden;min-height:48px;margin:9px 0 12px;color:var(--mgs-muted);font-size:12px;line-height:1.5; }
.card-footer { margin-top:auto;border-top:1px solid var(--mgs-border);padding-top:10px; }
.card-actions { display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:7px; }
.card-actions > * { min-width:0;width:100%; }
.original-link { display:flex;align-items:center;justify-content:center;text-decoration:none; }
.card-actions :deep(.el-button) { width:100%;min-width:0;height:30px;margin:0;padding:4px 6px;justify-content:center;font-size:12px; }
.card-actions :deep(.el-button .el-button__text) { overflow:hidden;text-overflow:ellipsis;white-space:nowrap; }
.full-width { width:100%; }
.resolve-row { display:flex;width:100%;gap:8px; }
.resolve-row :deep(.el-input) { min-width:0;flex:1; }
.resolve-result { display:flex;flex-direction:column;gap:4px;margin-top:8px;padding:9px 11px;border-radius:7px;background:var(--el-color-warning-light-9);color:var(--el-color-warning-dark);font-size:12px; }
.resolve-result.is-success { background:var(--el-color-success-light-9);color:var(--el-color-success-dark); }
.form-grid { display:grid;grid-template-columns:1fr 1fr;gap:12px; }
.form-grid > * { min-width:0; }
.date-input { width:100%;height:32px;box-sizing:border-box;padding:0 10px;border:1px solid var(--el-border-color);border-radius:4px;background:var(--el-fill-color-blank);color:var(--el-text-color-regular);font:inherit; }
.date-input:focus { outline:none;border-color:var(--el-color-primary); }
.field-hint { margin-top:5px;color:var(--mgs-muted);font-size:11px;line-height:1.5; }
.backup-section { margin-top:4px;padding:14px;border:1px solid var(--mgs-border);border-radius:9px; }
.backup-heading { display:flex;flex-direction:column;gap:4px;margin-bottom:10px; }
.backup-heading strong { color:var(--mgs-text);font-size:13px; }
.backup-heading span { color:var(--mgs-muted);font-size:11px; }
.backup-draft { display:grid;grid-template-columns:150px minmax(0,1fr) auto;align-items:center;gap:8px;padding:7px 0;border-top:1px solid var(--mgs-border);font-size:12px; }
.backup-url { overflow:hidden;text-overflow:ellipsis;white-space:nowrap;color:var(--mgs-muted); }
.backup-add-row { display:flex;gap:8px;align-items:center;margin-top:10px; }
.method-select { width:145px;flex-shrink:0; }
.priority-input { width:84px;flex-shrink:0; }
.backup-manager { display:flex;flex-direction:column;gap:12px; }
.backup-target-title { margin:0;color:var(--mgs-text);font-weight:600; }
.backup-list { display:flex;flex-direction:column;gap:8px; }
.backup-row { display:flex;align-items:center;justify-content:space-between;gap:12px;padding:10px;border:1px solid var(--mgs-border);border-radius:8px; }
.backup-row > div { min-width:0;display:flex;flex-direction:column;gap:4px; }
.backup-row-actions { display:flex;align-items:center;gap:6px;flex-shrink:0; }
.backup-row strong { color:var(--mgs-text);font-size:13px; }
.backup-row span { color:var(--mgs-muted);font-size:11px; }
.backup-row a { overflow:hidden;text-overflow:ellipsis;white-space:nowrap;color:var(--el-color-primary);font-size:12px; }
.manager-add-row { padding-top:12px;border-top:1px solid var(--mgs-border); }
@media (max-width: 640px) {
  .form-grid { grid-template-columns:1fr;gap:0; }
  .resolve-row { align-items:stretch;flex-direction:column; }
  .backup-add-row { align-items:stretch;flex-wrap:wrap; }
  .backup-add-row :deep(.el-input) { flex:1;min-width:160px; }
  .backup-draft { grid-template-columns:1fr auto; }
  .backup-url { grid-column:1; }
  .backup-draft :deep(.el-button) { grid-column:2;grid-row:1 / span 2; }
  .card-footer { width:100%; }
  .card-actions { width:100%;grid-template-columns:repeat(2,minmax(0,1fr)); }
}
</style>
