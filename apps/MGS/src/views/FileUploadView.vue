<script setup lang="ts">
import { notify } from '@aqlife/ui-shared'
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import {
  ElAlert, ElButton, ElCard, ElIcon, ElMessageBox, ElProgress, ElUpload,
  type UploadFile, type UploadRawFile, type UploadUserFile,
} from 'element-plus'
import {
  ArrowLeft, UploadFilled, VideoCamera, Refresh, VideoPlay, VideoPause,
} from '@element-plus/icons-vue'
import { defaultFilePolicy } from '@aqlife/domain'
import { FileApi, type FileDto, type TagDto } from '@/api'
import { apiConfiguration } from '@/services/api'
import { tokenStore } from '@aqlife/api-client'
import { useFileStore } from '@/stores/useFileStore'
import TagSelect from '@/components/TagSelect.vue'
import CategorySelect from '@/components/CategorySelect.vue'
import MgsPageHeader from '@/components/ui/MgsPageHeader.vue'
import MgsPageContainer from '@/components/ui/MgsPageContainer.vue'
import { getFileFingerprint } from '@/utils/fileFingerprint'
import { uploadFilesDirect } from '@/utils/directFileUpload'

const router = useRouter()
const route = useRoute()
const fileApi = new FileApi(apiConfiguration)
const fileStore = useFileStore()
const isVideoMode = computed(() => route.query.type === 'video')

const fileList = ref<UploadUserFile[]>([])
const videoFileList = ref<UploadUserFile[]>([])
const tags = ref<TagDto[]>([])
const categoryId = ref('')
const uploading = ref(false)
const paused = ref(false)
const progress = ref(0)
const currentChunk = ref(0)
const chunkCount = ref(0)
const missingChunks = ref<number[]>([])
const uploadedBytes = ref(0)
const uploadSpeed = ref(0)
const remainingSeconds = ref<number | null>(null)
const uploadError = ref('')
const sessionId = ref('')
const videoFile = ref<UploadRawFile | null>(null)
const completed = ref(false)
const hashing = ref(false)
const hashProgress = ref(0)
const duplicateFound = ref(false)
const duplicateMessage = ref('')
let pauseRequested = false
let speedWindowStartedAt = 0
let speedWindowBytes = 0

const acceptType = computed(() => defaultFilePolicy.allowedUpload.join(','))
const canCommit = computed(() => fileList.value.length > 0 && !!categoryId.value && !uploading.value)
const videoAccept = '.mp4,.webm'
const fileApiBase = `${apiConfiguration.basePath.replace(/\/+$/, '')}/api/File`
const videoApiBase = `${fileApiBase}/resumable-upload`
const sessionStorageKey = 'mgs-video-upload-session'

interface UploadSession {
  uploadId: string
  fileName: string
  fileSize: number
  categoryId: string
  fingerprint: string
  chunkSize: number
  chunkCount: number
  createdAt?: string
  direct?: boolean
}
interface UploadStatus {
  uploadId: string
  fileSize: number
  categoryId: string
  chunkSize: number
  chunkCount: number
  uploadedChunks: number[]
}

function authHeaders(): HeadersInit {
  const token = tokenStore.get()
  return token ? { Authorization: token.startsWith('Bearer ') ? token : `Bearer ${token}` } : {}
}

async function apiJson<T>(url: string, init: RequestInit = {}): Promise<T> {
  const response = await fetch(url, {
    credentials: 'include',
    ...init,
    headers: { ...authHeaders(), ...(init.headers ?? {}) },
  })
  if (!response.ok) {
    let message = `请求失败（${response.status}）`
    try {
      const body = await response.clone().json() as { error?: string; title?: string }
      message = body.error || body.title || (body as { message?: string }).message || message
    } catch { /* use status fallback */ }
    throw new Error(`${message} [HTTP ${response.status}]`)
  }
  if (response.status === 204) return undefined as T
  return await response.json() as T
}

function goBack() {
  router.push('/file/list')
}

