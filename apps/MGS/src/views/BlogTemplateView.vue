<template>
  <div class="template-view">
    <MgsPageHeader title="博文模板" description="选择模板、预览结构，再创建博文" :back="true">
      <template #actions>
        <div class="create-actions">
          <div class="create-button-group">
            <ElButton type="primary" @click="createSelectedType">新建</ElButton>
          <ElDropdown @command="handleAddCommand">
            <ElButton class="create-type-button">
              {{ selectedCreateType === 'new-template' ? '模板' : '博文' }}
              <ElIcon class="el-icon--right"><ArrowDown /></ElIcon>
            </ElButton>
            <template #dropdown><ElDropdownMenu>
              <ElDropdownItem command="new-article">博文</ElDropdownItem>
              <ElDropdownItem command="new-template">模板</ElDropdownItem>
            </ElDropdownMenu></template>
          </ElDropdown>
          </div>
        </div>
      </template>
    </MgsPageHeader>

    <MgsPageContainer class="workspace-container">
    <div class="workspace">
      <aside class="template-panel">
        <div class="panel-title">
          <div><div class="title">{{ leftPanelView === 'toc' ? '章节目录' : '选择模板' }}</div><div class="subtitle">{{ leftPanelView === 'toc' ? '点击章节跳转到正文位置' : '选择已有模板作为创作起点' }}</div></div>
          <ElTag size="small">{{ leftPanelView === 'toc' ? tableOfContents.length + ' 章' : templates.length + ' 个' }}</ElTag>
        </div>
        <div v-if="creatingArticle || creatingTemplate" class="panel-view-switch">
          <ElSegmented v-model="leftPanelView" :options="[{ label: '章节目录', value: 'toc' }, { label: '模板列表', value: 'templates' }]" />
        </div>
        <div v-if="leftPanelView === 'templates' || (!creatingArticle && !creatingTemplate)" class="template-list">
          <div v-for="item in templates" :key="item.uid" class="template-card" :class="{ active: item.uid === selectedTemplate?.uid }" role="button" tabindex="0"
            @click="selectTemplate(item.uid!)" @keydown.enter="selectTemplate(item.uid!)">
            <div class="template-card-main">
              <div class="template-icon">M</div>
              <div class="template-info">
                <div class="template-name">{{ item.fileName || '未命名模板' }}</div>
                <div class="template-description">{{ item.category?.categoryName || '未分类' }} · 更新于 {{ formatTemplateUpdatedAt(item.uploadTime) }}</div>
              </div>
            </div>
            <div class="template-card-actions">
              <template v-if="editing && item.uid === selectedTemplate?.uid">
                <ElButton circle text type="primary" :icon="Check" :disabled="!templateDirty || saving" title="保存修改" aria-label="保存修改" @click.stop="saveTemplate" />
                <ElButton circle text :icon="Close" :disabled="saving" title="取消修改" aria-label="取消修改" @click.stop="cancelEditing" />
              </template>
              <template v-else>
                <ElButton circle text :icon="Edit" title="编辑模板" aria-label="编辑模板" @click.stop="startEditingTemplate(item)" />
                <ElButton circle text :icon="Paperclip" title="基于此模板新建博文" aria-label="基于此模板新建博文" @click.stop="startArticleFromTemplate(item)" />
                <ElButton circle text type="danger" :icon="Delete" title="删除模板" aria-label="删除模板" @click.stop="deleteTemplate(item)" />
              </template>
            </div>
          </div>
        </div>
        <div v-else class="chapter-list">
          <button v-for="heading in tableOfContents" :key="heading.line" type="button" class="chapter-item" :style="{ paddingLeft: (12 + (heading.level - 1) * 14) + 'px' }" @click="navigateToHeading(heading)">
            <span class="chapter-level">{{ heading.level }}</span><span>{{ heading.title }}</span>
          </button>
          <div v-if="!tableOfContents.length" class="chapter-empty">正文中还没有 Markdown 标题</div>
        </div>
        <div v-if="leftPanelView === 'templates' && !creatingArticle && !creatingTemplate" class="panel-tip"><ElIcon><InfoFilled /></ElIcon><span>使用卡片下方的图标按钮编辑、引用或删除模板。</span></div>
      </aside>

      <main class="editor-panel">
        <div v-if="selectedTemplate || creatingTemplate || creatingArticle" class="template-toolbar">
          <div>
            <div class="selected-template-name">{{ creatingArticle && !articleUsesTemplate ? '新建博文' : creatingTemplate ? (templateDraft.name || '新建模板') : selectedTemplate?.fileName }}</div>
            <div class="selected-template-state">
              {{ creatingTemplate ? '正在创建模板' : creatingArticle ? '正在设置博文' : editing ? '正在修改模板' : '只读预览' }}
            </div>
          </div>
          <div class="template-toolbar-actions">
            <template v-if="creatingTemplate">
              <ElButton :icon="Paperclip" @click="openResourcePicker">引用资源</ElButton>
              <ElButton @click="cancelCreatingTemplate">取消</ElButton>
              <ElButton type="primary" :disabled="!canSaveNewTemplate || saving" @click="saveNewTemplate">保存模板</ElButton>
            </template>
            <template v-else-if="creatingArticle">
              <ElButton :icon="Paperclip" @click="openResourcePicker">引用资源</ElButton>
              <ElButton @click="cancelCreatingArticle">取消</ElButton>
              <ElButton
                type="primary"
                :disabled="!articleDraft.title.trim() || creatingArticleBusy"
                @click="createArticle"
              >
                创建并进入预览
              </ElButton>
            </template>
            <template v-else-if="editing"></template>
            <template v-else>
            </template>
          </div>
        </div>

        <ElForm v-if="creatingTemplate || editing" :model="templateDraft" label-position="top" class="meta-form template-meta-form">
          <ElFormItem v-if="creatingTemplate" label="模板名称">
            <ElInput v-model="templateDraft.name" size="large" placeholder="例如：技术文章模板" clearable />
          </ElFormItem>
          <ElFormItem label="分类">
            <ElSelect v-model="templateDraft.categoryId" clearable filterable placeholder="选择分类" :disabled="saving">
              <ElOption v-for="category in categories" :key="category.uid" :label="category.categoryName || '未命名分类'" :value="category.uid || ''" />
            </ElSelect>
          </ElFormItem>
          <ElFormItem v-if="editing" label="默认标签">
            <TagSelect v-model:tag-list="templateTags" :select-disabled="saving" />
          </ElFormItem>
        </ElForm>

        <ElForm
          v-if="creatingArticle"
          :model="articleDraft"
          label-position="top"
          class="meta-form article-form"
        >
          <div class="form-row">
            <ElFormItem label="博文标题">
              <ElInput
                v-model="articleDraft.title"
                size="large"
                placeholder="请输入博文标题"
                clearable
              />
            </ElFormItem>
            <ElFormItem label="分类">
              <ElSelect v-model="articleDraft.categoryId" clearable filterable placeholder="选择分类" :disabled="creatingArticleBusy">
                <ElOption v-for="category in categories" :key="category.uid" :label="category.categoryName || '未命名分类'" :value="category.uid || ''" />
              </ElSelect>
            </ElFormItem>
          </div>
        </ElForm>



                <div class="sheet">
          <div class="sheet-toolbar">
            <div class="sheet-cell">正文 / Markdown</div>
            <div class="sheet-cell preview-heading">实时预览</div>
          </div>

          <div class="sheet-body">
            <div ref="markdownEditorContainer" class="markdown-editor" v-loading="imageUploading" />
            <div class="render" v-loading="markdownRenderRef?.loading">
              <MarkdownRender ref="markdownRenderRef" :markdown="draft.content" :baseurl="baseurl" :file-resolver="markdownFileResolver" />
            </div>
          </div>
        </div>

        <div class="status-bar">
          <span>{{ creatingArticle && !articleUsesTemplate ? '新建博文' : creatingTemplate ? (templateDraft.name || '新建模板') : selectedTemplate?.fileName || '未选择模板' }}</span>
          <span>{{ bodyLines.length }} 行 · {{ draft.content.length }} 字符</span>
          <span :class="creatingTemplate || editing ? 'status-editing' : 'status-ready'">
            {{ creatingTemplate ? '新模板编辑中' : creatingArticle ? (articleUsesTemplate ? '基于模板创建' : '空白博文编辑中') : editing ? '模板编辑中' : '模板只读' }}
          </span>
        </div>
      </main>
    </div>
    </MgsPageContainer>
    <MediaResourcePicker :visible="resourcePickerVisible" :model-value="resourceScope === 'image' ? selectedImageIds : selectedVideoIds" :scope="resourceScope" title="引用资源"
      @update:visible="handleResourcePickerVisibility" @update:scope="resourceScope = $event" @update:model-value="updateResourceSelection" />
  </div>
