import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { defineConfig, mergeConfig } from 'vite'
import vueDevTools from 'vite-plugin-vue-devtools'
import { createAqlifeViteConfig, getAqlifeAppEnvironment } from '../../config/vite/base.ts'
import { getAqlifeHttpsOptions } from '../../config/vite/https.ts'

const appRoot = path.dirname(fileURLToPath(import.meta.url))

export default defineConfig(({ command }) => {
  const appEnvironment = getAqlifeAppEnvironment()
  // HTTPS certificates are only needed by the local development server, not by production builds.
  const useHttps = command === 'serve' && appEnvironment === 'prod'
  const isGitHubPages = process.env.GITHUB_PAGES === 'true'

  return mergeConfig(createAqlifeViteConfig(appRoot, { port: 5173 }), {
    base: isGitHubPages ? '/AqLife/' : '/',
    plugins: [vueDevTools()],
    server: {
      ...(useHttps ? { https: getAqlifeHttpsOptions() } : {}),
      allowedHosts: ['.trycloudflare.com'],
    },
  })
})