function isVideo(file: File): boolean {
  return /\.(mp4|webm)$/i.test(file.name)
}

function onVideoFileChange(uploadFile: UploadFile) {
  const raw = uploadFile.raw
  if (!raw) return
  if (!isVideo(raw)) {
    videoFileList.value = []
    videoFile.value = null
    notify.warning('仅支持 MP4 和 WebM 视频文件')
    return
  }
  videoFile.value = raw
  categoryId.value = ''
  sessionId.value = ''
  const savedSession = getSavedSession(raw)
  if (savedSession?.categoryId) {
    categoryId.value = savedSession.categoryId
    sessionId.value = savedSession.uploadId
  }
  uploadError.value = ''
  completed.value = false
  hashing.value = false
  hashProgress.value = 0
  duplicateFound.value = false
  duplicateMessage.value = ''
  progress.value = 0
  uploadedBytes.value = 0
  uploadSpeed.value = 0
  remainingSeconds.value = null
  sessionId.value = ''
  currentChunk.value = 0
  chunkCount.value = 0
}

async function removeVideoFile() {
  const file = videoFile.value
  const saved = file ? getSavedSession(file) : null
  if (saved?.direct) {
    try {
      await apiJson<void>(`${videoApiBase}/direct/${saved.uploadId}`, { method: 'DELETE' })
    } catch {
      // The server-side session expiry and R2 lifecycle rule remain the cleanup fallback.
    }
  }
  localStorage.removeItem(sessionStorageKey)
  videoFile.value = null
  videoFileList.value = []
  categoryId.value = ''
  sessionId.value = ''
  uploadError.value = ''
  progress.value = 0
  uploadedBytes.value = 0
  missingChunks.value = []
  chunkCount.value = 0
}

function formatBytes(bytes: number): string {
  if (!Number.isFinite(bytes) || bytes < 0) return '0 B'
  const units = ['B', 'KB', 'MB', 'GB', 'TB']
  let value = bytes
  let unit = 0
  while (value >= 1024 && unit < units.length - 1) {
    value /= 1024
    unit++
  }
  return `${value.toFixed(unit === 0 ? 0 : 1)} ${units[unit]}`
}

const videoFileSize = computed(() => videoFile.value ? formatBytes(videoFile.value.size) : '')
const missingChunksText = computed(() => {
  if (missingChunks.value.length === 0) return '无'
  const shown = missingChunks.value.slice(0, 12).map(index => index + 1).join(', ')
  return missingChunks.value.length > 12 ? shown + ' 等（共 ' + missingChunks.value.length + ' 个）' : shown
})

const remainingText = computed(() => {
  if (remainingSeconds.value == null || !Number.isFinite(remainingSeconds.value)) return '计算中'
  if (remainingSeconds.value < 60) return `约 ${Math.max(1, Math.ceil(remainingSeconds.value))} 秒`
  return `约 ${Math.floor(remainingSeconds.value / 60)} 分 ${Math.ceil(remainingSeconds.value % 60)} 秒`
})

function getSavedSession(file: File): UploadSession | null {
  try {
    const saved = localStorage.getItem(sessionStorageKey)
    if (!saved) return null
    const parsed = JSON.parse(saved) as UploadSession
    return parsed.fileName === file.name && parsed.fileSize === file.size ? parsed : null
  } catch {
    return null
  }
}

function saveSession(session: UploadSession, fingerprint: string) {
  const saved = { ...session, fingerprint }
  sessionId.value = saved.uploadId
  localStorage.setItem(sessionStorageKey, JSON.stringify(saved))
}

