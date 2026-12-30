<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, reactive, ref } from 'vue'
import {
  ElButton, ElDialog, ElMessage, ElMessageBox, ElOption, ElSelect, ElRadioGroup, ElRadioButton, ElForm, ElFormItem, ElInput,
} from 'element-plus'
import { Plus, Refresh, Close, Edit, Delete, FolderAdd } from '@element-plus/icons-vue'
import MgsPageHeader from '@/components/ui/MgsPageHeader.vue'
import MgsToolbar from '@/components/ui/MgsToolbar.vue'
import MgsPageContainer from '@/components/ui/MgsPageContainer.vue'
import MgsPageState from '@/components/ui/MgsPageState.vue'

import { DependencyType, TodoApi, TodoStatus, type TodoDependencyDto, type TodoDto, type TodoRoadmapDto } from '@/api'
import { apiConfiguration } from '@/services/api'
import { useTodoStorage } from '@/stores/useTodoStore'

const store = useTodoStorage()
const todoApi = new TodoApi(apiConfiguration)
const plans = computed(() => store.plans)
const selectedPlanId = computed(() => store.selectedPlanId)
const roadmap = ref<TodoRoadmapDto | null>(null)
const loading = ref(true)
const loadError = ref('')
const saving = ref(false)
const selectedId = ref('')
const selectedNodeIds = ref<string[]>([])
const dependencyDialog = ref(false)
const taskDialog = ref(false)
const planDialog = ref(false)
const editingTask = ref<TodoDto | null>(null)
const editingPlan = ref(false)
const taskForm = reactive({ title: '', description: '', sortOrder: 0, status: TodoStatus.Initial as TodoStatus })
const planForm = reactive({ name: '', description: '' })
const canvas = ref<HTMLElement | null>(null)
const canvasZoom = ref(1)
const canvasFullscreen = ref(false)
const drag = ref<{ id: string; offsetX: number; offsetY: number; moved: boolean } | null>(null)
const pan = ref<{ pointerX: number; pointerY: number; scrollLeft: number; scrollTop: number } | null>(null)
const localPositions = ref<Record<string, { x: number; y: number }>>({})
const dependencyForm = reactive<{ predecessorId: string; type: DependencyType }>({ predecessorId: '', type: DependencyType.Prerequisite })

const nodes = computed(() => roadmap.value?.nodes ?? [])
const dependencies = computed(() => roadmap.value?.dependencies ?? [])
const selected = computed(() => nodes.value.find(x => x.uid === selectedId.value) ?? null)
const selectedPlan = computed(() => store.selectedPlan)
const selectedNodes = computed(() => nodes.value.filter(x => x.uid && selectedNodeIds.value.includes(x.uid)))
const canBatchAddDependency = computed(() => selectedNodes.value.length >= 2 && !selectedPlan.value?.isArchived && selectedNodes.value.every(x => !x.isArchived))
const completedCount = computed(() => nodes.value.filter(x => Number(x.status) === TodoStatus.Completed || x.status === 'Completed').length)
const activeCount = computed(() => nodes.value.filter(x => !x.isArchived && statusValue(x) !== TodoStatus.Abandoned).length)
const progress = computed(() => nodes.value.length ? Math.round(completedCount.value / nodes.value.length * 100) : 0)
const nodeById = computed(() => new Map(nodes.value.filter(x => x.uid).map(x => [x.uid!, x])))
const positions = computed(() => {
  const result: Record<string, { x: number; y: number }> = {}
  const layouts = new Map((roadmap.value?.layouts ?? []).map(x => [x.todoId!, { x: x.x ?? 0, y: x.y ?? 0 }]))
  nodes.value.forEach((node, index) => {
    if (!node.uid) return
    result[node.uid] = localPositions.value[node.uid] ?? layouts.get(node.uid) ?? {
      x: 48 + (index % 4) * 290,
      y: 80 + Math.floor(index / 4) * 170,
    }
  })
  return result
})
const canvasWidth = computed(() => Math.max(1240, ...Object.values(positions.value).map(p => p.x + 260)))
const canvasHeight = computed(() => Math.max(680, ...Object.values(positions.value).map(p => p.y + 150)))
const edges = computed(() => dependencies.value.flatMap(edge => {
  const from = positions.value[edge.predecessorId ?? '']
  const to = positions.value[edge.successorId ?? '']
  if (!from || !to) return []
  const isParentChild = edge.type === DependencyType.ParentChild
  const blocked = !isParentChild && nodeById.value.get(edge.successorId ?? '')?.isBlocked
  const x1 = from.x + 230, y1 = from.y + 58, x2 = to.x, y2 = to.y + 58
  return [{ id: edge.uid ?? edge.predecessorId + ':' + edge.successorId, d: `M ${x1} ${y1} C ${x1 + 70} ${y1}, ${x2 - 70} ${y2}, ${x2} ${y2}`, blocked, isParentChild }]
}))
const incoming = computed(() => dependencies.value.filter(x => x.successorId === selectedId.value && x.type !== DependencyType.ParentChild))
const parentEdge = computed(() => dependencies.value.find(x => x.successorId === selectedId.value && x.type === DependencyType.ParentChild) ?? null)
const childEdges = computed(() => dependencies.value.filter(x => x.predecessorId === selectedId.value && x.type === DependencyType.ParentChild))
const dependencyTargetIds = computed(() => selectedNodeIds.value.length ? selectedNodeIds.value : selectedId.value ? [selectedId.value] : [])
const availablePredecessors = computed(() => {
  if (dependencyForm.type === DependencyType.ParentChild && dependencyTargetIds.value.length !== 1) return []
  return nodes.value.filter(node => {
    if (!node.uid || node.isArchived || dependencyTargetIds.value.includes(node.uid)) return false
    return dependencyTargetIds.value.some(targetId => !dependencies.value.some(edge =>
      edge.predecessorId === node.uid && edge.successorId === targetId &&
      (dependencyForm.type === DependencyType.ParentChild
        ? edge.type === DependencyType.ParentChild
        : edge.type !== DependencyType.ParentChild)))
  })
})