</template>

<script setup lang="ts">
import { notify } from '@aqlife/ui-shared'
import { computed, onBeforeMount, onBeforeUnmount, onMounted, reactive, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import {
  ElButton,
  ElDropdown,
  ElDropdownMenu,
  ElDropdownItem,
  ElTooltip,
  ElSegmented,
  ElForm,
  ElFormItem,
  ElIcon,
  ElInput,
  ElMessageBox,
  ElTag,
  ElSelect,
  ElOption,
} from 'element-plus'
import { ArrowDown, Check, Close, Delete, Edit, InfoFilled, Paperclip } from '@element-plus/icons-vue'
import * as monaco from 'monaco-editor'
import { MarkdownRender } from '@aqlife/ui-shared'
import MgsPageHeader from '@/components/ui/MgsPageHeader.vue'
import MgsPageContainer from '@/components/ui/MgsPageContainer.vue'
import { CategoryApi, CategoryQueryType, FileApi, FileScope, type CategoryDto, type FileDto, type TagDto } from '@/api'
import { tokenStore } from '@aqlife/api-client'
import { apiConfiguration } from '@/services/api'
import { uploadFileDirect, uploadFilesDirect } from '@/utils/directFileUpload'
import { useFileStore } from '@/stores/useFileStore'
import { FileContentUpdateWorkflow, FileDeleteWorkflow } from '@/workflow'
import TagSelect from '@/components/TagSelect.vue'
import MediaResourcePicker from '@/components/MediaResourcePicker.vue'
import { useMarkdownClipboardImagePaste } from '@/composables/useMarkdownClipboardImagePaste'

type BlogTemplate = FileDto

const baseurl = import.meta.env.VITE_API
const router = useRouter()
const fileApi = new FileApi(apiConfiguration)
const categoryApi = new CategoryApi(apiConfiguration)
const categories = ref<CategoryDto[]>([])
const fileStore = useFileStore()
const newArticleDraftKey = 'aqlife:new-blog-draft'
const DRAFT_TTL_MS = 7 * 24 * 60 * 60 * 1000
const articleBaselineContent = ref('')
const articleDirty = computed(() => creatingArticle.value && (articleDraft.title.trim().length > 0 || draft.content !== articleBaselineContent.value))
async function getDirectFileUrl(uid: string, scope: FileScope): Promise<string | undefined> {
  const basePath = apiConfiguration.basePath.replace(/\/+$/, '')
  const headers = new Headers()
  const token = tokenStore.get()
  if (token) headers.set('Authorization', token.startsWith('Bearer ') ? token : `Bearer ${token}`)
  try {
    const response = await fetch(`${basePath}/api/File/access?uid=${encodeURIComponent(uid)}&scope=${encodeURIComponent(String(scope))}`, {
      headers,
      credentials: 'include',
    })
    if (!response.ok) return undefined
    const result = await response.json() as { url?: string }
    return result.url
  } catch {
    return undefined
  }
}

const markdownFileResolver = {
  async getFile(uid: string): Promise<FileDto | undefined> {
    const image = await fileApi.apiFileGet({ uID: uid, scope: FileScope.Image })
    if (image.items?.[0]) return image.items[0]
    const video = await fileApi.apiFileGet({ uID: uid, scope: FileScope.Video })
    return video.items?.[0]
  },
  async getPreviewUrl(uid: string): Promise<string | undefined> {
    return getDirectFileUrl(uid, FileScope.Image)
  },
  async getVideoUrl(uid: string): Promise<string | undefined> {
    return getDirectFileUrl(uid, FileScope.Video)
  },
}

const templates = ref<BlogTemplate[]>([])
const leftPanelView = ref<'templates' | 'toc'>('templates')
const resourcePickerVisible = ref(false)
const resourceScope = ref<'image' | 'video'>('image')
const selectedImageIds = ref<string[]>([])
const selectedVideoIds = ref<string[]>([])

const selectedCreateType = ref<'new-article' | 'new-template'>('new-article')
const selectedTemplate = ref<BlogTemplate>()
const selectedTemplateContent = ref('')
const editing = ref(false)
const creatingTemplate = ref(false)
const templateDraft = reactive({
  name: '',
  categoryId: '',
})
const templateTags = ref<TagDto[]>([])
const saving = ref(false)
const loading = ref(false)
const creatingArticle = ref(false)
const creatingArticleBusy = ref(false)
const articleUsesTemplate = ref(true)

const articleDraft = reactive<{
  title: string
  categoryId: string
}>({
  title: '',
  categoryId: '',
})

const draft = reactive({
  content: '',
})

const tableOfContents = computed(() => {
  const entries: Array<{ title: string; level: number; line: number }> = []
  draft.content.split('\n').forEach((line, index) => {
    const match = /^(#{1,6})\s+(.+?)\s*$/.exec(line)
    if (match) entries.push({ title: match[2], level: match[1].length, line: index + 1 })
  })
  return entries
})

const markdownEditorContainer = ref<HTMLElement>()
let markdownEditor: monaco.editor.IStandaloneCodeEditor | undefined
const markdownEditable = computed(() => creatingTemplate.value || editing.value || creatingArticle.value)
const { uploading: imageUploading, onPaste: onMarkdownPaste } = useMarkdownClipboardImagePaste({
  getEditor: () => markdownEditor,
  isEnabled: () => markdownEditable.value,
  uploadFiles: async files => {
    const uids = await uploadFilesDirect(
      files,
      {},
      file => fileApi.apiFileUploadPost({ file }),
    )
    return uids
  },
})

watch([() => draft.content, () => articleDraft.title], () => {
  if (!articleDirty.value) return
  try {
    localStorage.setItem(newArticleDraftKey, JSON.stringify({ title: articleDraft.title, content: draft.content, savedAt: Date.now() }))
  } catch { /* Storage may be unavailable or full. */ }
}, { flush: 'sync' })

watch(() => draft.content, content => {
  if (markdownEditor && markdownEditor.getValue() !== content) {
    markdownEditor.setValue(content)
  }
})

watch(markdownEditable, editable => {
  markdownEditor?.updateOptions({ readOnly: !editable })
})

onMounted(() => {
  window.addEventListener('beforeunload', warnBeforeUnload)
  if (!markdownEditorContainer.value) return

  markdownEditor = monaco.editor.create(markdownEditorContainer.value, {
    value: draft.content,
    language: 'markdown',
    theme: 'vs',
    fontFamily: 'Cascadia Code PL',
    automaticLayout: true,
    minimap: { enabled: false },
    wordWrap: 'on',
    fontSize: 14,
    readOnly: !markdownEditable.value,
  })

  markdownEditor.onDidChangeModelContent(() => {
    const content = markdownEditor?.getValue()
    if (content !== undefined && draft.content !== content) draft.content = content
  })

  markdownEditorContainer.value.addEventListener('paste', onMarkdownPaste, true)
})

onBeforeUnmount(() => {
  markdownEditorContainer.value?.removeEventListener('paste', onMarkdownPaste, true)
  window.removeEventListener('beforeunload', warnBeforeUnload)
  markdownEditor?.dispose()
})
const markdownRenderRef = ref<{ loading: boolean } | null>(null)

const templateDirty = computed(() =>
  draft.content !== selectedTemplateContent.value ||
  templateDraft.categoryId !== (selectedTemplate.value?.category?.uid ?? '') ||
  !sameTagSelection(templateTags.value, selectedTemplate.value?.tags ?? []),
)
const canSaveNewTemplate = computed(() => Boolean(templateDraft.name.trim() && draft.content.trim()))
const bodyLines = computed(() => draft.content.split('\n'))


async function loadTemplates(selectUid?: string) {
  fileStore.clearCache()
  await fileStore.fetchAllFiles(fileApi, FileScope.Template)

  templates.value = fileStore.fileList.filter(item => item.isTemplate)

  if (!templates.value.length) {
    selectedTemplate.value = undefined
    selectedTemplateContent.value = ''
    templateTags.value = []
    draft.content = ''
    return
  }

  const uid =
    selectUid && templates.value.some(item => item.uid === selectUid)
      ? selectUid
      : selectedTemplate.value?.uid && templates.value.some(item => item.uid === selectedTemplate.value?.uid)
        ? selectedTemplate.value.uid
        : templates.value[0].uid

  if (uid) await selectTemplate(uid)
}

async function selectTemplate(uid: string) {
  const metadata = templates.value.find(item => item.uid === uid)
  if (!metadata?.uid) return

  loading.value = true
  try {
    const directUrl = await getDirectFileUrl(metadata.uid, FileScope.Template)
    let content: string
    if (directUrl) {
      const response = await fetch(directUrl)
      if (!response.ok) throw new Error('模板加载失败（HTTP ' + response.status + '）')
      content = await response.text()
    } else {
      const response = await fileApi.apiFilePreviewGetRaw({ uID: metadata.uid, isTemplate: true })
      if (response.raw.status !== 200) {
        throw new Error('模板加载失败（HTTP ' + response.raw.status + '）')
      }
      content = await response.raw.text()
    }
    selectedTemplate.value = metadata
    selectedTemplateContent.value = content
    templateTags.value = [...(metadata.tags ?? [])]
    templateDraft.categoryId = metadata.category?.uid ?? ''
    draft.content = content
    if (creatingArticle.value) {
      articleUsesTemplate.value = true
      articleDraft.categoryId = metadata.category?.uid ?? ''
      articleBaselineContent.value = content
    }
    editing.value = false
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '模板加载失败')
  } finally {
    loading.value = false
  }
}

function startCreatingTemplate() {
  leftPanelView.value = 'toc'
  creatingArticle.value = false
  articleDraft.title = ''
  articleDraft.categoryId = ''
  editing.value = false
  selectedTemplate.value = undefined
  selectedTemplateContent.value = ''
  editing.value = false
  creatingTemplate.value = true
  templateDraft.name = ''
  templateTags.value = []
  templateDraft.categoryId = ''
  draft.content = '# {{title}}\n\n'

}

function cancelCreatingTemplate() {
  leftPanelView.value = 'templates'
  creatingTemplate.value = false
  templateDraft.name = ''
  templateTags.value = []
  templateDraft.categoryId = ''
  draft.content = ''
  if (templates.value[0]?.uid) {
    void selectTemplate(templates.value[0].uid)
  }
}

async function startEditingTemplate(template: BlogTemplate) {
  if (selectedTemplate.value?.uid !== template.uid) {
    await selectTemplate(template.uid!)
  }

  creatingTemplate.value = false
  editing.value = true
}

function cancelEditing() {
  draft.content = selectedTemplateContent.value
  templateTags.value = [...(selectedTemplate.value?.tags ?? [])]
  templateDraft.categoryId = selectedTemplate.value?.category?.uid ?? ''
  editing.value = false
}

async function saveNewTemplate() {
  if (!canSaveNewTemplate.value || saving.value) return

  const name = sanitizeFileName(templateDraft.name) + '.md'

  saving.value = true
  try {
    const resolvedContent = draft.content
    const contentFile = new File([resolvedContent], name, { type: 'text/markdown' })
    const uid = await uploadFileDirect(
      contentFile,
      { isTemplate: true, categoryId: templateDraft.categoryId || undefined },
      () => fileApi.apiFileUploadPost({ isTemplate: true, categoryId: templateDraft.categoryId || undefined, file: contentFile }),
    )
    if (!uid) throw new Error('模板创建失败')



    creatingTemplate.value = false
    templateDraft.name = ''
    templateDraft.categoryId = ''
    draft.content = resolvedContent
    await loadTemplates(uid)
    notify.success('模板已创建')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '模板创建失败')
  } finally {
    saving.value = false
  }
}

