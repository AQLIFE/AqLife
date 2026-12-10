<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue'
import { ElButton, ElDialog, ElOption, ElSelect, ElTag, ElMessage } from 'element-plus'
import { Refresh, Close } from '@element-plus/icons-vue'
import { TodoApi, TodoStatus, type TodoDto, type TodoRoadmapDto } from '@/api'
import { apiConfiguration } from '@/services/api'
import { useTodoStore } from '@/stores/todoStore'

const store = useTodoStore()
const api = new TodoApi(apiConfiguration)
const roadmap = ref<TodoRoadmapDto | null>(null)
const loading = ref(false)
let roadmapRequestVersion = 0
let planChangeVersion = 0
const selectedId = ref('')
const mobileDetailOpen = ref(false)
const canvasZoom = ref(1)
const canvasFullscreen = ref(false)
const canvasViewport = ref<HTMLElement | null>(null)
const canvasPan = ref<{ pointerX: number; pointerY: number; scrollLeft: number; scrollTop: number } | null>(null)
const plans = computed(() => store.plans)
const selectedPlanId = computed(() => store.selectedPlanId)
const nodes = computed(() => roadmap.value?.nodes ?? [])
const dependencies = computed(() => roadmap.value?.dependencies ?? [])
const selected = computed(() => nodes.value.find(x => x.uid === selectedId.value) ?? null)
const nodeById = computed(() => new Map(nodes.value.filter(x => x.uid).map(x => [x.uid!, x])))
const completedCount = computed(() => nodes.value.filter(x => Number(x.status) === TodoStatus.Completed || x.status === 'Completed').length)
const progress = computed(() => nodes.value.length ? Math.round(completedCount.value / nodes.value.length * 100) : 0)
const positions = computed(() => {
  const result: Record<string, { x: number; y: number }> = {}
  const layouts = new Map((roadmap.value?.layouts ?? []).map(x => [x.todoId!, { x: x.x ?? 0, y: x.y ?? 0 }]))
  nodes.value.forEach((node, index) => {
    if (!node.uid) return
    result[node.uid] = layouts.get(node.uid) ?? { x: 40 + (index % 4) * 280, y: 36 + Math.floor(index / 4) * 160 }
  })
  return result
})
const canvasWidth = computed(() => Math.max(1120, ...Object.values(positions.value).map(p => p.x + 250)))
const canvasHeight = computed(() => Math.max(560, ...Object.values(positions.value).map(p => p.y + 140)))
const edges = computed(() => dependencies.value.flatMap(edge => {
  const from = positions.value[edge.predecessorId ?? '']
  const to = positions.value[edge.successorId ?? '']
  if (!from || !to) return []
  const blocked = nodeById.value.get(edge.successorId ?? '')?.isBlocked
  const x1 = from.x + 210, y1 = from.y + 54, x2 = to.x, y2 = to.y + 54
  return [{ id: edge.predecessorId + ':' + edge.successorId, d: `M ${x1} ${y1} C ${x1 + 65} ${y1}, ${x2 - 65} ${y2}, ${x2} ${y2}`, blocked }]
}))
const incoming = computed(() => dependencies.value.filter(x => x.successorId === selectedId.value))

