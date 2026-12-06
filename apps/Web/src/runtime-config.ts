export interface RuntimeConfig {
  apiBaseUrl: string
}

let runtimeConfig: RuntimeConfig | undefined

export function setRuntimeConfig(config: RuntimeConfig): void {
  runtimeConfig = config
}

export function getRuntimeConfig(): RuntimeConfig {
  if (!runtimeConfig) {
    throw new Error('Runtime configuration has not been loaded')
  }

  return runtimeConfig
}