async function saveTemplate() {
  const current = selectedTemplate.value
  if (!current?.uid || !templateDirty.value || saving.value) return

  saving.value = true
  try {
    let updated = current
    let resolvedContent = draft.content

    if (draft.content !== selectedTemplateContent.value) {
      resolvedContent = draft.content
      const fileName = (current.fileName || 'template') + (current.fileType || '.md')
      const contentFile = new File([resolvedContent], fileName, { type: 'text/markdown' })

      updated = await new FileContentUpdateWorkflow(
        current,
        contentFile,
        fileApi,
        fileStore,
        true,
      ).run()
    }

    if (templateDraft.categoryId !== (current.category?.uid ?? '')) {
      await fileApi.apiFileCategoryPatch({
        updateFileCategoryCommand: { uid: current.uid, categoryId: templateDraft.categoryId || null },
      })
      updated = (await fileApi.apiFileGet({ uID: current.uid, scope: FileScope.Template })).items?.[0] ?? updated
    }

    const tagUids = templateTags.value
      .map(tag => tag.uid)
      .filter((tagUid): tagUid is string => Boolean(tagUid))
    if (!sameTagSelection(templateTags.value, current.tags ?? [])) {
      await fileApi.apiFileTagPatch({
        updateFileTagCommand: { uid: current.uid, tags: tagUids },
      })
      updated = (await fileApi.apiFileGet({ uID: current.uid, scope: FileScope.Template })).items?.[0] ?? updated
    }

    selectedTemplate.value = updated
    draft.content = resolvedContent
    selectedTemplateContent.value = resolvedContent
    templateTags.value = [...(updated.tags ?? templateTags.value)]
    templates.value = templates.value.map(item => item.uid === updated.uid ? updated : item)
    editing.value = false
    notify.success('模板已保存')
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '模板保存失败')
  } finally {
    saving.value = false
  }
}

