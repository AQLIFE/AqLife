<template>
  <nav class="navigation-bar" aria-label="主导航">
    <NavigationLink v-for="(item, index) in navList" :key="item.path" :route="item" :tabindex="index + 2" />
  </nav>
</template>
<script lang="ts" setup>
import NavigationLink from '@/components/NavigationLink.vue'
import { useNavigation } from '@/composables/useNavigation'
const { navList } = useNavigation()
</script>
<style scoped>
.navigation-bar { display:flex; width:100%; min-width:0; flex-direction:column; align-items:stretch; gap:5px; overflow:visible; }
.navigation-bar :deep(.navigation-link) { width:100%; }
@media (max-width:760px) { .navigation-bar { padding:9px 13px; gap:4px; } }
</style>