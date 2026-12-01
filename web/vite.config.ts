/// <reference types="vitest/config" />
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';

// The production build is served by Twin.Web (src/Twin.Web/wwwroot), so the API and the app share one origin.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  build: { outDir: '../src/Twin.Web/wwwroot', emptyOutDir: true },
  server: { proxy: { '/api': 'http://localhost:5080' } },
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: ['./src/test-setup.ts'],
    css: false,
  },
});