async function createOrResumeSession(file: File, fingerprint: string): Promise<{ session: UploadSession; status: UploadStatus }> {
  const saved = getSavedSession(file)
  if (saved?.categoryId && saved.fingerprint === fingerprint && saved.categoryId === categoryId.value) {
    let status: UploadStatus | null = null
    const savedApiBase = saved.direct ? `${videoApiBase}/direct` : videoApiBase
    try {
      status = await apiJson<UploadStatus>(`${savedApiBase}/${saved.uploadId}`)
    } catch {
      localStorage.removeItem(sessionStorageKey)
    }
    if (status) {
      if (status.categoryId !== saved.categoryId) {
        throw new Error('浏览器上传记录与服务端绑定的分类不一致，请重新选择文件并创建上传任务。')
      }
      return { session: saved, status }
    }
  } else if (saved) {
    localStorage.removeItem(sessionStorageKey)
    sessionId.value = ''
  }

  let session: UploadSession
  let direct = true
  try {
    session = await apiJson<UploadSession>(`${videoApiBase}/direct`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ fileName: file.name, fileSize: file.size, categoryId: categoryId.value, chunkSize: 16 * 1024 * 1024 }),
    })
  } catch (error) {
    if (!(error instanceof Error) || !error.message.includes('HTTP 501')) throw error
    direct = false
    session = await apiJson<UploadSession>(videoApiBase, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ fileName: file.name, fileSize: file.size, categoryId: categoryId.value, chunkSize: 4 * 1024 * 1024 }),
    })
  }

  session = { ...session, direct }
  saveSession(session, fingerprint)
  const statusApiBase = direct ? `${videoApiBase}/direct` : videoApiBase
  const status = await apiJson<UploadStatus>(`${statusApiBase}/${session.uploadId}`)
  return { session: { ...session, fingerprint }, status }
}

function uploadDirectPart(url: string, chunk: Blob, onProgress: (loaded: number) => void): Promise<void> {
  return new Promise((resolve, reject) => {
    const xhr = new XMLHttpRequest()
    xhr.open('PUT', url)
    // The presigned URL is the authorization; never send API cookies or bearer tokens to R2.
    xhr.withCredentials = false
    xhr.upload.onprogress = event => {
      if (event.lengthComputable) onProgress(event.loaded)
    }
    xhr.onload = () => {
      if (xhr.status >= 200 && xhr.status < 300) resolve()
      else reject(new Error(`R2 分片上传失败（HTTP ${xhr.status}）`))
    }
    xhr.onerror = () => reject(new Error('R2 网络连接中断，查询服务端分片状态后可继续上传'))
    xhr.onabort = () => reject(new Error('R2 分片上传请求已中断'))
    xhr.send(chunk)
  })
}

function uploadChunk(url: string, chunk: Blob, onProgress: (loaded: number) => void): Promise<void> {
  return new Promise((resolve, reject) => {
    const xhr = new XMLHttpRequest()
    xhr.open('PUT', url)
    xhr.withCredentials = true
    const token = tokenStore.get()
    if (token) xhr.setRequestHeader('Authorization', token.startsWith('Bearer ') ? token : `Bearer ${token}`)
    xhr.upload.onprogress = event => {
      if (event.lengthComputable) onProgress(event.loaded)
    }
    xhr.onload = () => {
      if (xhr.status >= 200 && xhr.status < 300) resolve()
      else {
        let message = `分片上传失败（${xhr.status}）`
        try {
          const body = JSON.parse(xhr.responseText) as { error?: string; title?: string }
          message = body.error || body.title || message
        } catch { /* keep fallback */ }
        reject(new Error(message))
      }
    }
    xhr.onerror = () => {
      reject(new Error('网络连接中断，查询服务端状态后可继续上传'))
    }
    xhr.onabort = () => {
      reject(new Error('上传请求已中断'))
    }
    const form = new FormData()
    form.append('chunk', chunk, 'chunk.part')
    xhr.send(form)
  })
}