function selectNode(uid?: string) {
  selectedId.value = uid ?? ''
  if (window.matchMedia('(max-width: 650px)').matches) mobileDetailOpen.value = true
}
function closeDetail() {
  selectedId.value = ''
  mobileDetailOpen.value = false
}
function clearSelection() { selectedId.value = '' }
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
function beginCanvasPan(event: PointerEvent) {
  if (event.pointerType !== 'mouse' || event.button !== 0) return
  const target = event.target as HTMLElement
  if (target.closest('.roadmap-node, .canvas-controls')) return
  const viewport = canvasViewport.value
  if (!viewport) return
  canvasPan.value = {
    pointerX: event.clientX,
    pointerY: event.clientY,
    scrollLeft: viewport.scrollLeft,
    scrollTop: viewport.scrollTop,
  }
  event.preventDefault()
  viewport.setPointerCapture(event.pointerId)
}
function moveCanvasPan(event: PointerEvent) {
  if (!canvasPan.value || !canvasViewport.value) return
  canvasViewport.value.scrollLeft = canvasPan.value.scrollLeft - (event.clientX - canvasPan.value.pointerX)
  canvasViewport.value.scrollTop = canvasPan.value.scrollTop - (event.clientY - canvasPan.value.pointerY)
}
function endCanvasPan() { canvasPan.value = null }
function toggleCanvasFullscreen() { canvasFullscreen.value = !canvasFullscreen.value }
function titleOf(todo: Partial<TodoDto>) { return todo.title || '未命名任务' }
function statusValue(todo: TodoDto) {
  if (todo.status === 'Completed' || Number(todo.status) === TodoStatus.Completed) return 3
  if (todo.status === 'Execute' || Number(todo.status) === TodoStatus.Execute) return 2
  if (todo.status === 'Wait' || Number(todo.status) === TodoStatus.Wait) return 1
  return 0
}
function statusLabel(todo: TodoDto) { return ['初始', '等待分配', '进行中', '已完成'][statusValue(todo)] }
function statusClass(todo: TodoDto) {
  if (statusValue(todo) === 3) return 'done'
  if (todo.isBlocked) return 'blocked'
  if (statusValue(todo) === 2) return 'active'
  return 'pending'
}
async function loadRoadmap(planId = selectedPlanId.value, showLoading = true) {
  const currentVersion = ++roadmapRequestVersion
  if (!planId) {
    roadmap.value = null
    selectedId.value = ''
    mobileDetailOpen.value = false
    loading.value = false
    return
  }
  roadmap.value = null
  selectedId.value = ''
  mobileDetailOpen.value = false
  if (showLoading) loading.value = true
  try {
    const result = await api.apiTodoRoadmapGet({ planId })
    if (currentVersion === roadmapRequestVersion) roadmap.value = result
  } catch (error) {
    if (currentVersion === roadmapRequestVersion) {
      ElMessage.error(error instanceof Error ? error.message : '公开路线图加载失败')
    }
  } finally {
    if (currentVersion === roadmapRequestVersion) loading.value = false
  }
}
async function refresh() {
  loading.value = true
  try {
    await store.fetchPlans()
    await loadRoadmap(selectedPlanId.value, false)
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '公开计划加载失败')
  } finally { loading.value = false }
}
async function changePlan(planId: string) {
  const currentChange = ++planChangeVersion
  loading.value = true
  try {
    await store.selectPlan(planId)
    if (currentChange !== planChangeVersion) return
    await loadRoadmap(planId, false)
  } catch (error) {
    if (currentChange === planChangeVersion) {
      ElMessage.error(error instanceof Error ? error.message : '计划切换失败')
    }
  } finally {
    if (currentChange === planChangeVersion) loading.value = false
  }
}
function handleCanvasKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape' && canvasFullscreen.value && !mobileDetailOpen.value) {
    canvasFullscreen.value = false
  }
}

onMounted(() => {
  refresh()
  window.addEventListener('pointermove', moveCanvasPan)
  window.addEventListener('pointerup', endCanvasPan)
  window.addEventListener('pointercancel', endCanvasPan)
  window.addEventListener('keydown', handleCanvasKeydown)
})
onBeforeUnmount(() => {
  window.removeEventListener('pointermove', moveCanvasPan)
  window.removeEventListener('pointerup', endCanvasPan)
  window.removeEventListener('pointercancel', endCanvasPan)
  window.removeEventListener('keydown', handleCanvasKeydown)
})
</script>

