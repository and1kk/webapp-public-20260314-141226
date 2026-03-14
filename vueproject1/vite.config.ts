import { defineConfig } from 'vite';
import plugin from '@vitejs/plugin-vue';

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [plugin()],
  server: {
    port: 52356,
    proxy: {
      '/api': {
        target: 'http://localhost:5203',
        changeOrigin: true,
        secure: false
      },
      '/hubs': {
        target: 'http://localhost:5203',
        changeOrigin: true,
        secure: false,
        ws: true
      }
    }
  }
})
