import { defineConfig } from 'vite';

const proxy = {
  '/api': 'http://127.0.0.1:5080',
  '/health': 'http://127.0.0.1:5080',
};
export default defineConfig({
  esbuild: { jsx: 'automatic' },
  server: { host: 'localhost', port: 5173, strictPort: true, proxy },
  preview: { host: 'localhost', port: 5173, strictPort: true, proxy },
});