<template>
  <div class="roadmap-page">
    <header class="roadmap-header">
      <div><div class="eyebrow">MONIREPO / PUBLIC DEVELOPMENT ROADMAP</div><h1>路线图</h1><p>公开浏览计划、任务进度与前置依赖关系。</p></div>
      <div class="header-actions">
        <ElSelect :model-value="selectedPlanId" placeholder="选择计划" class="plan-select" @change="changePlan">
          <ElOption v-for="plan in plans" :key="plan.uid" :label="plan.name ?? '未命名计划'" :value="plan.uid!" />
        </ElSelect>
        <ElButton :icon="Refresh" @click="refresh">刷新</ElButton>
      </div>
    </header>
    <section class="stats-row">
      <div><span>当前计划</span><strong>{{ store.selectedPlan?.name ?? '未选择' }}</strong></div>
      <div><span>任务节点</span><strong>{{ nodes.length }}</strong></div>
      <div><span>已完成</span><strong>{{ completedCount }} / {{ nodes.length }}</strong></div>
      <div class="progress-stat"><span>完成进度</span><strong>{{ progress }}%</strong><div class="progress-track"><i :style="{ width: progress + '%' }" /></div></div>
    </section>
    <main class="roadmap-workspace" :class="{ 'has-detail': !!selected, 'is-fullscreen': canvasFullscreen }" v-loading="loading || store.loadingPlans">
      <section ref="canvasViewport" class="canvas-viewport" :class="{ panning: !!canvasPan }" @wheel.prevent="zoomCanvas" @pointerdown="beginCanvasPan">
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
            <defs><marker id="public-roadmap-arrow" markerWidth="8" markerHeight="8" refX="6" refY="3" orient="auto"><path d="M0,0 L0,6 L6,3 Z" fill="#80949a" /></marker></defs>
            <path v-for="edge in edges" :key="edge.id" :d="edge.d" :class="['dependency-edge', { blocked: edge.blocked }]" marker-end="url(#public-roadmap-arrow)" />
          </svg>
          <article v-for="node in nodes" :key="node.uid" class="roadmap-node"
            role="button"
            tabindex="0"
            :aria-label="`查看任务详情：${titleOf(node)}`"
            :class="[statusClass(node), { selected: selectedId === node.uid }]"
            :style="{ left: (positions[node.uid!]?.x ?? 0) + 'px', top: (positions[node.uid!]?.y ?? 0) + 'px' }"
            @click="selectNode(node.uid)"
            @keydown.enter.stop.prevent="selectNode(node.uid)"
            @keydown.space.stop.prevent="selectNode(node.uid)">
            <div class="node-top"><span>{{ node.isBlocked ? '等待前置' : statusLabel(node) }}</span><span>排序 {{ node.sortOrder ?? 0 }}</span></div>
            <h3>{{ titleOf(node) }}</h3>
            <p>{{ node.description || '暂无任务说明' }}</p>
            <div class="node-bottom"><span>{{ dependencies.filter(edge => edge.successorId === node.uid).length }} 项前置依赖</span><span v-if="node.uncompletedDependencyCount">{{ node.uncompletedDependencyCount }} 项未完成</span></div>
          </article>
          <div v-if="!nodes.length" class="empty-canvas">当前没有可公开展示的任务节点。</div>
        </div>
        </div>
      </section>
      <aside class="detail-panel" v-if="selected">
        <div class="detail-header"><div class="detail-kicker">PUBLIC TASK</div><ElButton text circle :icon="Close" aria-label="关闭任务详情" @click="closeDetail" /></div>
        <h2>{{ titleOf(selected) }}</h2>
        <p class="detail-description">{{ selected.description || '暂无任务说明' }}</p>
        <div class="detail-state" :class="statusClass(selected)">{{ selected.isBlocked ? '被前置任务阻塞' : statusLabel(selected) }}</div>
        <div class="detail-meta"><span>排序</span><strong>{{ selected.sortOrder ?? 0 }}</strong></div>
        <div class="detail-meta"><span>前置依赖数量</span><strong>{{ selected.incompleteDependencyCount ?? 0 }}</strong></div>
        <div class="dependency-section">
          <div class="section-heading"><strong>前置依赖</strong></div>
          <div v-if="incoming.length === 0" class="muted">没有前置依赖</div>
          <div v-for="edge in incoming" :key="edge.predecessorId" class="dependency-item">
            <span>{{ titleOf(nodeById.get(edge.predecessorId ?? '') ?? {}) }}</span>
            <ElTag v-if="nodeById.get(edge.predecessorId ?? '')?.status === 'Completed' || Number(nodeById.get(edge.predecessorId ?? '')?.status) === 3" type="success" size="small">已完成</ElTag>
            <ElTag v-else type="info" size="small">未完成</ElTag>
          </div>
          <p class="hint">依赖关系仅用于说明任务解锁条件，不代表父子归属。</p>
        </div>
      </aside>
    </main>
    <ElDialog
      v-model="mobileDetailOpen"
      class="mobile-detail-dialog"
      :show-close="true"
      :append-to-body="true"
      :lock-scroll="true"
      :close-on-click-modal="true"
      :close-on-press-escape="true"
      width="100%"
      title="任务详情"
      @closed="clearSelection"
    >
      <div v-if="selected" class="mobile-detail-content">
        <div class="detail-kicker">PUBLIC TASK</div>
        <h2>{{ titleOf(selected) }}</h2>
        <p class="detail-description">{{ selected.description || '暂无任务说明' }}</p>
        <div class="detail-state" :class="statusClass(selected)">{{ selected.isBlocked ? '被前置任务阻塞' : statusLabel(selected) }}</div>
        <div class="detail-meta"><span>排序</span><strong>{{ selected.sortOrder ?? 0 }}</strong></div>
        <div class="detail-meta"><span>前置依赖数量</span><strong>{{ selected.incompleteDependencyCount ?? 0 }}</strong></div>
        <div class="dependency-section">
          <div class="section-heading"><strong>前置依赖</strong></div>
          <div v-if="incoming.length === 0" class="muted">没有前置依赖</div>
          <div v-for="edge in incoming" :key="edge.predecessorId" class="dependency-item">
            <span>{{ titleOf(nodeById.get(edge.predecessorId ?? '') ?? {}) }}</span>
            <ElTag v-if="nodeById.get(edge.predecessorId ?? '')?.status === 'Completed' || Number(nodeById.get(edge.predecessorId ?? '')?.status) === 3" type="success" size="small">已完成</ElTag>
            <ElTag v-else type="info" size="small">未完成</ElTag>
          </div>
          <p class="hint">依赖关系仅用于说明任务解锁条件，不代表父子归属。</p>
        </div>
      </div>
    </ElDialog>
  </div>