function handleNodeClick(event: MouseEvent, todo: TodoDto) {
  if (!todo.uid) return
  if (event.ctrlKey) {
    const current = selectedNodeIds.value.length
      ? [...selectedNodeIds.value]
      : selectedId.value && selectedId.value !== todo.uid ? [selectedId.value] : []
    const index = current.indexOf(todo.uid)
    if (index >= 0) current.splice(index, 1)
    else current.push(todo.uid)
    selectedNodeIds.value = current
    selectedId.value = current.length === 1 ? current[0] : ''
    return
  }
  selectedNodeIds.value = []
  selectedId.value = todo.uid
}
function closeDetail() { selectedId.value = ''; selectedNodeIds.value = [] }
function openCreateTask() {
  if (!selectedPlan.value || selectedPlan.value.isArchived) return
  editingTask.value = null
  Object.assign(taskForm, { title: '', description: '', sortOrder: nodes.value.length, status: TodoStatus.Initial })
  taskDialog.value = true
}
function openEditTask(todo: TodoDto) {
  editingTask.value = todo
  Object.assign(taskForm, { title: todo.title ?? '', description: todo.description ?? '', sortOrder: todo.sortOrder ?? 0, status: statusValue(todo) as TodoStatus })
  taskDialog.value = true
}
async function saveTask() {
  if (!taskForm.title.trim() || !selectedPlanId.value) return
  saving.value = true
  try {
    const current = editingTask.value
    if (current?.uid) {
      await todoApi.apiTodoDetailsPatch({ updateTodoCommand: { uid: current.uid, planId: selectedPlanId.value, title: taskForm.title.trim(), description: taskForm.description, sortOrder: taskForm.sortOrder } })
      if (statusValue(current) !== taskForm.status) await todoApi.apiTodoStatusPatch({ updateTodoStatusCommand: { uid: current.uid, planId: selectedPlanId.value, status: taskForm.status } })
    } else {
      await todoApi.apiTodoPost({ createTodoCommand: { planId: selectedPlanId.value, title: taskForm.title.trim(), description: taskForm.description, sortOrder: taskForm.sortOrder } })
    }
    taskDialog.value = false
    await loadRoadmap(false)
    ElMessage.success(current ? '任务已更新' : '任务已创建')
  } catch (error) { ElMessage.error(error instanceof Error ? error.message : '保存任务失败') }
  finally { saving.value = false }
}
async function changeTaskStatus(todo: TodoDto, status: TodoStatus) {
  if (!todo.uid || !selectedPlanId.value || selectedPlan.value?.isArchived || todo.isArchived) return
  saving.value = true
  try {
    await todoApi.apiTodoStatusPatch({ updateTodoStatusCommand: { uid: todo.uid, planId: selectedPlanId.value, status } })
    await loadRoadmap(false)
    ElMessage.success('任务状态已更新')
  } catch (error) { ElMessage.error(error instanceof Error ? error.message : '状态更新失败') }
  finally { saving.value = false }
}
async function archiveTask(todo: TodoDto) {
  if (!todo.uid || !selectedPlanId.value) return
  try {
    await ElMessageBox.confirm('归档后任务仍保留历史记录，确定继续？', '归档任务', { type: 'warning' })
    await todoApi.apiTodoArchivePatch({ archiveTodoCommand: { uid: todo.uid, planId: selectedPlanId.value } })
    closeDetail(); await loadRoadmap(false); ElMessage.success('任务已归档')
  } catch (error) { if (error !== 'cancel' && error !== 'close') ElMessage.error(error instanceof Error ? error.message : '归档失败') }
}
async function restoreTask(todo: TodoDto) {
  if (!todo.uid || !selectedPlanId.value) return
  try { await todoApi.apiTodoRestorePatch({ restoreTodoCommand: { uid: todo.uid, planId: selectedPlanId.value } }); await loadRoadmap(false); ElMessage.success('任务已恢复') }
  catch (error) { ElMessage.error(error instanceof Error ? error.message : '恢复失败') }
}
async function deleteTask(todo: TodoDto) {
  if (!todo.uid || !selectedPlanId.value) return
  try {
    await ElMessageBox.confirm(`确定永久删除「${titleOf(todo)}」吗？此操作无法撤销。`, '删除任务', { type: 'error', confirmButtonText: '永久删除', cancelButtonText: '取消' })
    await todoApi.apiTodoDelete({ deleteTodoCommand: { uid: todo.uid, planId: selectedPlanId.value } })
    closeDetail(); await loadRoadmap(false); ElMessage.success('任务已删除')
  } catch (error) { if (error !== 'cancel' && error !== 'close') ElMessage.error(error instanceof Error ? error.message : '删除任务失败') }
}
function openCreatePlan() { editingPlan.value = false; Object.assign(planForm, { name: '', description: '' }); planDialog.value = true }
function openEditPlan() { if (!selectedPlan.value) return; editingPlan.value = true; Object.assign(planForm, { name: selectedPlan.value.name ?? '', description: selectedPlan.value.description ?? '' }); planDialog.value = true }
async function savePlan() {
  if (!planForm.name.trim()) return
  saving.value = true
  try {
    if (editingPlan.value && selectedPlan.value?.uid) await store.updatePlan({ ...selectedPlan.value, name: planForm.name.trim(), description: planForm.description })
    else await store.createPlan(planForm.name.trim(), planForm.description)
    planDialog.value = false; await loadPlans(); ElMessage.success('开发计划已保存')
  } catch (error) { ElMessage.error(error instanceof Error ? error.message : '保存开发计划失败') }
  finally { saving.value = false }
}
async function archivePlan() {
  if (!selectedPlan.value?.uid) return
  try { await ElMessageBox.confirm('请先归档计划中的所有任务，再归档计划。确定继续？', '归档开发计划', { type: 'warning' }); await store.archivePlan(selectedPlan.value.uid); await loadPlans(); ElMessage.success('计划已归档') }
  catch (error) { if (error !== 'cancel' && error !== 'close') ElMessage.error(error instanceof Error ? error.message : '归档计划失败') }
}
function zoomCanvas(event: WheelEvent) {
  const viewport = event.currentTarget as HTMLElement
  const previous = canvasZoom.value
  const next = Math.min(2.5, Math.max(0.35, previous * Math.exp(-event.deltaY * 0.001)))
  if (next === previous) return
  const rect = viewport.getBoundingClientRect()
  const pointerX = event.clientX - rect.left
  const pointerY = event.clientY - rect.top
  const contentX = (viewport.scrollLeft + pointerX) / previous
  const contentY = (viewport.scrollTop + pointerY) / previous
  canvasZoom.value = next
  void nextTick(() => {
    viewport.scrollLeft = contentX * next - pointerX
    viewport.scrollTop = contentY * next - pointerY
  })
}
function toggleCanvasFullscreen() { canvasFullscreen.value = !canvasFullscreen.value }
function titleOf(todo: Partial<TodoDto>) { return todo.title || '未命名任务' }
function statusValue(todo: TodoDto) {
  const value = todo.status
  if (value === 'Abandoned' || Number(value) === 4) return 4
  if (value === 'Completed' || Number(value) === 3) return 3
  if (value === 'Execute' || Number(value) === 2) return 2
  if (value === 'Wait' || Number(value) === 1) return 1
  return 0
}
function statusLabel(todo: TodoDto) { return ['初始', '等待分配', '进行中', '已完成', '已废弃'][statusValue(todo)] }
function statusClass(todo: TodoDto) {
  if (todo.isArchived) return 'archived'
  if (statusValue(todo) === 4) return 'abandoned'
  if (statusValue(todo) === 3) return 'done'
  if (todo.isBlocked) return 'blocked'
  if (statusValue(todo) === 2) return 'active'
  return 'pending'
}
async function loadPlans() {
  await store.fetchPlans()
  if (selectedPlanId.value) await loadRoadmap()
  else roadmap.value = null
}
async function changePlan(planId: string) {
  await store.selectPlan(planId)
  await loadRoadmap()
}
async function refreshViews() {
  await Promise.all([loadRoadmap(false), store.fetchTodos()])
}
async function loadRoadmap(clearSelection = true) {
  if (!selectedPlanId.value) { roadmap.value = null; loadError.value = ''; selectedId.value = ''; selectedNodeIds.value = []; return }
  loading.value = true
  loadError.value = ''
  if (clearSelection) { selectedId.value = ''; selectedNodeIds.value = [] }
  try {
    roadmap.value = await todoApi.apiTodoRoadmapGet({ planId: selectedPlanId.value })
    localPositions.value = {}
    if (!clearSelection && !nodes.value.some(x => x.uid === selectedId.value)) selectedId.value = ''
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : '路线图加载失败'
  } finally { loading.value = false }
}
async function refresh() {
  loading.value = true
  try { await loadPlans() }
  catch (error) { ElMessage.error(error instanceof Error ? error.message : '开发计划加载失败') }
  finally { loading.value = false }
}
onMounted(refresh)
async function addDependency() {
  if (!selectedId.value || !dependencyForm.predecessorId) return
  saving.value = true
  try {
    await todoApi.apiTodoDependenciesPost({ addTodoDependencyCommand: {
      planId: selectedPlanId.value, predecessorId: dependencyForm.predecessorId, successorId: selectedId.value, type: dependencyForm.type,
    } })
    dependencyDialog.value = false
    dependencyForm.predecessorId = ''
    await refreshViews()
    ElMessage.success(dependencyForm.type === DependencyType.ParentChild ? '父子任务关系已添加' : '前置依赖已添加')
  } catch (error) { ElMessage.error(error instanceof Error ? error.message : '添加依赖失败') }
  finally { saving.value = false }
}

