<template>
  <main class="home">
    <header class="home-header">
      <div class="brand">
        <span class="brand-mark">A</span>
        <span class="brand-name">AqLife</span>
      </div>
      <span class="header-caption">A LITTLE INSPIRATION, EVERY DAY.</span>
    </header>

    <section class="daily-layout">
      <!-- 每日语录 -->
      <article class="corpus-card">
        <div class="card-eyebrow">
          <span class="eyebrow-line"></span>
          <span>DAILY THOUGHT</span>
        </div>

        <div class="corpus-content">
          <template v-if="corpus">
            <span class="quote-mark">“</span>
            <p class="corpus-text">{{ corpus }}</p>
            <span class="quote-mark quote-end">”</span>
          </template>

          <p v-else-if="loading" class="placeholder-text">
            正在寻找今天的灵感……
          </p>

          <p v-else class="placeholder-text">
            今天也值得认真生活。
          </p>
        </div>

        <footer class="corpus-footer">
          <span class="footer-dot"></span>
          <span>WORDS TO LIVE BY</span>
        </footer>
      </article>

      <!-- 每日壁纸 -->

      <!-- 每日壁纸 -->
      <article class="wallpaper-card">
        <img v-if="bingWallpaper?.imageUrl" class="wallpaper-image" :src="bingWallpaper.imageUrl"
          :alt="bingWallpaper.title || 'Bing 每日精选壁纸'" @error="wallpaperImageError = true"
          v-show="!wallpaperImageError" />

        <div v-if="!bingWallpaper?.imageUrl || wallpaperImageError" class="wallpaper-placeholder">
          <span>{{ loading ? '正在加载今日风景…' : '今日风景暂不可用' }}</span>
        </div>

        <div class="wallpaper-overlay">
          <div class="wallpaper-info">
            <span class="wallpaper-label">PICTURE OF THE DAY</span>

            <h2 class="wallpaper-title">
              {{ bingWallpaper?.title || 'A moment of beauty.' }}
            </h2>

            <a v-if="bingWallpaper?.sourceUrl" class="wallpaper-source" :href="bingWallpaper.sourceUrl" target="_blank"
              rel="noopener noreferrer">
              <span>{{ bingWallpaper.copyright || 'Image source: Bing' }}</span>
              <span class="source-arrow">↗</span>
            </a>

            <span v-else-if="bingWallpaper?.copyright" class="wallpaper-source">
              {{ bingWallpaper.copyright }}
            </span>
          </div>
        </div>
      </article>

    </section>

    <footer class="home-footer">
      <span>MAKE TODAY MEAN SOMETHING.</span>
      <span>© AqLife</span>
    </footer>
  </main>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { CorpusApi, FileApi, type BingWallpaperResult } from '@/api'
import { apiConfiguration } from '@/services/api'

const corpusAPI = new CorpusApi(apiConfiguration)
const fileAPI = new FileApi(apiConfiguration)
const wallpaperImageError = ref(false)
const corpus = ref<string>()
const bingWallpaper = ref<BingWallpaperResult>()
const loading = ref(true)

onMounted(async () => {
  const results = await Promise.allSettled([
    corpusAPI.apiCorpusRandomGet(),
    fileAPI.apiFileDailyPicGet(),
  ])

  if (results[0].status === 'fulfilled') {
    corpus.value = results[0].value
  } else {
    console.error('[HomeView] 获取每日语录失败', results[0].reason)
  }

  if (results[1].status === 'fulfilled') {
    bingWallpaper.value = results[1].value
  } else {
    console.error('[HomeView] 获取每日壁纸失败', results[1].reason)
  }

  loading.value = false
})
</script>

<style scoped>
.home {
  width: min(1200px, calc(100% - 48px));
  min-height: calc(100vh - 64px);
  margin: 0 auto;
  padding: clamp(32px, 6vh, 64px) 0 24px;
  display: flex;
  flex-direction: column;
  justify-content: center;
  gap: 32px;
  color: var(--app-text);
}

/* Header */

.home-header,
.home-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.brand {
  display: flex;
  align-items: center;
  gap: 12px;
}

.brand-mark {
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: var(--app-accent);
  color: white;
  font-family: Georgia, serif;
  font-size: 21px;
}

.brand-name {
  font-size: 19px;
  font-weight: 650;
  letter-spacing: -0.5px;
}

.header-caption,
.home-footer {
  font-size: 10px;
  font-weight: 600;
  letter-spacing: 2px;
  color: var(--app-text-muted, var(--app-text));
  opacity: 0.65;
}

/* Main layout */

.daily-layout {
  display: grid;
  grid-template-columns: minmax(0, 0.85fr) minmax(0, 1.15fr);
  gap: 20px;
  min-height: 480px;
}

/* Corpus card */

