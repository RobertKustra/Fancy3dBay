// Runtime settings come from /config.js, rendered by the container from env vars, so one image runs in every environment.
export interface AppConfig {
  oidcAuthority: string
  oidcClientId: string
}

declare global {
  interface Window {
    __APP_CONFIG__?: Partial<AppConfig>
  }
}

export const config: AppConfig = {
  oidcAuthority: window.__APP_CONFIG__?.oidcAuthority ?? '',
  oidcClientId: window.__APP_CONFIG__?.oidcClientId ?? '',
}
