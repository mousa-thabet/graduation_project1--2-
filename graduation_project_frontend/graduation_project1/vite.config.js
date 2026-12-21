import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

const proxyTarget = process.env.VITE_DEV_PROXY_TARGET?.trim();

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: proxyTarget
    ? {
        proxy: {
          '/api': {
            target: proxyTarget,
            changeOrigin: true,
            secure: true,
            timeout: 120000,
            proxyTimeout: 120000,
          },
        },
      }
    : undefined,
})
