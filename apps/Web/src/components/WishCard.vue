<template>
    <ElCard shadow="hover" class="WishCard" :style="{backgroundImage: 'url(' + (props.wishImage)+')'}">
        <ElCol class="WishContent">{{ props.wishName }}</ElCol>
    </ElCard>
</template>
<script setup lang="ts">
const props = defineProps<{wishImage:string,wishName:string}>()

</script>

<style scoped>
.WishCard{
    position:sticky;
    height:30vh;
    background-repeat: no-repeat;
    background-size:cover;
    background-position: center;
}

.WishContent{
    width: 100%;
    position:absolute;
    bottom: 0;left: 0;
    background-color: rgba(255,255,255,0.5);
    text-align: center;
    padding: 0.5vh 0;
}


/* Shared AqLife guest UI theme */
.WishCard { position: relative; min-height: 220px; height: clamp(210px, 28vw, 320px); overflow: hidden; border: 1px solid var(--app-border); border-radius: var(--app-radius-md); background-color: var(--app-surface-muted); background-repeat: no-repeat; background-size: cover; background-position: center; box-shadow: var(--app-shadow-sm); transition: transform var(--app-transition), box-shadow var(--app-transition); }
.WishCard:hover { transform: translateY(-3px); box-shadow: var(--app-shadow-md); }
.WishCard :deep(.el-card__body) { position: absolute; inset: auto 0 0; padding: 0; }
.WishContent { display: block; width: 100%; padding: 16px 14px; background: linear-gradient(transparent, rgb(15 25 30 / 78%)); color: #fff; font-size: 14px; font-weight: 650; line-height: 1.5; text-align: left; text-shadow: 0 1px 3px rgb(0 0 0 / 35%); }
@media (prefers-reduced-motion: reduce) { .WishCard { transition: none; } .WishCard:hover { transform: none; } }
</style>