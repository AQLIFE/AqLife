<template>
    <nav class="navigation-bar">
        <NavigationLink v-for="(item, index) in navList" :key="item.path" :route="item" :tabindex="index + 2" />
    </nav>
</template>

<script lang="ts" setup>
import NavigationLink from '@/components/NavigationLink.vue';
import { useNavigation } from '@/composables/useNavigation';

const { navList } = useNavigation();

</script>

<style scoped>
.navigation-bar {
  width: 100%;
  height: 60px;

  display: flex;
  align-items: center;
  justify-content: center;

  overflow-x: auto;
  overflow-y: hidden;
  scrollbar-width: none;
}

.navigation-bar::-webkit-scrollbar {
  display: none;
}

.navigation-bar :deep(*) {
  flex-shrink: 0;
}

@media (max-width: 900px) {
  .navigation-bar {
    height: auto;
    flex-direction: column;
    align-items: stretch;
    justify-content: flex-start;
    padding: 6px 10px;
    gap: 2px;
  }

  .navigation-bar :deep(.navigation-link) {
    width: 100%;
    height: auto;
    min-height: 44px;
    justify-content: flex-start;
    border-radius: 6px;
  }
}


/* Shared AqLife guest UI theme */
.navigation-bar { height: 64px; gap: 3px; padding: 0 10px; }
@media (max-width: 900px) { .navigation-bar { height: auto; min-height: 0; padding: 8px 10px; gap: 4px; overflow-x: hidden; overflow-y: visible; } }
</style>