</template>

<style scoped>
.roadmap-page { display:flex; flex-direction:column; gap:18px; padding:24px; height:100%; min-height:0; box-sizing:border-box; overflow-x:hidden; overflow-y:auto; -webkit-overflow-scrolling:touch; overscroll-behavior-y:contain; color:var(--el-text-color-primary); }
.roadmap-header { display:flex; justify-content:space-between; align-items:flex-end; gap:20px; flex-wrap:wrap; }
.eyebrow,.detail-kicker { color:var(--el-text-color-secondary); font-size:10px; letter-spacing:1.6px; }
.roadmap-header h1 { margin:7px 0; font-size:26px; }.roadmap-header p { margin:0; color:var(--el-text-color-secondary); font-size:13px; }
.header-actions { display:flex; gap:8px; flex-wrap:wrap; }.plan-select { width:240px; }
.stats-row { display:grid; grid-template-columns:repeat(4,minmax(130px,1fr)); gap:10px; }
.stats-row > div { padding:12px 15px; background:var(--el-bg-color); border:1px solid var(--el-border-color-light); border-radius:8px; display:flex; flex-direction:column; gap:5px; }
.stats-row span { color:var(--el-text-color-secondary); font-size:12px; }.stats-row strong { font-size:18px; }
.progress-track { height:4px; border-radius:5px; background:var(--el-fill-color); overflow:hidden; }.progress-track i { display:block; height:100%; background:var(--el-color-success); }
.roadmap-workspace { display:grid; grid-template-columns:minmax(0,1fr); min-height:600px; border:1px solid var(--el-border-color); border-radius:10px; overflow:hidden; background:var(--el-bg-color-page); }
.roadmap-workspace.has-detail { grid-template-columns:minmax(0,1fr) 300px; }
.roadmap-workspace.is-fullscreen { position:fixed; inset:0; z-index:3000; width:100vw; height:100dvh; min-height:0; border:0; border-radius:0; grid-template-columns:minmax(0,1fr); background:var(--el-bg-color-page); }
.roadmap-workspace.is-fullscreen .detail-panel { display:none; }
.canvas-viewport { position:relative; min-width:0; min-height:600px; overflow:auto; scrollbar-width:none; cursor:grab; }
.canvas-viewport.panning { cursor:grabbing; user-select:none; }
.roadmap-workspace.is-fullscreen .canvas-viewport { min-height:0; height:100%; }
.canvas-controls { opacity:0; pointer-events:none; transition:opacity .16s ease; position:sticky; top:10px; left:10px; z-index:5; display:flex; align-items:center; gap:6px; width:max-content; margin:10px 0 -42px 10px; padding:6px; border:1px solid var(--el-border-color); border-radius:8px; background:var(--el-bg-color); box-shadow:0 2px 8px #00000014; }
.canvas-viewport:hover .canvas-controls,
.canvas-viewport:focus-within .canvas-controls { opacity:1; pointer-events:auto; }
.canvas-controls span { min-width:42px; text-align:center; font-size:12px; color:var(--el-text-color-secondary); font-variant-numeric:tabular-nums; }
.canvas-zoom-layer { position:relative; }
.roadmap-canvas { position:relative; overflow:visible; min-width:0; min-height:560px; background-image:linear-gradient(var(--el-border-color-lighter) 1px,transparent 1px),linear-gradient(90deg,var(--el-border-color-lighter) 1px,transparent 1px); background-size:28px 28px; }
.edge-layer { position:absolute; inset:0; pointer-events:none; overflow:visible; }.dependency-edge { fill:none; stroke:var(--el-color-primary); stroke-width:2.2; opacity:.8; }.dependency-edge.blocked { stroke:var(--el-color-warning); stroke-dasharray:6 5; }
.roadmap-node { position:absolute; width:210px; min-height:108px; padding:12px; border:1px solid var(--el-border-color); border-left:4px solid var(--el-color-info); border-radius:8px; background:var(--el-bg-color); box-shadow:0 3px 12px #00000012; cursor:pointer; user-select:none; z-index:1; }
.roadmap-node.selected { outline:2px solid var(--el-color-primary); outline-offset:2px; }
.roadmap-node:focus-visible { outline:2px solid var(--el-color-primary); outline-offset:3px; }
.roadmap-node.done { border-left-color:var(--el-color-success); }.roadmap-node.active { border-left-color:var(--el-color-warning); }.roadmap-node.blocked { border-left-color:var(--el-color-danger); }
.node-top,.node-bottom { display:flex; justify-content:space-between; gap:8px; color:var(--el-text-color-secondary); font-size:10px; }.roadmap-node h3 { margin:9px 0 5px; font-size:14px; }.roadmap-node p { margin:0 0 8px; font-size:11px; color:var(--el-text-color-secondary); overflow:hidden; display:-webkit-box; -webkit-line-clamp:2; -webkit-box-orient:vertical; }
.empty-canvas { position:absolute; inset:0; display:grid; place-items:center; color:var(--el-text-color-secondary); }.detail-panel { padding:20px 16px; background:var(--el-bg-color); border-left:1px solid var(--el-border-color); }
.detail-header { display:flex; align-items:center; justify-content:space-between; gap:8px; }
.detail-panel h2 { font-size:19px; margin:9px 0; overflow-wrap:anywhere; }.detail-description { color:var(--el-text-color-secondary); font-size:13px; line-height:1.65; white-space:pre-wrap; }
.detail-state { display:inline-block; margin:8px 0 12px; padding:4px 8px; border-radius:5px; font-size:12px; background:var(--el-fill-color); }.detail-state.done { color:var(--el-color-success); }.detail-state.blocked { color:var(--el-color-danger); }.detail-state.active { color:var(--el-color-warning); }
.detail-meta { display:flex; justify-content:space-between; gap:8px; padding:8px 0; border-bottom:1px solid var(--el-border-color-lighter); font-size:12px; }.detail-meta span,.muted,.hint { color:var(--el-text-color-secondary); }
.dependency-section { border-top:1px solid var(--el-border-color); padding-top:12px; margin-top:14px; }.section-heading { display:flex; align-items:center; justify-content:space-between; }.dependency-item { display:flex; justify-content:space-between; align-items:center; gap:8px; padding:7px 0; font-size:12px; }.muted,.hint { font-size:12px; }.hint { line-height:1.6; }
@media (max-width:1050px) { .roadmap-workspace.has-detail { grid-template-columns:minmax(0,1fr); }.detail-panel { border-left:0; border-top:1px solid var(--el-border-color); }.stats-row { grid-template-columns:repeat(2,minmax(120px,1fr)); } }
@media (max-width:650px) { .roadmap-workspace.has-detail .detail-panel { display:none; } }
@media (max-width:650px) { .roadmap-header { align-items:stretch; }.header-actions { width:100%; }.plan-select { width:100%; }.stats-row { grid-template-columns:repeat(2,minmax(0,1fr)); }.roadmap-page { padding:14px; } }
</style>

<style>
@media (max-width: 650px) {
  .mobile-detail-dialog.el-dialog {
    display: flex;
    flex-direction: column;
    width: 100vw !important;
    max-width: 100vw;
    height: 100dvh;
    max-height: 100dvh;
    margin: 0 !important;
    border-radius: 0;
  }
  .mobile-detail-dialog .el-dialog__header {
    flex: 0 0 auto;
    margin-right: 0;
    padding: 18px 18px 12px;
    border-bottom: 1px solid var(--el-border-color-lighter);
  }
  .mobile-detail-dialog .el-dialog__body {
    flex: 1 1 auto;
    min-height: 0;
    padding: 20px 18px calc(24px + env(safe-area-inset-bottom, 0px));
    overflow-y: auto;
    overscroll-behavior: contain;
    -webkit-overflow-scrolling: touch;
  }
  .mobile-detail-content h2 {
    margin: 9px 0;
    font-size: 20px;
    overflow-wrap: anywhere;
  }
}


/* Shared AqLife guest UI theme */
.roadmap-page { background: var(--app-canvas); color: var(--app-text); gap: 20px; padding: clamp(14px, 2.5vw, 28px); }
.roadmap-header h1 { color: var(--app-text); font-size: clamp(25px, 3vw, 32px); font-weight: 680; letter-spacing: -.035em; }
.eyebrow,.detail-kicker { color: var(--app-accent); font-weight: 750; letter-spacing: .14em; }
.roadmap-header p { color: var(--app-text-muted); line-height: 1.7; }
.stats-row > div { min-width: 0; border-color: var(--app-border); border-radius: var(--app-radius-md); background: var(--app-surface); box-shadow: var(--app-shadow-sm); }
.stats-row span { color: var(--app-text-subtle); }
.stats-row strong { overflow-wrap: anywhere; color: var(--app-text); font-size: 19px; }
.progress-track { background: var(--app-border); }
.progress-track i { border-radius: inherit; background: var(--app-accent); }
.roadmap-workspace { border-color: var(--app-border); border-radius: var(--app-radius-lg); background: var(--app-surface); box-shadow: var(--app-shadow-sm); }
.roadmap-canvas { background-image: linear-gradient(var(--app-border) 1px, transparent 1px), linear-gradient(90deg, var(--app-border) 1px, transparent 1px); }
.canvas-controls { border-color: var(--app-border); border-radius: 10px; background: var(--app-surface); box-shadow: var(--app-shadow-md); }
.roadmap-node { border-color: var(--app-border-strong); border-radius: 11px; background: var(--app-surface); box-shadow: var(--app-shadow-sm); transition: box-shadow var(--app-transition), border-color var(--app-transition); }
.roadmap-node:hover { box-shadow: var(--app-shadow-md); }
.roadmap-node.selected { outline-color: var(--app-accent); }
.roadmap-node h3 { color: var(--app-text); }
.roadmap-node p,.node-top,.node-bottom { color: var(--app-text-muted); }
.detail-panel { background: var(--app-surface); border-color: var(--app-border); }
.detail-panel h2 { color: var(--app-text); }
.detail-description,.detail-meta span,.muted,.hint { color: var(--app-text-muted); }
.detail-meta,.dependency-section { border-color: var(--app-border); }
@media (max-width: 650px) {
  .roadmap-page { padding: 14px; gap: 14px; }
  .stats-row { gap: 8px; }
  .stats-row > div { padding: 11px 12px; }
  .roadmap-workspace { min-height: 460px; }
  .canvas-viewport { min-height: 460px; }
  .canvas-controls { opacity: 1; pointer-events: auto; }
}
</style>