async function addDependencyToSelectedNodes() {
  const targetIds = [...selectedNodeIds.value]
  const predecessorId = dependencyForm.predecessorId
  if (targetIds.length < 2 || !predecessorId || targetIds.includes(predecessorId) || !canBatchAddDependency.value) return
  saving.value = true
  let added = 0
  try {
    for (const successorId of targetIds) {
      const exists = dependencies.value.some(edge => edge.predecessorId === predecessorId && edge.successorId === successorId && edge.type !== DependencyType.ParentChild)
      if (exists) continue
      await todoApi.apiTodoDependenciesPost({ addTodoDependencyCommand: {
        planId: selectedPlanId.value, predecessorId, successorId, type: DependencyType.Prerequisite,
      } })
      added++
    }
    dependencyDialog.value = false
    dependencyForm.predecessorId = ''
    await refreshViews()
    ElMessage.success(added ? `已为 ${added} 个任务设置共同前置任务` : '所选任务均已存在该前置依赖')
  } catch (error) {
    await refreshViews()
    ElMessage.error(added
      ? `已成功设置 ${added} 个任务，后续操作失败：${error instanceof Error ? error.message : '添加依赖失败'}`
      : error instanceof Error ? error.message : '批量添加依赖失败')
  } finally { saving.value = false }
}

