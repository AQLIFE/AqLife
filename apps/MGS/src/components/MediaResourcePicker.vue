<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { ElButton, ElDialog, ElEmpty, ElMessage, ElSegmented, ElUpload, type UploadFile } from 'element-plus'
import { FileApi, FileScope, type FileDto } from '@/api'
import { apiConfiguration } from '@/services/api'
import { tokenStore } from '@aqlife/api-client'
import { Upload } from '@element-plus/icons-vue'
import { uploadFileDirect } from '@/utils/directFileUpload'

const props = withDefaults(defineProps<{
  modelValue: string[]
  visible: boolean
  scope?: 'image' | 'video'
  allowVideo?: boolean
  allowUpload?: boolean
  title?: string
}>(), {
  scope: 'image',
  allowVideo: true,
  allowUpload: false,
  title: '选择资源',
})
const emit = defineEmits<{
  'update:modelValue': [value: string[]]
  'update:visible': [value: boolean]
  'update:scope': [value: 'image' | 'video']
}>()

const fileApi = new FileApi(apiConfiguration)
const files = ref<FileDto[]>([])
const previews = ref<Record<string, string>>({})
const videoUrls = ref<Record<string, string>>({})
const loading = ref(false)
const scope = computed({ get: () => props.scope, set: value => emit('update:scope', value) })
const quickUploading = ref(false)
const options = [
  { label: '图片', value: 'image' },
  { label: '视频', value: 'video' },
]
const selected = (uid?: string) => Boolean(uid && props.modelValue.includes(uid))

function updateSelection(uid: string) {
  if (!uid) return
  emit('update:modelValue', selected(uid)
    ? props.modelValue.filter(value => value !== uid)
    : [...props.modelValue, uid])
}

async function getVideoUrl(uid: string): Promise<string | undefined> {
  const basePath = apiConfiguration.basePath.replace(/\\/+$/, '')
  const headers = new Headers()
  const token = tokenStore.get()
  if (token) headers.set('Authorization', token.startsWith('Bearer ') ? token : `Bearer ${token}`)
  try {
    const response = await fetch(`${basePath}/api/File/access?uid=${encodeURIComponent(uid)}&scope=${encodeURIComponent(String(FileScope.Video))}`, {
      headers, credentials: 'include',
    })
    if (!response.ok) return undefined
    return (await response.json() as { url?: string }).url
  } catch {
    return undefined
  }
}

async function loadResources() {
  loading.value = true
  try {
    const fileScope = scope.value === 'image' ? FileScope.Image : FileScope.Video
    const result = await fileApi.apiFileGet({ page: 1, pageSize: 100, scope: fileScope })
    files.value = result.items ?? []
    await Promise.all(files.value.map(async file => {
      const uid = file.uid
      if (!uid) return
      if (scope.value === 'image' && !previews.value[uid]) {
        try {
          const blob = await fileApi.apiFilePreviewGet({ uID: uid })
          previews.value[uid] = URL.createObjectURL(blob)
        } catch { /* The resource remains selectable without a thumbnail. */ }
      }
      if (scope.value === 'video' && !videoUrls.value[uid]) {
        const url = await getVideoUrl(uid)
        if (url) videoUrls.value[uid] = url
      }
    }))
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '资源加载失败')
  } finally {
    loading.value = false
  }
}

async function handleQuickUpload(uploadFile: UploadFile) {
  const raw = uploadFile.raw
  if (!raw || quickUploading.value || !props.allowUpload) return
  if (!raw.type.startsWith('image/')) { ElMessage.warning('这里只支持上传图片文件'); return }
  quickUploading.value = true
  try {
    const uid = await uploadFileDirect(raw, {}, () => fileApi.apiFileUploadPost({ file: raw }))
    if (!uid) throw new Error('上传成功，但服务端未返回文件标识')
    const result = await fileApi.apiFileGet({ uID: uid, scope: FileScope.Image })
    const uploaded = result.items?.[0]
    if (!uploaded?.uid) throw new Error('图片已上传，但无法读取文件信息')
    if (!files.value.some(file => file.uid === uid)) files.value.unshift(uploaded)
    emit('update:modelValue', [...props.modelValue, uid])
    const blob = await fileApi.apiFilePreviewGet({ uID: uid })
    previews.value[uid] = URL.createObjectURL(blob)
    ElMessage.success('图片上传成功并已选中')
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '图片上传失败')
  } finally { quickUploading.value = false }
}