function updateSpeed(loaded: number, chunkBaseBytes: number) {
  const now = Date.now()
  if (!speedWindowStartedAt) {
    speedWindowStartedAt = now
    speedWindowBytes = loaded
    return
  }
  const elapsed = (now - speedWindowStartedAt) / 1000
  if (elapsed >= 0.75) {
    uploadSpeed.value = Math.max(0, (loaded - speedWindowBytes) / elapsed)
    speedWindowStartedAt = now
    speedWindowBytes = loaded
  }
  const effectiveBytes = Math.min(videoFile.value?.size ?? 0, chunkBaseBytes + loaded)
  uploadedBytes.value = Math.max(uploadedBytes.value, effectiveBytes)
  progress.value = videoFile.value?.size ? Math.min(100, effectiveBytes / videoFile.value.size * 100) : 0
  remainingSeconds.value = uploadSpeed.value > 0 && videoFile.value
    ? Math.max(0, (videoFile.value.size - effectiveBytes) / uploadSpeed.value)
    : null
}

async function startVideoUpload() {
  const file = videoFile.value
  if (!file || uploading.value || completed.value) return
  if (!isVideo(file)) {
    notify.warning('仅支持 MP4 和 WebM 视频文件')
    return
  }
  if (!categoryId.value) {
    notify.warning('请先选择视频分类')
    return
  }

  uploading.value = true
  paused.value = false
  pauseRequested = false
  uploadError.value = ''
  speedWindowStartedAt = 0
  speedWindowBytes = 0

  try {
    hashing.value = true
    hashProgress.value = 0
    const fingerprint = await getFileFingerprint(file, percent => { hashProgress.value = percent })
    hashing.value = false

    const hashCheck = await apiJson<{
      isDuplicate: boolean
      existingFile: { uid: string; fileName: string; fileSize: number; uploadTime: string } | null
    }>(`${fileApiBase}/hash/check`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ hash: fingerprint.sha256 }),
    })
    if (hashCheck.isDuplicate && hashCheck.existingFile) {
      duplicateFound.value = true
      duplicateMessage.value = `内容相同的文件已存在：${hashCheck.existingFile.fileName}（${formatBytes(hashCheck.existingFile.fileSize)}）`
      await ElMessageBox.alert(
        `检测到重复文件，已取消本次上传。\n\n${duplicateMessage.value}`,
        '无需重复上传',
        { type: 'warning', confirmButtonText: '知道了' },
      )
      return
    }

    const { session, status: initialStatus } = await createOrResumeSession(file, fingerprint.sha256)
    saveSession(session, fingerprint.sha256)
    chunkCount.value = session.chunkCount
    const uploaded = new Set(initialStatus.uploadedChunks)
    missingChunks.value = Array.from({ length: session.chunkCount }, (_, index) => index)
      .filter(index => !uploaded.has(index))
    const totalUploadedBytes = () => {
      let bytes = 0
      for (const index of uploaded) {
        bytes += Math.min(session.chunkSize, file.size - index * session.chunkSize)
      }
      return bytes
    }
    uploadedBytes.value = totalUploadedBytes()
    progress.value = Math.min(100, uploadedBytes.value / file.size * 100)

    for (let index = 0; index < session.chunkCount; index++) {
      if (uploaded.has(index)) {
        currentChunk.value = index + 1
        continue
      }
      if (pauseRequested) break

      currentChunk.value = index + 1
      const start = index * session.chunkSize
      const end = Math.min(file.size, start + session.chunkSize)
      const chunk = file.slice(start, end)
      const baseBytes = totalUploadedBytes()
      if (session.direct) {
        const part = await apiJson<{ url: string }>(
          `${videoApiBase}/direct/${session.uploadId}/parts/${index}/url`,
        )
        await uploadDirectPart(part.url, chunk, loaded => updateSpeed(loaded, baseBytes))
      } else {
        await uploadChunk(`${videoApiBase}/${session.uploadId}/chunks/${index}`, chunk, loaded => {
          updateSpeed(loaded, baseBytes)
        })
      }
      uploaded.add(index)
      missingChunks.value = missingChunks.value.filter(missingIndex => missingIndex !== index)
      uploadedBytes.value = totalUploadedBytes()
      progress.value = Math.min(100, uploadedBytes.value / file.size * 100)
    }

    if (pauseRequested) {
      paused.value = true
      notify.info('已暂停；再次点击“继续上传”即可从已完成分片处恢复')
      return
    }

    if (uploaded.size !== session.chunkCount) {
      throw new Error('仍有分片未上传，请继续重试')
    }

    uploadError.value = ''
    remainingSeconds.value = 0
    progress.value = 100
    uploadedBytes.value = file.size
    void ElMessageBox({
      title: '正在验证视频',
      message: '视频数据已全部上传，服务器正在验证并保存文件。文件越大，处理时间可能越长，请稍候；上传成功后将自动返回文件管理界面。',
      type: 'info',
      showConfirmButton: false,
      showCancelButton: false,
      showClose: false,
      closeOnClickModal: false,
      closeOnPressEscape: false,
    }).catch(() => {})
    const completeUrl = session.direct
      ? `${videoApiBase}/direct/${session.uploadId}/complete`
      : `${videoApiBase}/${session.uploadId}/complete`
    const ids = await apiJson<string>(completeUrl, { method: 'POST' })
    const innerTags = tags.value.map(tag => tag.uid).filter((uid): uid is string => !!uid)
    const updatedIds = await Promise.all([ids].map(async uid => {
      const finalUid = innerTags.length
        ? await fileApi.apiFileTagPatch({ updateFileTagCommand: { uid, tags: innerTags } })
        : uid
      const result = await fileApi.apiFileGet({ uID: finalUid })
      return result.items ?? []
    }))
    const uploadedFiles = updatedIds.flat() as FileDto[]
    uploadedFiles.forEach(dto => fileStore.upsertFile(dto))
    localStorage.removeItem(sessionStorageKey)
    completed.value = true
    ElMessageBox.close()
    notify.success('视频上传完成')
    router.push('/file/list')
  } catch (error) {
    hashing.value = false
    ElMessageBox.close()
    uploadError.value = error instanceof Error ? error.message : '视频上传失败'
    paused.value = false
    try {
      const saved = getSavedSession(file)
      if (saved) {
        const statusBase = saved.direct ? `${videoApiBase}/direct` : videoApiBase
        const status = await apiJson<UploadStatus>(`${statusBase}/${saved.uploadId}`)
        chunkCount.value = status.chunkCount
        const uploaded = new Set(status.uploadedChunks)
        missingChunks.value = Array.from({ length: status.chunkCount }, (_, index) => index)
          .filter(index => !uploaded.has(index))
        uploadedBytes.value = status.uploadedChunks.reduce((sum, index) =>
          sum + Math.min(status.chunkSize, file.size - index * status.chunkSize), 0)
        progress.value = Math.min(100, uploadedBytes.value / file.size * 100)
      }
    } catch { /* keep the original upload error */ }
  } finally {
    uploading.value = false
  }
}