async function removeDependency(edge: TodoDependencyDto) {
  if (!edge.uid || !selectedPlanId.value) return
  saving.value = true
  try {
    await todoApi.apiTodoDependenciesDelete({ removeTodoDependencyCommand: {
      uid: edge.uid,
      planId: selectedPlanId.value,
    } })
    await refreshViews()
    ElMessage.success(edge.type === DependencyType.ParentChild ? '父子任务关系已移除' : '前置依赖已移除')
  } catch (error) { ElMessage.error(error instanceof Error ? error.message : '移除依赖失败') }
  finally { saving.value = false }
}
function beginPan(event: PointerEvent) {
  if (event.pointerType !== 'mouse' || event.button !== 0) return
  const target = event.target as HTMLElement
  if (target.closest('.roadmap-node, .canvas-controls')) return
  const viewport = canvas.value
  if (!viewport) return
  pan.value = {
    pointerX: event.clientX,
    pointerY: event.clientY,
    scrollLeft: viewport.scrollLeft,
    scrollTop: viewport.scrollTop,
  }
  event.preventDefault()
  viewport.setPointerCapture(event.pointerId)
}
function beginDrag(event: PointerEvent, todo: TodoDto) {
  if (!todo.uid || (event.target as HTMLElement).closest('button')) return
  const point = positions.value[todo.uid]
  const rect = canvas.value?.getBoundingClientRect()
  if (!rect) return
  const pointerX = (event.clientX - rect.left + canvas.value!.scrollLeft) / canvasZoom.value
  const pointerY = (event.clientY - rect.top + canvas.value!.scrollTop) / canvasZoom.value
  drag.value = { id: todo.uid, offsetX: pointerX - point.x, offsetY: pointerY - point.y, moved: false }
  event.preventDefault()
  ;(event.currentTarget as HTMLElement).setPointerCapture(event.pointerId)
}
function moveDrag(event: PointerEvent) {
  if (pan.value && canvas.value) {
    canvas.value.scrollLeft = pan.value.scrollLeft - (event.clientX - pan.value.pointerX)
    canvas.value.scrollTop = pan.value.scrollTop - (event.clientY - pan.value.pointerY)
    return
  }
  if (!drag.value || !canvas.value) return
  const rect = canvas.value.getBoundingClientRect()
  drag.value.moved = true
  localPositions.value = {
    ...localPositions.value,
    [drag.value.id]: {
      x: Math.max(16, (event.clientX - rect.left + canvas.value.scrollLeft) / canvasZoom.value - drag.value.offsetX),
      y: Math.max(54, (event.clientY - rect.top + canvas.value.scrollTop) / canvasZoom.value - drag.value.offsetY),
    },
  }
}
async function endDrag() {
  if (pan.value) {
    pan.value = null
    return
  }
  const current = drag.value
  drag.value = null
  if (!current?.moved || !localPositions.value[current.id]) return
  const point = localPositions.value[current.id]
  try {
    await todoApi.apiTodoRoadmapLayoutPut({ saveRoadmapNodeLayoutCommand: {
      planId: selectedPlanId.value, todoId: current.id, x: point.x, y: point.y,
    } })
    ElMessage.success('节点布局已保存')
  } catch (error) { ElMessage.error(error instanceof Error ? error.message : '节点位置保存失败') }
}
function handleCanvasKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape' && canvasFullscreen.value) {
    canvasFullscreen.value = false
  }
}

onMounted(() => {
  window.addEventListener('pointermove', moveDrag)
  window.addEventListener('pointerup', endDrag)
  window.addEventListener('keydown', handleCanvasKeydown)
})
onBeforeUnmount(() => {
  window.removeEventListener('pointermove', moveDrag)
  window.removeEventListener('pointerup', endDrag)
  window.removeEventListener('keydown', handleCanvasKeydown)
})
</script>

