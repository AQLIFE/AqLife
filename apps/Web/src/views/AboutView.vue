<template>
    <ElCol class="about-page">
        <ElDescriptions title="项目信息" :border="true" :column="2">
            <ElDescriptionsItem label="前端组成">
                <ElTag @type="skillManager.getSkillColor(skills[0])">Vue3</ElTag>
                <ElTag>ElementPlus</ElTag>
                <ElTag type="success">Vue-Router</ElTag>
                <ElTag type="warning">Pinia</ElTag>
                <ElTag>TypeScript</ElTag>
            </ElDescriptionsItem>
            <ElDescriptionsItem label="前端打包工具">
                <ElTag @type="skillManager.getSkillColor(skills[1])">Vite</ElTag>
            </ElDescriptionsItem>
            <ElDescriptionsItem label="字体信息">
                <ElLink type="warning" target="_blank" title="导航到所属组织" href="https://unifoundry.com/unifont/index.html" underline="hover">Unifoundry</ElLink>
                <span>&nbsp;&nbsp;</span>
                <ElLink type="warning" target="_blank" title="导航到所属组织" href="https://github.com/microsoft/cascadia-code" underline="hover">Cascadia PL</ElLink>
            </ElDescriptionsItem>
            <ElDescriptionsItem label="后端组成">
                <ElTag>ASP.NET WEB API</ElTag>
                <ElTag @type="skillManager.getSkillColor('Mysql')">Mysql</ElTag>
            </ElDescriptionsItem>
        </ElDescriptions>

        <!-- <TreeView/> -->
    </ElCol>
</template>

<script lang="ts" setup>
// import TreeView from './TreeView.vue';
import { skillManager, skills } from '@/data/skillTagData'
import { ElCol,ElLink, ElTag, ElDescriptions, ElDescriptionsItem } from 'element-plus';

</script>

<style scoped>
.el-tag {
    margin-right: 10px;
}


/* Shared AqLife guest UI theme */
.about-page { display: block; width: min(100%, 1040px); margin: 0 auto; padding: clamp(18px, 3vw, 34px); }
.about-page :deep(.el-descriptions) { overflow: hidden; border: 1px solid var(--app-border); border-radius: var(--app-radius-lg); background: var(--app-surface); box-shadow: var(--app-shadow-sm); }
.about-page :deep(.el-descriptions__title) { color: var(--app-text); font-size: 17px; font-weight: 680; }
.about-page :deep(.el-descriptions__header) { margin: 0; padding: 18px 20px; border-bottom: 1px solid var(--app-border); }
.about-page :deep(.el-descriptions__body) { background: var(--app-surface); }
.about-page :deep(.el-descriptions__label) { width: 140px; color: var(--app-text-muted); background: var(--app-surface-muted); }
.about-page :deep(.el-descriptions__content) { color: var(--app-text); }
.about-page :deep(.el-descriptions__cell) { border-color: var(--app-border) !important; }
.about-page :deep(.el-tag) { margin: 4px 7px 4px 0; border-radius: 6px; }
@media (max-width: 600px) {
  .about-page { padding: 14px; }
  .about-page :deep(.el-descriptions__label) { width: 92px; }
  .about-page :deep(.el-descriptions__cell) { padding: 10px 9px; }
}
</style>