function pauseVideoUpload() {
  // Finish the in-flight chunk first: aborting a multipart request could leave a partial
  // server-side chunk file that the status endpoint would mistakenly treat as complete.
  pauseRequested = true
}

function resumeVideoUpload() {
  paused.value = false
  void startVideoUpload()
}

function handleUploadFile() {
  if (isVideoMode.value) {
    router.push('/file/upload?type=video')
    return
  }
  router.push('/file/upload')
}

async function commit() {
  if (!canCommit.value) return
  const blobs: File[] = fileList.value
    .map(file => file.raw)
    .filter((raw): raw is UploadRawFile => !!raw)
  if (blobs.length === 0) {
    notify.warning('没有可上传的文件')
    return
  }
  uploading.value = true
  try {
    const tempGuidGroup = await uploadFilesDirect(
      blobs,
      { categoryId: categoryId.value },
      file => fileApi.apiFileUploadPost({ categoryId: categoryId.value, file }),
    )
    const updateTasks = tempGuidGroup.map(async uid => {
      const fileDtos = await fileApi.apiFileGet({ uID: uid })
      return fileDtos.items ?? []
    })
    const uploadedFiles = (await Promise.all(updateTasks)).flat()
    uploadedFiles.forEach((dto: FileDto) => fileStore.upsertFile(dto))
    if (uploadedFiles.length > 0) notify.success(`成功上传 ${uploadedFiles.length} 个文件`)
    fileList.value = []
    categoryId.value = ''
    router.push('/file/list')
  } catch (error) {
    console.error('Blog upload error:', error)
    notify.error(error instanceof Error ? error.message : '上传流程发生异常，请检查网络或后端日志')
  } finally {
    uploading.value = false
  }
}

