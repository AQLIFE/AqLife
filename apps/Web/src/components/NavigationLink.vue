<template>
  <RouterLink class="navigation-link" :to="props.route.path">
    <component :is="props.route.icon" class="navigation-icon" />
    <span class="navigation-label">{{ props.route.title }}</span>
  </RouterLink>
</template>
<script setup lang="ts">
import { type PropType } from 'vue'
import { type NavItemDto } from '@/types/navigation'
const props = defineProps({ route: { type:Object as PropType<NavItemDto>, required:true } })
</script>
<style scoped>
.navigation-link { position:relative; display:flex; width:100%; min-width:0; min-height:42px; align-items:center; gap:11px; padding:0 12px; border:1px solid transparent; border-radius:10px; color:var(--app-text-muted); font-size:13px; font-weight:560; text-decoration:none; transition:color 160ms ease,background 160ms ease; }
.navigation-link:hover { color:var(--app-accent); background:var(--app-surface-muted); }
.navigation-link.router-link-active { color:var(--app-accent); background:var(--app-accent-soft); font-weight:680; }
.navigation-link.router-link-active::before { position:absolute; top:9px; bottom:9px; left:0; width:3px; border-radius:0 4px 4px 0; background:var(--app-accent); content:""; }
.navigation-link:focus-visible { outline:2px solid var(--app-accent); outline-offset:2px; }
.navigation-icon { width:17px; height:17px; flex:0 0 auto; }
.navigation-label { min-width:0; overflow:hidden; text-overflow:ellipsis; white-space:nowrap; }
@media (max-width:760px) { .navigation-link { min-height:44px; padding:0 13px; } }
@media (prefers-reduced-motion:reduce) { .navigation-link { transition:none; } }
</style>