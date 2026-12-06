import { createApiConfiguration, resolveApiBasePath } from '@aqlife/api-client'
import { getRuntimeConfig } from '@/runtime-config'

export const apiConfiguration = createApiConfiguration({
  basePath: resolveApiBasePath(getRuntimeConfig().apiBaseUrl),
})