watch(isVideoMode, () => {
  uploadError.value = ''
})
</script>

<template>
  <div class="upload-workspace">
    <MgsPageHeader
      :title="isVideoMode ? 'Video Upload' : 'Upload'"
      :description="isVideoMode ? '断点续传大视频文件，上传中可查看进度、速度和剩余时间' : '上传文件，并为本次上传的所有文件指定分类（必选）'"
      :back="true"
    >
      <template #actions>
        <ElButton :icon="ArrowLeft" @click="goBack">返回文件列表</ElButton>
        <template v-if="!isVideoMode">
          <ElButton type="primary" :icon="UploadFilled" :loading="uploading" :disabled="!canCommit" @click="commit">开始上传</ElButton>
        </template>
      </template>
    </MgsPageHeader>

    <MgsPageContainer class="upload-container">
    <template v-if="isVideoMode">
      <div class="video-upload-content">
        <ElCard shadow="never" class="upload-card">
          <template #header><div class="section-title">视频文件</div></template>
          <ElUpload
            v-model:file-list="videoFileList"
            :accept="videoAccept"
            drag
            :limit="1"
            :auto-upload="false"
            :disabled="uploading || completed"
            :on-change="onVideoFileChange"
            :on-remove="removeVideoFile"
          >
            <ElIcon class="upload-icon"><VideoCamera /></ElIcon>
            <div class="el-upload__text">将视频拖到这里，或 <em>点击选择视频</em></div>
            <template #tip><div class="upload-tip">支持 MP4、WebM；大文件将自动分片上传</div></template>
          </ElUpload>

          <div v-if="videoFile" class="video-file-summary">
            <div class="video-file-name">{{ videoFile.name }}</div>
            <div class="upload-tip">{{ videoFileSize }}</div>
          </div>

          <div v-if="videoFile && (uploading || paused || uploadError || completed || duplicateFound)" class="progress-panel">
            <div class="progress-heading">
              <strong>{{ hashing ? '正在计算文件哈希' : completed ? '上传完成' : paused ? '已暂停' : duplicateFound ? '检测到重复文件' : uploadError ? '上传遇到问题' : '正在上传' }}</strong>
              <strong>{{ hashing ? hashProgress : Math.floor(progress) }}%</strong>
            </div>
            <ElProgress :percentage="hashing ? hashProgress : Math.floor(progress)" :stroke-width="10" :status="completed ? 'success' : uploadError || duplicateFound ? 'exception' : undefined" />
            <div v-if="hashing" class="upload-tip">正在分块计算 SHA-256，并检查服务器是否已有相同文件；不会一次性把整个大文件读入内存。</div>
            <ElAlert v-if="duplicateFound" :title="duplicateMessage" type="warning" :closable="false" show-icon />
            <div class="progress-stats">
              <span>{{ formatBytes(uploadedBytes) }} / {{ formatBytes(videoFile.size) }}</span>
              <span>分片 {{ currentChunk }} / {{ chunkCount }}</span>
            </div>
            <div class="progress-stats">
              <span>速度 {{ uploadSpeed > 0 ? `${formatBytes(uploadSpeed)}/s` : '计算中' }}</span>
              <span>剩余 {{ remainingText }}</span>
            </div>
            <div v-if="chunkCount > 0" class="missing-chunks">
              <strong>待补传分片（{{ missingChunks.length }}）</strong>
              <span>{{ missingChunksText }}</span>
            </div>
            <ElAlert v-if="uploadError" :title="uploadError" type="error" :closable="false" show-icon />
            <div class="progress-actions">
              <ElButton v-if="uploading" :icon="VideoPause" :disabled="hashing" @click="pauseVideoUpload">暂停（当前分片完成后生效）</ElButton>
              <ElButton v-else-if="!completed" type="primary" :icon="uploadError ? Refresh : VideoPlay" @click="resumeVideoUpload">
                {{ uploadError ? '重试 / 恢复上传' : '继续上传' }}
              </ElButton>
            </div>
          </div>
          <ElButton
            v-if="videoFile && !uploading && !paused && !uploadError && !completed && !duplicateFound"
            class="start-video-button"
            type="primary"
            :icon="UploadFilled"
            @click="startVideoUpload"
          >开始断点上传</ElButton>
        </ElCard>

        <ElCard shadow="never" class="tag-card">
          <template #header><div class="section-title">上传信息</div></template>
          <div class="section-title">分类（必选）</div>
          <CategorySelect v-model:category-id="categoryId" :select-disabled="!videoFile || uploading || completed || !!sessionId" />
          <p class="helper-text">视频分类在创建上传任务时固定，刷新页面后会从本地上传记录恢复。</p>
          <div class="section-title tag-title">标签</div>
          <TagSelect v-model:tag-list="tags" :select-disabled="!videoFile || uploading || completed" />
          <p class="helper-text">标签会在视频合并并保存后应用到该文件。</p>
          <div class="upload-tip">上传任务 ID：{{ sessionId || '开始上传后生成' }}</div>
        </ElCard>
      </div>
    </template>

    <template v-else>
      <div class="upload-content">
        <ElCard shadow="never" class="upload-card">
          <template #header><div class="section-title">文件</div></template>
          <ElUpload v-model:file-list="fileList" :accept="acceptType" drag multiple show-file-list :auto-upload="false">
            <ElIcon class="upload-icon"><UploadFilled /></ElIcon>
            <div class="el-upload__text">将文件拖到这里，或 <em>点击选择文件</em></div>
            <template #tip><div class="upload-tip">允许上传：{{ acceptType }}</div></template>
          </ElUpload>
        </ElCard>
        <ElCard shadow="never" class="category-card">
          <template #header><div class="section-title">分类（必选）</div></template>
          <CategorySelect v-model:category-id="categoryId" :select-disabled="fileList.length === 0 || uploading" />
          <p class="helper-text">本次上传的所有文件都会归入所选分类。</p>
        </ElCard>
      </div>
    </template>
    </MgsPageContainer>
  </div>