<template>
  <div class="roadmap-page">
    <MgsPageHeader
      title="开发计划"
      description="以路线图统览开发任务、状态与依赖关系；选中节点可编辑任务、管理父子关系和前置依赖，拖动节点可调整布局。"
    >
      <template #actions>
        <ElButton type="primary" :icon="Plus" :disabled="!selectedPlan || !!selectedPlan.isArchived" @click="openCreateTask">添加任务</ElButton>
        <ElButton :icon="FolderAdd" @click="openCreatePlan">新建计划</ElButton>
        <ElButton v-if="selectedNodeIds.length >= 2" type="success" :disabled="!canBatchAddDependency || saving" @click="dependencyForm.type = DependencyType.Prerequisite; dependencyForm.predecessorId = ''; dependencyDialog = true">为 {{ selectedNodeIds.length }} 个 Todo 批量设置前置任务</ElButton>
        <ElButton :icon="Refresh" @click="refresh">刷新</ElButton>
      </template>
    </MgsPageHeader>
    <MgsToolbar>
      <div class="plan-toolbar">
        <ElSelect :model-value="selectedPlanId" placeholder="选择开发计划" class="plan-select" @change="changePlan">
          <ElOption v-for="plan in plans" :key="plan.uid" :label="plan.name ?? '未命名计划'" :value="plan.uid!" />
        </ElSelect>
        <ElButton :icon="Edit" :disabled="!selectedPlan || selectedPlan.isArchived" @click="openEditPlan">编辑计划</ElButton>
        <ElButton type="danger" plain :disabled="!selectedPlan || selectedPlan.isArchived || selectedPlan.uid === '00000000-0000-0000-0000-000000000001'" @click="archivePlan">归档计划</ElButton>
      </div>
    </MgsToolbar>
    <MgsPageContainer>
    <MgsPageState v-if="loading && !roadmap" state="loading" description="正在加载路线图..." />
    <MgsPageState v-else-if="loadError" state="error" :description="loadError" retryable @retry="refresh" />
    <template v-else>
    <section class="stats-row">
      <div><span>当前计划</span><strong>{{ selectedPlan?.name ?? '未选择' }}</strong></div>
      <div><span>任务节点</span><strong>{{ activeCount }}</strong></div>
      <div><span>已完成</span><strong>{{ completedCount }} / {{ nodes.length }}</strong></div>
      <div class="progress-stat"><span>完成进度</span><strong>{{ progress }}%</strong><div class="progress-track"><i :style="{ width: progress + '%' }" /></div></div>
    </section>
    <main class="roadmap-workspace" :class="{ 'has-detail': !!selected, 'is-fullscreen': canvasFullscreen }" v-loading="loading">
      <section ref="canvas" class="canvas-viewport" :class="{ panning: !!pan }" @wheel.prevent="zoomCanvas" @pointerdown="beginPan">
        <div class="canvas-controls">
          <ElButton size="small" @click="toggleCanvasFullscreen">{{ canvasFullscreen ? '退出全屏' : '全屏画布' }}</ElButton>
          <ElButton size="small" :disabled="canvasZoom <= 0.35" @click="canvasZoom = Math.max(0.35, canvasZoom - 0.1)">−</ElButton>
          <span>{{ Math.round(canvasZoom * 100) }}%</span>
          <ElButton size="small" :disabled="canvasZoom >= 2.5" @click="canvasZoom = Math.min(2.5, canvasZoom + 0.1)">+</ElButton>
          <ElButton size="small" @click="canvasZoom = 1">重置</ElButton>
        </div>
        <div class="canvas-zoom-layer" :style="{ width: canvasWidth * canvasZoom + 'px', height: canvasHeight * canvasZoom + 'px' }">
        <div class="roadmap-canvas" :style="{ width: canvasWidth + 'px', height: canvasHeight + 'px', transform: `scale(${canvasZoom})`, transformOrigin: 'top left' }">
        <svg class="edge-layer" :width="canvasWidth" :height="canvasHeight">
          <defs><marker id="roadmap-arrow" markerWidth="8" markerHeight="8" refX="6" refY="3" orient="auto"><path d="M0,0 L0,6 L6,3 Z" fill="#80949a" /></marker></defs>
          <path v-for="edge in edges" :key="edge.id" :d="edge.d" :class="['dependency-edge', { blocked: edge.blocked, 'parent-child-edge': edge.isParentChild }]" marker-end="url(#roadmap-arrow)" />
        </svg>
        <article v-for="node in nodes" :key="node.uid" class="roadmap-node"
          :class="[statusClass(node), { selected: selectedId === node.uid, 'multi-selected': selectedNodeIds.includes(node.uid ?? '') }]"
          :style="{ left: (positions[node.uid!]?.x ?? 0) + 'px', top: (positions[node.uid!]?.y ?? 0) + 'px' }"
          @pointerdown="beginDrag($event, node)" @click="handleNodeClick($event, node)">
          <div class="node-top"><span>{{ node.isArchived ? '已归档' : node.isBlocked ? '等待前置' : statusLabel(node) }}</span><span>排序 {{ node.sortOrder ?? 0 }}</span></div>
          <h3>{{ titleOf(node) }}</h3>
          <p>{{ node.description || '暂无任务说明' }}</p>
          <div class="node-bottom"><span>{{ dependencies.filter(edge => edge.successorId === node.uid && edge.type !== DependencyType.ParentChild).length }} 项前置</span><span>{{ dependencies.filter(edge => edge.predecessorId === node.uid && edge.type === DependencyType.ParentChild).length }} 个子任务</span></div>
        </article>
        <div v-if="!nodes.length" class="empty-canvas"><MgsPageState state="empty" description="当前计划还没有任务节点，点击上方「添加任务」直接创建路线图节点。" compact /></div>
        </div>
        </div>
      </section>
      <aside class="detail-panel" v-if="selected">
        <div class="detail-header"><div class="detail-kicker">SELECTED TASK</div><ElButton text circle :icon="Close" aria-label="关闭任务详情" @click="closeDetail" /></div>
        <h2>{{ titleOf(selected) }}</h2>
        <div class="task-actions">
          <ElButton size="small" :icon="Edit" :disabled="!!selectedPlan?.isArchived || !!selected.isArchived" @click="openEditTask(selected)">编辑</ElButton>
          <ElButton v-if="!selected.isArchived" size="small" type="warning" :disabled="!!selectedPlan?.isArchived" @click="archiveTask(selected)">归档</ElButton>
          <ElButton v-else size="small" type="success" @click="restoreTask(selected)">恢复</ElButton>
          <ElButton size="small" type="danger" :icon="Delete" :disabled="saving || !!selectedPlan?.isArchived" @click="deleteTask(selected)">删除</ElButton>
        </div>
        <p class="detail-description">{{ selected.description || '暂无任务说明' }}</p>
        <div class="detail-state" :class="statusClass(selected)">{{ selected.isBlocked ? '被前置任务阻塞' : statusLabel(selected) }}</div>
        <ElSelect v-if="!selected.isArchived" :model-value="statusValue(selected)" class="status-select" :disabled="!!selectedPlan?.isArchived || saving" @change="changeTaskStatus(selected, $event)">
          <ElOption label="初始" :value="TodoStatus.Initial" /><ElOption label="等待分配" :value="TodoStatus.Wait" /><ElOption label="进行中" :value="TodoStatus.Execute" /><ElOption label="已完成" :value="TodoStatus.Completed" /><ElOption label="已废弃" :value="TodoStatus.Abandoned" />
        </ElSelect>
        <div class="detail-meta"><span>排序</span><strong>{{ selected.sortOrder ?? 0 }}</strong></div>
        <div class="detail-meta"><span>前置依赖数量</span><strong>{{ selected.incompleteDependencyCount ?? 0 }}</strong></div>
        <div class="dependency-section">
          <div class="section-heading"><strong>任务关系</strong><div class="relation-actions"><ElButton link type="primary" :icon="Plus" @click="dependencyForm.type = DependencyType.Prerequisite; dependencyForm.predecessorId = ''; dependencyDialog = true" :disabled="!!selectedPlan?.isArchived || !!selected.isArchived">添加前置依赖</ElButton><ElButton link type="primary" @click="dependencyForm.type = DependencyType.ParentChild; dependencyForm.predecessorId = ''; dependencyDialog = true" :disabled="!!selectedPlan?.isArchived || !!selected.isArchived || !!parentEdge">设置父任务</ElButton></div></div>
          <div class="relation-label">父任务</div>
          <div v-if="!parentEdge" class="muted">当前任务没有父任务</div>
          <div v-else class="dependency-item"><span>{{ titleOf(nodeById.get(parentEdge.predecessorId ?? '') ?? {}) }}</span><ElButton link type="danger" :disabled="saving || !!selectedPlan?.isArchived || !!selected.isArchived" @click="removeDependency(parentEdge)">移除</ElButton></div>
          <div class="relation-label">子任务（{{ childEdges.length }}）</div>
          <div v-if="!childEdges.length" class="muted">当前任务没有子任务</div>
          <div v-for="edge in childEdges" :key="edge.uid" class="dependency-item"><span>{{ titleOf(nodeById.get(edge.successorId ?? '') ?? {}) }}</span><ElButton link type="danger" :disabled="saving || !!selectedPlan?.isArchived || !!selected.isArchived" @click="removeDependency(edge)">移除</ElButton></div>
          <div class="relation-label">前置依赖（{{ incoming.length }}）</div>
          <div v-if="incoming.length === 0" class="muted">没有前置依赖</div>
          <div v-for="edge in incoming" :key="edge.uid" class="dependency-item">
            <span>{{ titleOf(nodeById.get(edge.predecessorId ?? '') ?? {}) }}</span>
            <ElButton
              link
              type="danger"
              :disabled="!!selectedPlan?.isArchived || !!selected.isArchived || saving"
              @click="removeDependency(edge)"
            >移除</ElButton>
          </div>
          <p class="hint">只有全部前置任务完成后，该节点才会解除阻塞。移除前置依赖后，阻塞状态会根据剩余依赖重新计算。</p>
        </div>
      </aside>
    </main>
    </template>
    </MgsPageContainer>
    <ElDialog v-model="taskDialog" :title="editingTask ? '编辑任务' : '创建任务'" width="min(620px, 94vw)" destroy-on-close>
      <ElForm label-position="top">
        <ElFormItem label="任务标题" required><ElInput v-model="taskForm.title" maxlength="500" show-word-limit /></ElFormItem>
        <ElFormItem label="任务说明"><ElInput v-model="taskForm.description" type="textarea" :rows="4" maxlength="10000" show-word-limit /></ElFormItem>
        <ElFormItem label="排序值"><ElInput v-model.number="taskForm.sortOrder" /></ElFormItem>
        <ElFormItem v-if="editingTask" label="状态"><ElSelect v-model="taskForm.status" class="full-width"><ElOption label="初始" :value="TodoStatus.Initial" /><ElOption label="等待分配" :value="TodoStatus.Wait" /><ElOption label="进行中" :value="TodoStatus.Execute" /><ElOption label="已完成" :value="TodoStatus.Completed" /><ElOption label="已废弃" :value="TodoStatus.Abandoned" /></ElSelect></ElFormItem>
      </ElForm>
      <template #footer><ElButton @click="taskDialog = false">取消</ElButton><ElButton type="primary" :loading="saving" :disabled="!taskForm.title.trim()" @click="saveTask">保存</ElButton></template>
    </ElDialog>
    <ElDialog v-model="planDialog" :title="editingPlan ? '编辑开发计划' : '新建开发计划'" width="min(560px, 94vw)">
      <ElForm label-position="top"><ElFormItem label="计划名称" required><ElInput v-model="planForm.name" maxlength="120" /></ElFormItem><ElFormItem label="计划说明"><ElInput v-model="planForm.description" type="textarea" :rows="3" maxlength="2000" /></ElFormItem></ElForm>
      <template #footer><ElButton @click="planDialog = false">取消</ElButton><ElButton type="primary" :loading="saving" :disabled="!planForm.name.trim()" @click="savePlan">保存</ElButton></template>
    </ElDialog>
    <ElDialog v-model="dependencyDialog" :title="selectedNodeIds.length >= 2 ? '批量设置前置任务' : dependencyForm.type === DependencyType.ParentChild ? '设置父任务' : '添加前置依赖'" width="min(500px, 94vw)">
      <p v-if="selectedNodeIds.length >= 2">已选择 {{ selectedNodeIds.length }} 个 Todo。所选任务将共同等待同一个前置任务完成；候选列表不会包含任何已选 Todo。</p>
      <p v-else-if="dependencyForm.type === DependencyType.ParentChild">为当前任务选择父任务；同一任务只能有一个父任务，父子层级不会自动转化为前置依赖。</p>
      <p v-else>当前选中节点「{{ titleOf(selected ?? {}) }}」将等待所选前置任务完成后才解除阻塞。</p>
      <ElRadioGroup v-if="selectedNodeIds.length < 2" v-model="dependencyForm.type" class="dependency-type-options">
        <ElRadioButton :value="DependencyType.Prerequisite">前置依赖</ElRadioButton>
        <ElRadioButton :value="DependencyType.ParentChild" :disabled="!!parentEdge">父子任务（设为父任务）</ElRadioButton>
      </ElRadioGroup>
      <ElSelect v-model="dependencyForm.predecessorId" filterable class="full-width" :placeholder="dependencyForm.type === DependencyType.ParentChild ? '选择父任务' : '选择必须先完成的任务'">
        <ElOption v-for="node in availablePredecessors" :key="node.uid" :label="titleOf(node)" :value="node.uid!" />
      </ElSelect>
      <template #footer><ElButton @click="dependencyDialog = false">取消</ElButton><ElButton type="primary" :loading="saving" :disabled="!dependencyForm.predecessorId || (selectedNodeIds.length >= 2 && !canBatchAddDependency)" @click="selectedNodeIds.length >= 2 ? addDependencyToSelectedNodes() : addDependency()">{{ selectedNodeIds.length >= 2 ? '批量设置前置任务' : dependencyForm.type === DependencyType.ParentChild ? '确认设置父任务' : '确认添加前置依赖' }}</ElButton></template>
    </ElDialog>
  </div>
