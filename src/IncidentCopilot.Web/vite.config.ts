import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api/orders': {
        target: 'http://localhost:5101',
        changeOrigin: true,
      },
      '/health/order': {
        target: 'http://localhost:5101',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/health\/order/, '/health'),
      },
      '/api/inventory': {
        target: 'http://localhost:5102',
        changeOrigin: true,
      },
      '/api/chaos': {
        target: 'http://localhost:5102',
        changeOrigin: true,
      },
      '/health/inventory': {
        target: 'http://localhost:5102',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/health\/inventory/, '/health'),
      },
    },
  },
});
