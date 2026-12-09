<template>
    <RouterLink class="navigation-link" :to="props.route.path">
        <component :is="props.route.icon" class="navigation-icon" />
        <span class="navigation-label">{{ props.route.title }}</span>
    </RouterLink>
</template>

<script setup lang="ts">
import { type PropType } from 'vue';
import {type NavItemDto} from '@/types/navigation'

const props = defineProps({
    route: {type:Object as PropType<NavItemDto>,required:true}
});
</script>

<style lang="css" scoped>
.navigation-link {
  position: relative;
  min-width: 0;
  height: 48px;
  padding: 0 18px;
  margin: 6px 4px;
  border: 1px solid transparent;
  border-radius: 9px;
  font-size: 0.95rem;
  font-weight: 500;
  color: var(--el-text-color-regular);

  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 9px;
  text-decoration: none;
  white-space: nowrap;
  transition:
    color 160ms ease,
    background-color 160ms ease,
    border-color 160ms ease;
}

.navigation-link:hover {
  color: var(--el-color-primary);
  background: var(--el-fill-color-light);
}

.navigation-link.router-link-active {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-color: var(--el-color-primary-light-7);
}

.navigation-link:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 2px;
}

.navigation-icon {
  width: 18px;
  height: 18px;
  flex: 0 0 auto;
}

.navigation-label {
  overflow: hidden;
  text-overflow: ellipsis;
}

@media (max-width: 900px) {
  .navigation-link {
    width: 100%;
    min-height: 44px;
    height: auto;
    justify-content: flex-start;
    padding: 10px 14px;
    margin: 0;
    border-radius: 7px;
  }

  .navigation-link.router-link-active {
    border-color: transparent;
    border-left: 3px solid var(--el-color-primary);
    padding-left: 11px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .navigation-link {
    transition: none;
  }
}


/* Shared AqLife guest UI theme */
.navigation-link { height: 44px; padding: 0 16px; margin: 0 3px; border-radius: 9px; color: var(--app-text-muted); font-size: 13px; font-weight: 570; }
.navigation-link:hover { color: var(--app-accent); background: var(--app-surface-muted); }
.navigation-link.router-link-active { color: var(--app-accent); background: var(--app-accent-soft); border-color: transparent; font-weight: 650; }
.navigation-icon { width: 17px; height: 17px; }
@media (max-width: 900px) { .navigation-link { min-height: 44px; padding: 10px 13px; } .navigation-link.router-link-active { border-left-width: 3px; padding-left: 10px; } }
</style>
