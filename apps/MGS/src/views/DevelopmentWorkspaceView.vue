<script setup lang="ts">
import { ref } from 'vue'
import { ElTabPane, ElTabs } from 'element-plus'
import TodoView from '@/views/TodoView.vue'
import DevelopmentPlanView from '@/views/DevelopmentPlanView.vue'

const activeTab = ref('tasks')
</script>

<template>
  <div class="development-workspace">
    <ElTabs v-model="activeTab" class="workspace-tabs">
      <ElTabPane label="任务管理" name="tasks">
        <TodoView />
      </ElTabPane>
      <ElTabPane label="路线图与依赖" name="roadmap" lazy>
        <DevelopmentPlanView />
      </ElTabPane>
    </ElTabs>
  </div>
</template>

<style scoped>
.development-workspace { display:flex; flex-direction:column; width:100%; height:100%; min-height:0; overflow:hidden; }
.workspace-tabs { display:flex; flex:1; flex-direction:column; min-height:0; }
.workspace-tabs :deep(.el-tabs__content) { flex:1; min-height:0; overflow:auto; }
.workspace-tabs :deep(.el-tab-pane) { min-height:100%; }
</style>
