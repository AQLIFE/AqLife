<template>
  <aside class="sidebar" :class="{ 'is-collapsed': collapsed }">
    <div class="brand">
      <div class="brand-mark">M</div>
      <div v-if="!collapsed" class="brand-copy">
        <strong>MGS</strong>
        <span>Management Studio</span>
      </div>
      <ElButton
        class="collapse-toggle"
        text
        circle
        :icon="collapsed ? Expand : Fold"
        :aria-label="collapsed ? '展开导航栏' : '折叠导航栏'"
        :title="collapsed ? '展开导航栏' : '折叠导航栏'"
        @click="toggleCollapsed"
      />
    </div>

    <nav class="nav">
      <section v-for="(group, groupIndex) in navGroups" :key="group.title" class="nav-group">
        <div v-if="collapsed && groupIndex > 0" class="nav-divider" aria-hidden="true" />
        <div v-else-if="!collapsed" class="nav-section">{{ group.title }}</div>
        <RouterLink
          v-for="item in group.items"
          :key="item.path"
          class="nav-item"
          :to="item.path"
          :title="collapsed ? String(item.meta.navTitle) : undefined"
        >
          <ElIcon><component :is="resolveIcon(item.meta.navIcon)" /></ElIcon>
          <span v-if="!collapsed">{{ item.meta.navTitle }}</span>
        </RouterLink>
      </section>
    </nav>

    <div
      class="sidebar-footer"
      role="timer"
      :aria-label="`Time remaining ${formattedTime}`"
      :title="collapsed ? `Time remaining ${formattedTime}` : undefined"
    >
      <ElIcon class="timer-icon" :class="{ 'is-urgent': remainingSeconds > 0 && remainingSeconds < 10 * 60 }"><Clock /></ElIcon>
      <div v-if="!collapsed" class="timer-copy">
        <span class="timer-label">Time remaining</span>
        <strong class="timer-value">{{ formattedTime }}</strong>
      </div>
    </div>
  </aside>
</template>

<script setup lang="ts">
import { computed, onUnmounted, ref, watch, type Component } from 'vue'
import { ElIcon, ElMessageBox } from 'element-plus'
import { Clock, Expand, Fold } from '@element-plus/icons-vue'
import { useRouter } from 'vue-router'
import { MgsIconName, mgsIconRegistry } from '@aqlife/icons'
import { useAccountStore } from '@/stores/useAccountStore'

const router = useRouter()
const accountStore = useAccountStore()
const collapsed = ref(typeof localStorage !== 'undefined' && localStorage.getItem('mgs-sidebar-collapsed') === 'true')

function toggleCollapsed() {
  collapsed.value = !collapsed.value
  localStorage.setItem('mgs-sidebar-collapsed', String(collapsed.value))
}

// 后端签发的 JWT 有效期为 1 小时。优先读取 JWT exp，确保倒计时与令牌过期时间一致。
const FALLBACK_SESSION_DURATION_MS = 60 * 60 * 1000
const remainingSeconds = ref(0)
let countdownInterval: ReturnType<typeof setInterval> | undefined
let expirationDialogVisible = false

const navGroups = computed(() => {
  const groups = new Map<string, { title: string; items: ReturnType<typeof router.getRoutes> }>()

  const visibleRoutes = router.getRoutes()
    .filter(route => route.meta.showInNav && route.meta.navTitle && route.meta.navIcon)
    .sort((a, b) => (a.meta.order ?? 0) - (b.meta.order ?? 0))

  for (const route of visibleRoutes) {
    const title = route.meta.navSection || 'OTHER'
    const group = groups.get(title) ?? { title, items: [] }
    group.items.push(route)
    groups.set(title, group)
  }

  return [...groups.values()]
})

