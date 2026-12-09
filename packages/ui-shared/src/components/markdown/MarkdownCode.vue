<template>
  <div class="code-block" :class="`is-${theme}`">
    <header class="code-block__header">
      <span class="code-block__language">
        {{ language }}
      </span>

      <span class="code-block__title">
        {{ title }}
      </span>

      <div class="code-block__actions">
        <button
          class="code-block__copy"
          :class="{ 'is-copied': copied }"
          type="button"
          :title="copied ? '复制成功' : '复制代码'"
          :aria-label="copied ? '复制成功' : '复制代码'"
          @click="onCopy"
        >
          <!-- <Copy class="code-block__copy-icon" /> -->
          <ElIcon class="code-block__copy-icon">
            <CopyDocument/>
          </ElIcon>
        </button>
      </div>
    </header>

    <div class="code-block__body">
      <pre><code
        class="hljs"
        v-html="highlightedHTML"
      /></pre>
    </div>
  </div>
</template>

<script setup lang="ts">
import { notify } from '../../feedback/notification'
import { CopyDocument } from '@element-plus/icons-vue'
import { ref, computed } from 'vue'
import hljs from 'highlight.js'
// 引入你喜欢的代码高亮主题（highlight.js 内置了几十种主题，可以去 node_modules 里挑）
import 'highlight.js/styles/github.css'

// 1. 接收从父组件传来的纯文本代码和语言类型
const props = withDefaults(defineProps<{
  info: string
  infoType?: string
  title?: string
  theme?: 'light' | 'dark'
}>(), { theme: 'light' })
const theme = computed(() => props.theme)

const language = computed(() =>
  props.infoType?.trim() || 'text'
)

const copied = ref(false)

// 2. 核心：利用 highlight.js 将纯文本转换为带颜色标签的 HTML
const highlightedHTML = computed(() => {
  const lang = props.infoType
  const code = (props.info || '').replace(/\r?\n$/, '')

  if (lang && hljs.getLanguage(lang)) {
    try {
      return hljs.highlight(code, { language: lang }).value
    } catch {}
  }

  return hljs.highlightAuto(code).value
})

// 3. 复制功能稍作调整：直接复制传进来的 RawCode 纯文本
const onCopy = async () => {
  if (!props.info) return

  try {
    await navigator.clipboard.writeText(props.info)
    notify.success('代码已复制到剪贴板,若有建议请发信私聊,感谢支持!')
    copied.value = true
    setTimeout(() => {
      copied.value = false
    }, 1500)
  } catch {
    notify.error('复制失败，当前访问暂不支持')
  }
}
</script>

<style scoped>
.code-block {
  --code-header-bg: #edf1ee;
  --code-header-color: #536159;
  --code-body-bg: #f7f9f7;
  --code-text: #26332c;
  --code-border: #dce5de;
  margin: 1rem 0;
  overflow: hidden;
  border: 1px solid var(--code-border);
  border-radius: 8px;
  background: var(--code-body-bg);
}
.code-block.is-dark {
  --code-header-bg: #202a24;
  --code-header-color: #c1d0c6;
  --code-body-bg: #151d18;
  --code-text: #dce8df;
  --code-border: #35443a;
}
:global(html[data-theme='dark']) .code-block.is-light {
  --code-header-bg: #edf1ee;
  --code-header-color: #536159;
  --code-body-bg: #f7f9f7;
  --code-text: #26332c;
  --code-border: #dce5de;
}

.code-block__header {
  display: flex;
  align-items: center;

  min-height: 40px;

  background-color: var(--code-header-bg);
  color: var(--code-header-color);
  border-bottom: 1px solid var(--code-border);

  font-size: 0.9rem;
}

.code-block__language {
  padding: 0 1rem;

  font-weight: 500;
  text-transform: uppercase;
}

.code-block__title {
  flex: 1;

  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.code-block__actions {
  display: flex;
  align-items: center;
}

.code-block__copy {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 40px;
  height: 40px;
  padding: 0;

  border: 0;
  background: transparent;
  color: var(--code-header-color);

  cursor: pointer;
  transition: color 0.2s ease;
}

.code-block__copy:hover {
  color: var(--code-text);
}

.code-block__copy.is-copied {
  color: #67c23a;
}

.code-block__copy-icon {
  width: 16px;
  height: 16px;
}
 
.code-block__body {
  background-color: var(--code-body-bg);
  color: var(--code-text);
}

.code-block__body pre {
  margin: 0;
  padding: 0;

  overflow-x: auto;
}

.code-block__body :deep(code.hljs) {
  display: block;
  color: var(--code-text);

  box-sizing: border-box;
  padding: 1rem;

  background: transparent;
  color: var(--code-text);
}
</style>