</template>

<style scoped>
 .upload-workspace { min-height: 100%; display: flex; flex-direction: column; }
.upload-container { flex:1; }
.upload-content, .video-upload-content { display: grid; grid-template-columns: minmax(0, 1fr) 320px; gap: 16px; }
.upload-card, .tag-card, .category-card { min-width: 0; }
.section-title { font-weight: 600; }
.tag-title { margin-top: 18px; }
.upload-icon { font-size: 52px; margin-bottom: 10px; }
.upload-tip, .helper-text { color: var(--mgs-muted); font-size: 13px; }
.video-file-summary { display: flex; justify-content: space-between; align-items: center; gap: 16px; margin-top: 18px; padding: 12px; border-radius: 8px; background: var(--el-fill-color-light); }
.video-file-name { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-weight: 600; }
.progress-panel { display: flex; flex-direction: column; gap: 12px; margin-top: 24px; }
.progress-heading, .progress-stats { display: flex; justify-content: space-between; align-items: center; gap: 12px; }
.progress-stats { color: var(--mgs-muted); font-size: 13px; }
.missing-chunks { display: flex; flex-direction: column; gap: 4px; color: var(--mgs-muted); font-size: 13px; overflow-wrap: anywhere; }
.missing-chunks strong { color: var(--el-text-color-primary); font-weight: 600; }
.progress-actions { display: flex; justify-content: flex-end; }
.start-video-button { margin-top: 20px; }
@media (max-width: 900px) { .upload-content, .video-upload-content { grid-template-columns: 1fr; } }
</style>