function pauseAtFirstFrame(event: Event) {
  const video = event.target as HTMLVideoElement
  video.pause()
  try { video.currentTime = 0 } catch { /* Metadata may not yet be seekable. */ }
}

watch(() => props.visible, visible => {
  if (visible) void loadResources()
})
watch(scope, () => {
  if (props.visible) void loadResources()
})
onBeforeUnmount(() => {
  Object.values(previews.value).forEach(url => URL.revokeObjectURL(url))
})
</script>

<template>
  <ElDialog :model-value="visible" :title="title" width="min(860px, 94vw)" @close="emit('update:visible', false)">
    <div class="resource-picker">
      <div class="picker-toolbar">
        <ElSegmented v-if="allowVideo" v-model="scope" :options="options" />
        <strong v-else>图片素材库</strong>
        <span>{{ scope === 'image' ? '选择图片资源' : '视频仅展示首帧封面，不提供播放' }}</span>
        <ElUpload v-if="allowUpload && scope === 'image'" accept="image/*" :auto-upload="false" :show-file-list="false" :on-change="handleQuickUpload">
          <ElButton type="primary" :icon="Upload" :loading="quickUploading">上传图片</ElButton>
        </ElUpload>
      </div>
      <div class="resource-grid" v-loading="loading">
        <button
          v-for="file in files"
          :key="file.uid"
          type="button"
          class="resource-option"
          :class="{ selected: selected(file.uid) }"
          @click="updateSelection(file.uid ?? '')"
        >
          <div class="resource-preview">
            <img v-if="scope === 'image' && file.uid && previews[file.uid]" :src="previews[file.uid]" :alt="file.fileName ?? '图片预览'">
            <video
              v-else-if="scope === 'video' && file.uid && videoUrls[file.uid]"
              :src="videoUrls[file.uid]"
              muted
              playsinline
              preload="metadata"
              @loadeddata="pauseAtFirstFrame"
            />
            <span v-else>暂无预览</span>
            <span v-if="selected(file.uid)" class="selected-mark">✓</span>
          </div>
          <span class="resource-name">{{ file.fileName || file.uid }}</span>
        </button>
        <ElEmpty v-if="!loading && !files.length" :description="scope === 'image' ? '暂无图片资源' : '暂无视频资源'" />
      </div>
    </div>
    <template #footer>
      <span class="selection-count">已选择 {{ modelValue.length }} 项</span>
      <ElButton @click="emit('update:visible', false)">完成</ElButton>
    </template>
  </ElDialog>
</template>

<style scoped>
.resource-picker { min-height: 180px; }
.picker-toolbar { display:flex; align-items:center; justify-content:space-between; gap:12px; margin-bottom:14px; color:var(--el-text-color-secondary); font-size:12px; }
.resource-grid { display:grid; grid-template-columns:repeat(auto-fill,minmax(132px,1fr)); gap:12px; max-height:56vh; overflow:auto; }
.resource-option { min-width:0; padding:7px; border:1px solid var(--el-border-color); border-radius:8px; background:var(--el-bg-color); cursor:pointer; text-align:left; }
.resource-option:hover { border-color:var(--el-color-primary); }
.resource-option.selected { border:2px solid var(--el-color-primary); padding:6px; background:var(--el-color-primary-light-9); }
.resource-preview { position:relative; height:104px; display:grid; place-items:center; overflow:hidden; border-radius:5px; background:var(--el-fill-color-light); color:var(--el-text-color-placeholder); font-size:12px; }
.resource-preview img,.resource-preview video { width:100%; height:100%; object-fit:cover; }
.selected-mark { position:absolute; top:5px; right:5px; width:22px; height:22px; display:grid; place-items:center; border-radius:50%; background:var(--el-color-primary); color:white; font-weight:700; }
.resource-name { display:block; margin-top:7px; overflow:hidden; text-overflow:ellipsis; white-space:nowrap; font-size:12px; }
.selection-count { float:left; color:var(--el-text-color-secondary); font-size:13px; }
</style>
