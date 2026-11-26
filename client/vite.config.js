import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

// Proxy /api sang ASP.NET Core để frontend và backend chạy cùng origin khi phát triển.
export default defineConfig({
  plugins: [vue()],
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5175'
    }
  }
})
