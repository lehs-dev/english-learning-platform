import { defineConfig } from 'vite';
import { routes } from './scripts/routes.mjs';

const proxy = {
  '/api': 'http://127.0.0.1:5080',
  '/health': 'http://127.0.0.1:5080',
};
export default defineConfig({
  define: { __ROUTES__: JSON.stringify(routes) },
  plugins: [
    {
      name: 'estudy-development',
      apply: 'serve',
      async configureServer(server) {
        if (server.config.mode === 'mock') {
          const { mockServer } = await import('./scripts/mock/server.mjs');
          server.middlewares.use(mockServer());
        }
      },
    },
  ],
  esbuild: { jsx: 'automatic' },
  server: { host: 'localhost', port: 5173, strictPort: true, proxy },
  preview: { host: 'localhost', port: 5173, strictPort: true, proxy },
});