const formattedTime = computed(() => {
  const minutes = Math.floor(remainingSeconds.value / 60)
  const seconds = remainingSeconds.value % 60
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`
})

function resolveIcon(icon: MgsIconName | Component) {
  return typeof icon === 'string'
    ? mgsIconRegistry[icon as MgsIconName]
    : icon
}

function stopCountdown() {
  if (countdownInterval) {
    clearInterval(countdownInterval)
    countdownInterval = undefined
  }
}

function getTokenExpirationTime(token: string): number | null {
  try {
    const payloadSegment = token.split('.')[1]
    if (!payloadSegment) return null

    const base64 = payloadSegment
      .replace(/-/g, '+')
      .replace(/_/g, '/')
      .padEnd(Math.ceil(payloadSegment.length / 4) * 4, '=')
    const payload = JSON.parse(atob(base64)) as { exp?: unknown }
    const expirationSeconds = Number(payload.exp)

    return Number.isFinite(expirationSeconds) && expirationSeconds > 0
      ? expirationSeconds * 1000
      : null
  } catch {
    return null
  }
}

async function handleSessionExpired() {
  if (expirationDialogVisible) return

  expirationDialogVisible = true
  stopCountdown()

  try {
    await ElMessageBox.alert(
      '登录已到期，请重新登录',
      '登录已到期',
      {
        confirmButtonText: '确认',
        showClose: false,
        closeOnClickModal: false,
        closeOnPressEscape: false,
        closeOnHashChange: false,
        modalClass: 'mgs-session-expired-overlay',
        type: 'warning',
      },
    )
  } finally {
    // 弹窗不提供其他关闭方式，正常情况下只能由“确认”按钮触发后续操作。
    accountStore.clearToken()
    await router.replace('/login')
    expirationDialogVisible = false
  }
}

function updateRemainingTime(endTime: number) {
  remainingSeconds.value = Math.max(0, Math.ceil((endTime - Date.now()) / 1000))

  if (remainingSeconds.value === 0) {
    stopCountdown()
    void handleSessionExpired()
  }
}

function startCountdown(token: string) {
  stopCountdown()

  const tokenExpirationTime = getTokenExpirationTime(token)
  const endTime = tokenExpirationTime ?? Date.now() + FALLBACK_SESSION_DURATION_MS

  updateRemainingTime(endTime)

  if (remainingSeconds.value > 0) {
    countdownInterval = setInterval(() => updateRemainingTime(endTime), 1000)
  }
}

watch(
  () => accountStore.bearerToken,
  token => {
    if (token) {
      expirationDialogVisible = false
      startCountdown(token)
    } else {
      stopCountdown()
      remainingSeconds.value = 0
    }
  },
  { immediate: true },
)

onUnmounted(stopCountdown)
</script>

<style scoped>
.sidebar {
  width: 236px;
  min-width: 236px;
  transition: width .2s ease, min-width .2s ease;
  height: 100vh;
  box-sizing: border-box;
  display: flex;
  flex-direction: column;
  padding: 18px 12px 14px;
  background: var(--mgs-surface);
  border-right: 1px solid var(--mgs-border);
}
.sidebar.is-collapsed { width:68px;min-width:68px;padding-right:8px;padding-left:8px; }
.brand { display:flex; align-items:center; gap:10px; padding:4px 10px 24px; }
.is-collapsed .brand { justify-content:center;padding-right:0;padding-left:0;flex-wrap:wrap;row-gap:12px; }
.collapse-toggle { flex-shrink:0;margin-left:auto; }
.is-collapsed .collapse-toggle { margin-left:0; }
.brand-mark { width:30px;height:30px;border-radius:8px;display:grid;place-items:center;background:var(--mgs-text);color:#fff;font-weight:700; }
.brand-copy { display:flex;flex-direction:column;line-height:1.1; }
.brand-copy strong { font-size:15px;letter-spacing:.02em; }
.brand-copy span { margin-top:4px;font-size:11px;color:var(--mgs-muted); }
.nav { display:flex;flex-direction:column;gap:3px; }
.is-collapsed .nav { align-items:center; }
.is-collapsed .nav-group { width:100%; }
.is-collapsed .nav-item { justify-content:center;padding:0; }
.is-collapsed .sidebar-footer { justify-content:center;padding-right:0;padding-left:0; }
.nav-group + .nav-group { margin-top:12px; }
.is-collapsed .nav-group + .nav-group { margin-top:0; }
.nav-divider { width:24px;height:0;margin:10px auto 9px;border-top:1px solid var(--mgs-border); }
.nav-section { margin:8px 10px 5px;font-size:10px;font-weight:700;letter-spacing:.12em;color:var(--mgs-muted); }
.nav-item { display:flex;align-items:center;gap:10px;height:38px;padding:0 10px;border-radius:8px;color:var(--mgs-secondary);text-decoration:none;font-size:13px;transition:.15s ease; }
.nav-item:hover { background:var(--mgs-surface-soft);color:var(--mgs-text); }
.nav-item.router-link-active { background:var(--mgs-accent-soft);color:var(--mgs-accent);font-weight:600; }
.nav-item.router-link-active .el-icon { color:var(--mgs-accent); }
.nav-item .el-icon { font-size:16px; }
.sidebar-footer { margin-top:auto;padding:10px;display:flex;align-items:center;gap:9px;border-top:1px solid var(--mgs-border); }
.timer-icon { color:var(--mgs-accent);font-size:17px;transition:color .15s ease; }
.timer-icon.is-urgent { color:var(--mgs-danger); }
.timer-copy { min-width:0;display:flex;flex-direction:column;gap:3px; }
.timer-label { color:var(--mgs-muted);font-size:10px;letter-spacing:.04em; }
.timer-value { color:var(--mgs-text);font-size:15px;font-variant-numeric:tabular-nums;letter-spacing:.04em; }

:global(.mgs-session-expired-overlay) {
  background-color: rgb(15 23 42 / 20%) !important;
  backdrop-filter: blur(5px);
  -webkit-backdrop-filter: blur(5px);
}
</style>
