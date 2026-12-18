import { execFileSync, spawn } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createServer } from 'vite';

const root = fileURLToPath(new URL('../../', import.meta.url));
const origin = 'https://localhost:5187';
const proxy = 'http://127.0.0.1:5098';
function credentials() {
  try {
    const { web } = JSON.parse(
      readFileSync(join(root, '.env.google.local'), 'utf8')
    );
    if (
      web?.client_id &&
      web.client_secret &&
      web.redirect_uris?.includes(origin + '/api/v2/auth/google/callback')
    )
      return web;
  } catch {
    // Do not print parse errors containing parts of the OAuth configuration.
  }
  throw new Error(
    'Kiểm tra OAuth Web client và callback trong .env.google.local.'
  );
}
function certificate() {
  const dir = mkdtempSync(join(tmpdir(), 'estudy-https-'));
  try {
    const pem = join(dir, 'localhost.pem');
    execFileSync(
      'dotnet',
      [
        'dev-certs',
        'https',
        '--export-path',
        pem,
        '--format',
        'PEM',
        '--no-password',
      ],
      { stdio: 'ignore' }
    );
    return {
      cert: readFileSync(pem),
      key: readFileSync(join(dir, 'localhost.key')),
    };
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}

if (!process.env.ConnectionStrings__PlatformDb)
  throw new Error(
    'Thiếu ConnectionStrings__PlatformDb cho SQL Server thử nghiệm.'
  );
const web = credentials();
const server = await createServer({
  root: join(root, 'client'),
  define: { 'import.meta.env.VITE_GOOGLE_SIGN_IN': '"true"' },
  server: {
    host: 'localhost',
    port: 5187,
    strictPort: true,
    https: certificate(),
    proxy: { '/api': proxy, '/health': proxy },
  },
});
const api = spawn(
  'dotnet',
  ['src/EStudy.Api/bin/Release/net10.0/EStudy.Api.dll'],
  {
    cwd: root,
    stdio: 'inherit',
    env: {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: 'Development',
      DOTNET_ENVIRONMENT: 'Development',
      Application__Mode: 'PlatformV2',
      ASPNETCORE_URLS: proxy,
      Email__PublicOrigin: origin,
      Google__ClientId: web.client_id,
      Google__ClientSecret: web.client_secret,
      Logging__LogLevel__Default: 'Warning',
    },
  }
);
api.once('exit', async code => {
  process.exitCode = code ?? 0;
  await server.close();
});
for (const signal of ['SIGINT', 'SIGTERM'])
  process.once(signal, () => api.kill());
try {
  await server.listen();
  server.printUrls();
} catch (error) {
  api.kill();
  throw error;
}
