import vue from '@vitejs/plugin-vue'
import { loadEnv } from 'vite'
import { defineConfig } from 'vitest/config'

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  return {
    plugins: [vue()],
    server: {
      proxy: {
        '/api': env.CALENDAR_API_TARGET || 'http://localhost:5276',
      },
    },
    test: { include: ['src/**/*.test.ts'] },
  }
})