async function deleteTemplate(template: BlogTemplate) {
  if (!template.uid) return

  try {
    await ElMessageBox.confirm(
      '确定删除「' + (template.fileName || '未命名模板') + '」吗？删除后无法继续用于创建博文。',
      '删除模板',
      {
        confirmButtonText: '删除',
        cancelButtonText: '取消',
        type: 'warning',
      },
    )

    loading.value = true
    await new FileDeleteWorkflow(template, fileApi, fileStore).run()
    templates.value = templates.value.filter(item => item.uid !== template.uid)

    if (selectedTemplate.value?.uid === template.uid) {
      selectedTemplate.value = undefined
      selectedTemplateContent.value = ''
      draft.content = ''
      editing.value = false

      if (templates.value[0]?.uid) {
        await selectTemplate(templates.value[0].uid)
      }
    }

    notify.success('模板已删除')
  } catch (error) {
    if (error === 'cancel' || error === 'close') return
    notify.error(error instanceof Error ? error.message : '模板删除失败')
  } finally {
    loading.value = false
  }
}

async function restoreNewArticleDraft() {
  try {
    const raw = localStorage.getItem(newArticleDraftKey)
    if (!raw) return
    const saved = JSON.parse(raw) as { title?: string; content?: string; savedAt?: number }
    if (!saved.savedAt || Date.now() - saved.savedAt > DRAFT_TTL_MS || !saved.content || (saved.content === articleBaselineContent.value && !saved.title)) {
      localStorage.removeItem(newArticleDraftKey)
      return
    }
    try {
      await ElMessageBox.confirm('发现 7 天内保存的本地未提交博文，是否恢复？', '恢复博文草稿', { confirmButtonText: '恢复草稿', cancelButtonText: '不恢复', type: 'info' })
      articleDraft.title = saved.title ?? ''
      draft.content = saved.content
      markdownEditor?.setValue(saved.content)
      notify.success('已恢复本地博文草稿')
      if (saved.content.includes('pending-video:')) notify.warning('草稿中有尚未上传的视频占位符；浏览器未保存视频文件，请删除该占位行，再通过“引用资源”选择已有视频。')
    } catch { localStorage.removeItem(newArticleDraftKey) }
  } catch { /* Ignore unavailable or malformed local drafts. */ }
}

