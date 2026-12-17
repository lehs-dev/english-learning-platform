import { defineConfig } from 'vite';
import { routes } from './scripts/routes.mjs';

const proxy = {
  '/api': 'http://127.0.0.1:5080',
  '/health': 'http://127.0.0.1:5080',
};
export default defineConfig({
  define: { __ROUTES__: JSON.stringify(routes) },
  esbuild: { jsx: 'automatic' },
  server: { host: 'localhost', port: 5173, strictPort: true, proxy },
  preview: { host: 'localhost', port: 5173, strictPort: true, proxy },
});