.corpus-card {
  position: relative;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  min-width: 0;
  padding: clamp(28px, 4vw, 52px);
  border: 1px solid var(--app-border);
  border-radius: var(--app-radius-lg);
  background: var(--app-surface);
  box-shadow: var(--app-shadow-sm);
  overflow: hidden;
}

.card-eyebrow {
  display: flex;
  align-items: center;
  gap: 12px;
  color: var(--app-accent);
  font-size: 10px;
  font-weight: 700;
  letter-spacing: 2.5px;
}

.eyebrow-line {
  width: 24px;
  height: 1px;
  background: currentColor;
}

.corpus-content {
  margin: 36px 0;
}

.quote-mark {
  display: block;
  height: 38px;
  color: var(--app-accent);
  font-family: Georgia, serif;
  font-size: 64px;
  line-height: 1;
  opacity: 0.7;
}

.corpus-text {
  margin: 18px 0;
  font-family: Georgia, "Noto Serif SC", serif;
  font-size: clamp(22px, 2.5vw, 30px);
  line-height: 1.9;
  font-weight: 400;
  letter-spacing: 1px;
  overflow-wrap: anywhere;
}

.quote-end {
  text-align: right;
}

.placeholder-text {
  color: var(--app-text);
  opacity: 0.5;
  font-family: Georgia, "Noto Serif SC", serif;
  font-size: 20px;
  line-height: 1.8;
}

.corpus-footer {
  display: flex;
  align-items: center;
  gap: 10px;
  color: var(--app-text);
  opacity: 0.5;
  font-size: 9px;
  letter-spacing: 2px;
  font-weight: 600;
}

.footer-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--app-accent);
}

/* Wallpaper card */

.wallpaper-card {
  position: relative;
  min-width: 0;
  min-height: 480px;
  border-radius: var(--app-radius-lg);
  overflow: hidden;
  background: var(--app-surface);
  box-shadow: var(--app-shadow-sm);
}

.wallpaper-image {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  transition: transform 700ms ease;
}

.wallpaper-card:hover .wallpaper-image {
  transform: scale(1.035);
}

.wallpaper-placeholder {
  position: absolute;
  inset: 0;
  display: grid;
  place-items: center;
  color: var(--app-text);
  opacity: 0.55;
  font-size: 14px;
}

/* 修改的样式*/
.wallpaper-overlay {
  position: absolute;
  inset: auto 0 0;
  padding: 90px 32px 30px;
  color: white;
  background: linear-gradient(
    to top,
    rgb(0 0 0 / 78%) 0%,
    rgb(0 0 0 / 35%) 55%,
    transparent 100%
  );
}

.wallpaper-info {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 12px;
}

.wallpaper-label {
  font-size: 9px;
  font-weight: 700;
  letter-spacing: 2.5px;
  opacity: 0.8;
}

.wallpaper-title {
  margin: 0;
  font-family: Georgia, "Noto Serif SC", serif;
  font-size: clamp(22px, 3vw, 32px);
  font-weight: 400;
  line-height: 1.4;
  text-shadow: 0 2px 12px rgb(0 0 0 / 20%);
}

.wallpaper-source {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  max-width: 100%;
  color: rgb(255 255 255 / 80%);
  font-size: 11px;
  line-height: 1.6;
  text-decoration: none;
  transition: color 180ms ease;
}

.wallpaper-source:hover {
  color: white;
}

.source-arrow {
  flex-shrink: 0;
  transition: transform 180ms ease;
}

.wallpaper-source:hover .source-arrow {
  transform: translate(2px, -2px);
}


/* .wallpaper-label {
  font-size: 9px;
  font-weight: 700;
  letter-spacing: 2.5px;
  opacity: 0.85;
} */

/* .wallpaper-title {
  font-family: Georgia, serif;
  font-size: clamp(22px, 3vw, 32px);
  letter-spacing: 0.5px;
} */

/* Footer */

.home-footer {
  padding-top: 8px;
}

/* Responsive */

@media (max-width: 760px) {
  .home {
    width: calc(100% - 32px);
    min-height: auto;
    padding: 28px 0 20px;
    gap: 24px;
  }

  .header-caption {
    font-size: 8px;
    letter-spacing: 1px;
  }

  .daily-layout {
    grid-template-columns: 1fr;
    gap: 16px;
  }

  .corpus-card {
    min-height: 320px;
    padding: 30px 26px;
  }

  .corpus-content {
    margin: 28px 0;
  }

  .corpus-text {
    font-size: 23px;
  }

  .wallpaper-card {
    min-height: 340px;
  }

  .wallpaper-overlay {
    padding: 48px 24px 24px;
  }
}

@media (max-width: 420px) {
  .home-footer {
    font-size: 8px;
    letter-spacing: 1px;
  }

  .wallpaper-card {
    min-height: 260px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .wallpaper-image {
    transition: none;
  }
}
</style>