function warnBeforeUnload(event: BeforeUnloadEvent) {
  if (!articleDirty.value) return
  event.preventDefault()
  event.returnValue = ''
}

function sameTagSelection(left: TagDto[], right: TagDto[]): boolean {
  const leftUids = left.map(tag => tag.uid).filter((uid): uid is string => Boolean(uid)).sort()
  const rightUids = right.map(tag => tag.uid).filter((uid): uid is string => Boolean(uid)).sort()
  return leftUids.length === rightUids.length && leftUids.every((uid, index) => uid === rightUids[index])
}

function sanitizeFileName(value: string) {
  const normalized = value
    .trim()
    .replace(/[\\/:*?"<>|]/g, '-')
    .slice(0, 64)

  return normalized || '未命名文章'
}


function formatTemplateUpdatedAt(value?: string | null) {
  if (!value) return '暂无记录'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return '暂无记录'
  return date.toLocaleString(undefined, { year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit' })
}
function navigateToHeading(heading: { line: number }) {
  if (!markdownEditor) return
  markdownEditor.revealLineInCenter(heading.line)
  markdownEditor.setPosition({ lineNumber: heading.line, column: 1 })
  markdownEditor.focus()
}
function openResourcePicker() {
  selectedImageIds.value = []
  selectedVideoIds.value = []
  resourcePickerVisible.value = true
}
function updateResourceSelection(ids: string[]) {
  if (resourceScope.value === 'image') selectedImageIds.value = ids
  else selectedVideoIds.value = ids
}
function handleResourcePickerVisibility(visible: boolean) {
  resourcePickerVisible.value = visible
  if (visible) return
  const snippets = [...selectedImageIds.value.map(uid => `![未命名图像](${uid})`), ...selectedVideoIds.value.map(uid => `![视频](${uid})`)]
  const selection = markdownEditor?.getSelection()
  if (snippets.length && selection && markdownEditor?.getModel()) {
    markdownEditor.executeEdits('insert-resource-reference', [{ range: selection, text: snippets.join('\n') + '\n', forceMoveMarkers: true }])
    markdownEditor.focus()
  }
  selectedImageIds.value = []
  selectedVideoIds.value = []
}
async function startArticleFromTemplate(template: BlogTemplate) {
  if (!template.uid) return
  if (selectedTemplate.value?.uid !== template.uid) await selectTemplate(template.uid)
  if (selectedTemplate.value?.uid === template.uid) startCreatingArticle()
}
function handleAddCommand(command: string) {
  if (command === 'new-template' || command === 'new-article') {
    selectedCreateType.value = command
  }
}

function createSelectedType() {
  if (selectedCreateType.value === 'new-template') {
    startCreatingTemplate()
    return
  }
  startCreatingArticleWithoutTemplate()
}
function startCreatingArticle() {
  leftPanelView.value = 'toc'
  const template = selectedTemplate.value
  if (!template?.uid || !selectedTemplateContent.value) return

  creatingTemplate.value = false
  editing.value = false
  draft.content = selectedTemplateContent.value
  articleUsesTemplate.value = true
  creatingArticle.value = true
  articleDraft.title = ''
  articleDraft.categoryId = template.category?.uid ?? ''
  articleBaselineContent.value = draft.content
  void restoreNewArticleDraft()
}

function startCreatingArticleWithoutTemplate() {
  leftPanelView.value = 'toc'
  creatingTemplate.value = false
  editing.value = false
  articleUsesTemplate.value = false
  creatingArticle.value = true
  articleDraft.title = ''
  draft.content = '# {{title}}\n\n'
  articleBaselineContent.value = draft.content
  void restoreNewArticleDraft()
}

function cancelCreatingArticle() {
  leftPanelView.value = 'templates'
  creatingArticle.value = false
  creatingArticleBusy.value = false
  articleUsesTemplate.value = true
  articleDraft.title = ''
  draft.content = selectedTemplate.value ? selectedTemplateContent.value : ''
}

async function createArticle() {
  const template = articleUsesTemplate.value ? selectedTemplate.value : undefined
  const title = articleDraft.title.trim()

  if ((articleUsesTemplate.value && !template?.uid) || !draft.content || !title || creatingArticleBusy.value) return

  const fileName = sanitizeFileName(title) + '.md'

  creatingArticleBusy.value = true
  loading.value = true

  try {
    if (draft.content.includes('pending-video:')) throw new Error('草稿中仍有未完成的视频占位符，请删除该占位行，再通过“引用资源”选择已有视频后保存。')
    const resolvedContent = draft.content.replaceAll('{{title}}', title)
    const uid = await fileApi.apiFileUploadPost({
      isTemplate: false,
      categoryId: articleDraft.categoryId || undefined,
      file: new File([resolvedContent], fileName, { type: 'text/markdown' }),
    })
    if (!uid) throw new Error('博文创建失败')

    let article = (await fileApi.apiFileGet({ uID: uid })).items?.[0]
    if (!article) throw new Error('博文创建后无法读取文件')



    article = (await fileApi.apiFileGet({ uID: uid })).items?.[0] ?? article
    creatingArticle.value = false
    localStorage.removeItem(newArticleDraftKey)
    draft.content = resolvedContent
    notify.success('博文已创建')
    await router.push('/file/' + uid)
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '博文创建失败')
  } finally {
    creatingArticleBusy.value = false
    loading.value = false
  }
}

async function loadCategories() {
  try {
    const result = await categoryApi.apiCategoryGet({ searchType: CategoryQueryType.File, page: 1, pageSize: 200 })
    categories.value = result.items ?? []
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '分类加载失败')
  }
}

onBeforeMount(async () => {
  try {
    loading.value = true
    await Promise.all([loadTemplates(), loadCategories()])
  } catch (error) {
    notify.error(error instanceof Error ? error.message : '模板列表加载失败')
  } finally {
    loading.value = false
  }
})
</script>

<style scoped>
.create-actions { display:flex; align-items:center; }
.create-button-group { display:inline-flex; align-items:center; }
.create-button-group > :deep(.el-button) { margin:0; border-top-right-radius:0; border-bottom-right-radius:0; }
.create-button-group :deep(.el-dropdown .el-button) { margin-left:-1px; border-top-left-radius:0; border-bottom-left-radius:0; }
.template-view { min-height: 0; height: 100%; display: flex; flex-direction: column; overflow: hidden; background: var(--mgs-bg); }
.workspace-container { flex:1; min-height:0; display:flex; padding-bottom:24px; }
.workspace { min-height: 0; flex: 1; display: grid; grid-template-columns: 280px minmax(0, 1fr); padding: 0; gap: 18px; }
.template-panel { min-height: 0; display: flex; flex-direction: column; border: 1px solid var(--mgs-border); border-radius: var(--mgs-radius); background: var(--mgs-surface); overflow: hidden; }
.panel-title { display: flex; align-items: center; justify-content: space-between; padding: 16px; border-bottom: 1px solid var(--mgs-border); }
.title { font-size: 15px; font-weight: 650; }
.subtitle { margin-top: 4px; color: var(--mgs-muted); font-size: 12px; }
.template-list { flex: 1; min-height: 0; overflow: auto; padding: 8px; }
 .template-card { position:relative; width:100%; display:flex; flex-direction:column; gap:10px; padding:12px; margin-bottom:8px; text-align:left; border:1px solid transparent; border-radius:8px; background:transparent; cursor:pointer; }
.template-card-main { width:100%; min-width:0; display:flex; align-items:flex-start; gap:12px; }
.template-card:hover { background: var(--mgs-surface-soft); }
.template-card.active { border-color: #b9c9f7; background: var(--mgs-accent-soft); }
.template-icon { width: 38px; height: 38px; flex: 0 0 38px; display: grid; place-items: center; border-radius: 7px; background: var(--mgs-surface-soft); color: var(--mgs-accent); font-weight: 700; font-family: monospace; }
.template-info { flex:1; min-width:0; }
.template-name { color: var(--mgs-text); font-size: 14px; font-weight: 600; }
.template-description { margin-top: 4px; color: var(--mgs-muted); font-size: 12px; line-height: 1.5; }
.template-card-actions { width:100%; display:flex; align-items:center; justify-content:flex-end; gap:4px; padding-top:7px; border-top:1px solid var(--mgs-border); opacity:0; transition:opacity .15s ease; }
.template-card-actions :deep(.el-button) { margin:0; }
.template-card:hover .template-card-actions, .template-card:focus-within .template-card-actions { opacity:1; }
.panel-view-switch { padding:8px 12px 0; }
.panel-view-switch :deep(.el-segmented) { width:100%; }
.chapter-list { flex:1; min-height:0; overflow:auto; padding:8px; }
.chapter-item { width:100%; min-height:34px; display:flex; align-items:center; gap:8px; border:0; border-radius:6px; background:transparent; color:var(--mgs-secondary); text-align:left; cursor:pointer; font-size:12px; }
.chapter-item:hover { background:var(--mgs-surface-soft); color:var(--mgs-accent); }
.chapter-level { width:16px; height:16px; display:grid; place-items:center; flex:0 0 16px; border-radius:4px; background:var(--mgs-surface-soft); color:var(--mgs-muted); font-size:10px; }
.chapter-empty { padding:18px 10px; color:var(--mgs-muted); font-size:12px; text-align:center; }
.panel-tip { display: flex; gap: 7px; padding: 12px 14px; color: var(--mgs-muted); font-size: 12px; line-height: 1.5; border-top: 1px solid var(--mgs-border); }
.editor-panel { min-width: 0; min-height: 0; display: flex; flex-direction: column; padding: 0; }
.template-toolbar { min-height: 64px; display: flex; align-items: center; justify-content: space-between; gap: 16px; }
.selected-template-name { font-size: 16px; font-weight: 650; }
.selected-template-state { margin-top: 4px; color: var(--mgs-muted); font-size: 12px; }
.template-toolbar-actions { display: flex; align-items: center; gap: 8px; }
.meta-form { flex: 0 0 auto; }
.template-meta-form { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px; }
.template-meta-form :deep(.el-form-item) { margin-bottom: 12px; }
.form-row { display: grid; grid-template-columns: minmax(0, 1.7fr) minmax(240px, 1fr); gap: 14px; }
.article-form .form-row { grid-template-columns: minmax(0, 1.4fr) minmax(240px, 1fr); }
.meta-form :deep(.el-form-item) { margin-bottom: 12px; }
.sheet { min-height: 0; flex: 1; display: flex; flex-direction: column; overflow: hidden; border: 1px solid var(--mgs-border); border-radius: var(--mgs-radius); background: var(--mgs-surface); box-shadow: var(--mgs-shadow); }
.sheet-toolbar { display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr); flex: 0 0 34px; border-bottom: 1px solid var(--mgs-border); background: var(--mgs-surface-soft); }
.sheet-body { min-height: 0; flex: 1; display: grid; grid-template-columns: minmax(0, 1fr) minmax(0, 1fr); }
.sheet-cell { display: flex; align-items: center; padding: 0 10px; border-right: 1px solid var(--mgs-border); color: var(--mgs-muted); font-size: 12px; }
.markdown-editor { min-width: 0; min-height: 0; overflow: hidden; border-right: 1px solid var(--mgs-border); }
.render { min-width: 0; min-height: 0; overflow: auto; padding: 18px 24px 32px; background: var(--mgs-surface); }
.status-bar { height: 30px; flex: 0 0 30px; display: flex; align-items: center; gap: 18px; color: var(--mgs-muted); font-size: 12px; }
.status-bar span:last-child { margin-left: auto; }
.status-ready { color: var(--mgs-success); }
.status-editing { color: var(--mgs-accent); }
@media (max-width: 900px) {
  .workspace { grid-template-columns: 220px minmax(0, 1fr); padding: 0 16px 16px; }
  .sheet-toolbar, .sheet-body { grid-template-columns: minmax(0, 1fr); }
  .render, .preview-heading { display: none; }
}
</style>