</template>

<style scoped>
.roadmap-page { min-height: 100%; color: var(--el-text-color-primary); }
.detail-kicker { color: var(--el-text-color-secondary); font-size: 10px; letter-spacing: 2px; }
.plan-select { width: 220px; }
.plan-toolbar { display:flex; align-items:center; gap:8px; flex-wrap:wrap; }
.task-actions { display:flex; flex-wrap:wrap; gap:4px; margin:8px 0 12px; }
.status-select { width:100%; margin-bottom:12px; }
.stats-row { display: grid; grid-template-columns: repeat(4,minmax(120px,1fr)); gap: 10px; margin-bottom: 14px; }
.stats-row > div { padding: 12px 15px; background: var(--el-bg-color); border: 1px solid var(--el-border-color-light); border-radius: 8px; display: flex; flex-direction: column; gap: 5px; }
.stats-row span { color: var(--el-text-color-secondary); font-size: 12px; }
.stats-row strong { font-size: 18px; }
.progress-track { height: 4px; border-radius: 5px; background: var(--el-fill-color); overflow: hidden; }
.progress-track i { display: block; height: 100%; background: var(--el-color-success); }
.roadmap-workspace { display: grid; grid-template-columns: minmax(0,1fr); grid-template-rows: minmax(0,1fr); height: calc(100vh - 320px); min-height: 0; border: 1px solid var(--el-border-color); border-radius: 10px; overflow: hidden; background: var(--el-bg-color-page); }
.roadmap-workspace.has-detail { grid-template-columns: minmax(0,1fr) 300px; }
.roadmap-workspace.is-fullscreen { position:fixed; inset:0; z-index:3000; width:100vw; height:100dvh; min-height:0; border:0; border-radius:0; grid-template-columns:minmax(0,1fr); background:var(--el-bg-color-page); }
.roadmap-workspace.is-fullscreen.has-detail { grid-template-columns:minmax(0,1fr) 340px; }
.canvas-viewport { position:relative; min-width:0; height:100%; min-height:0; overflow:auto; cursor:grab; }
.canvas-viewport.panning { cursor:grabbing; user-select:none; }
.roadmap-workspace.is-fullscreen .canvas-viewport { min-height:0; height:100%; }
.canvas-controls { opacity:0; pointer-events:none; transition:opacity .16s ease; position:sticky; top:10px; left:10px; z-index:5; display:flex; align-items:center; gap:6px; width:max-content; margin:10px 0 -42px 10px; padding:6px; border:1px solid var(--el-border-color); border-radius:8px; background:var(--el-bg-color); box-shadow:0 2px 8px #00000014; }
.canvas-viewport:hover .canvas-controls { opacity:1; pointer-events:auto; }
.canvas-controls span { min-width:42px; text-align:center; font-size:12px; color:var(--el-text-color-secondary); font-variant-numeric:tabular-nums; }
.canvas-zoom-layer { position:relative; }
.roadmap-canvas { position: relative; overflow: visible; min-width: 0; min-height: 680px; background-image: linear-gradient(var(--el-border-color-lighter) 1px,transparent 1px),linear-gradient(90deg,var(--el-border-color-lighter) 1px,transparent 1px); background-size: 28px 28px; touch-action: pan-x pan-y; }
.edge-layer { position: absolute; inset: 0; pointer-events: none; overflow: visible; }
.dependency-edge { fill: none; stroke: var(--el-color-primary); stroke-width: 2.2; opacity: .8; }
.dependency-edge.blocked { stroke: var(--el-color-warning); stroke-dasharray: 6 5; }
.dependency-edge.parent-child-edge { stroke: var(--el-color-success); stroke-width: 2.8; }
.roadmap-node { position: absolute; width: 230px; min-height: 116px; padding: 12px; border: 1px solid var(--el-border-color); border-left: 4px solid var(--el-color-info); border-radius: 8px; background: var(--el-bg-color); box-shadow: 0 3px 12px #00000012; cursor: grab; user-select: none; z-index: 1; }
.roadmap-node:active { cursor: grabbing; }
.roadmap-node.selected,.roadmap-node.multi-selected { outline: 2px solid var(--el-color-primary); outline-offset: 2px; }
.roadmap-node.multi-selected { border-color: var(--el-color-success); }
.roadmap-node.done { border-left-color: var(--el-color-success); }
.roadmap-node.abandoned { border-left-color: var(--el-color-danger); opacity: .68; }
.roadmap-node.archived { border-left-color: var(--el-text-color-placeholder); opacity: .48; }
.roadmap-node.active { border-left-color: var(--el-color-warning); }
.roadmap-node.blocked { border-left-color: var(--el-color-danger); }
.node-top,.node-bottom { display: flex; justify-content: space-between; gap: 8px; color: var(--el-text-color-secondary); font-size: 10px; }
.roadmap-node h3 { margin: 9px 0 5px; font-size: 14px; }
.roadmap-node p { margin: 0 0 8px; font-size: 11px; color: var(--el-text-color-secondary); overflow: hidden; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; }
.empty-canvas { position: absolute; inset: 0; display: grid; place-items: center; color: var(--el-text-color-secondary); }
.detail-panel { min-width:0; min-height:0; overflow:auto; padding: 20px 16px; background: var(--el-bg-color); border-left: 1px solid var(--el-border-color); }
.detail-header { display: flex; align-items: center; justify-content: space-between; gap: 8px; }
.detail-panel h2 { font-size: 19px; margin: 9px 0; overflow-wrap: anywhere; }
.detail-description { color: var(--el-text-color-secondary); font-size: 13px; line-height: 1.65; white-space: pre-wrap; }
.detail-state { display: inline-block; margin: 8px 0 12px; padding: 4px 8px; border-radius: 5px; font-size: 12px; background: var(--el-fill-color); }
.detail-state.done { color: var(--el-color-success); }.detail-state.blocked { color: var(--el-color-danger); }.detail-state.active { color: var(--el-color-warning); }
.detail-meta { display: flex; justify-content: space-between; gap: 8px; padding: 8px 0; border-bottom: 1px solid var(--el-border-color-lighter); font-size: 12px; }
.detail-meta span { color: var(--el-text-color-secondary); }
.dependency-section { border-top: 1px solid var(--el-border-color); padding-top: 12px; }
.relation-actions { display:flex; flex-wrap:wrap; justify-content:flex-end; }
.relation-label { margin-top:12px; color:var(--el-text-color-secondary); font-size:11px; font-weight:650; }
.dependency-type-options { width:100%; margin:8px 0 14px; }
.section-heading { display: flex; align-items: center; justify-content: space-between; }
.dependency-item { display: flex; justify-content: space-between; align-items: center; gap: 8px; padding: 7px 0; font-size: 12px; }
.muted,.hint { color: var(--el-text-color-secondary); font-size: 12px; }
.hint { line-height: 1.6; }
.full-width { width: 100%; }
@media (max-width: 1050px) { .roadmap-workspace.has-detail { grid-template-columns: minmax(0,1fr); }.detail-panel { border-left: 0; border-top: 1px solid var(--el-border-color); }.stats-row { grid-template-columns: repeat(2,minmax(120px,1fr)); } }
@media (max-width: 650px) { .plan-select { width: 100%; }.stats-row { grid-template-columns: repeat(2,minmax(0,1fr)); } }
</style>
