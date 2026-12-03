import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    // Forward /api requests to the API. The browser only talks to Vite, so the API needs no CORS settings.
    proxy: {
      '/api': process.env.API_URL ?? 'http://localhost:5080',
    },
    // Check files regularly, because change alerts from Windows folders can be missed in Docker.
    watch: {
      usePolling: process.env.VITE_USE_POLLING === 'true',
    },
  },
});
