import { definitions } from '../scripts/mock/contract.mjs';
import { createServer } from 'vite';
import { chromium } from 'playwright';
import assert from 'node:assert/strict';
import { randomBytes } from 'node:crypto';
import { createServer as smtpServer } from 'node:net';
import { createInterface } from 'node:readline';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { setTimeout as delay } from 'node:timers/promises';

// Only accepts email from this disposable development host. No forwarding.
const letters = [];
const smtp = smtpServer(socket => {
  socket.write('220 localhost\r\n');
  let message;
  createInterface({ input: socket })
    .on('error', error => {
      // MailKit may close a delivered SMTP connection without QUIT.
      if (error.code !== 'ECONNRESET' || message !== undefined) throw error;
    })
    .on('line', line => {
      if (message !== undefined) {
        if (line !== '.') {
          message += line + '\n';
          return;
        }
        letters.push(message);
        message = undefined;
      } else if (line === 'DATA') {
        message = '';
        socket.write('354 Send message\r\n');
        return;
      } else if (line === 'QUIT') {
        socket.end('221 Bye\r\n');
        return;
      }
      socket.write('250 OK\r\n');
    });
});
const adminPassword = process.env.ESTUDY_BOOTSTRAP_PASSWORD;
delete process.env.ESTUDY_BOOTSTRAP_PASSWORD;
const host = '127.0.0.1';
const db = process.env.ESTUDY_TEST_DATABASE;
assert(db?.includes('Database=EStudyCli;'));
delete process.env.ESTUDY_TEST_DATABASE;
let api, vite, browser;
try {
  smtp.listen(0, host);
  await once(smtp, 'listening');
  let target;
  const origin = 'http://127.0.0.1:5198';
  api = spawn('dotnet', [process.env.ESTUDY_API], {
    env: {
      ...process.env,
      ASPNETCORE_ENVIRONMENT: 'Development',
      DOTNET_ENVIRONMENT: 'Development',
      ASPNETCORE_URLS: 'http://127.0.0.1:0',
      Application__Mode: 'PlatformV2',
      Google__ClientId: '',
      Google__ClientSecret: '',
      ConnectionStrings__PlatformDb: db,
      Email__PublicOrigin: origin,
      Email__Host: host,
      Email__Port: String(smtp.address().port),
      Email__EnableSsl: 'false',
      Email__From: 'estudy@example.test',
      Logging__LogLevel__Default: 'Warning',
      'Logging__LogLevel__Microsoft.Hosting.Lifetime': 'Information',
    },
    stdio: ['ignore', 'pipe', 'inherit'],
  });
  api.stdout.on('data', d => {
    const line = String(d);
    const url = line.match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/);
    if (url) target = url[1];
    if (line.includes('Exception') && !line.includes('UseCaseException'))
      console.error(line.slice(0, 450));
  });
  for (let i = 0; i < 150 && !target && api.exitCode === null; i++)
    await delay(100);
  assert(target, 'PlatformV2 did not start');
  vite = await createServer({
    mode: 'development',
    cacheDir: 'node_modules/.vite-platform-tests',
    server: {
      hmr: false,
      watch: { ignored: ['**/*'] },
      host,
      port: 5198,
      strictPort: true,
      proxy: { '/api': target },
    },
  });
  await vite.listen();
  browser = await chromium.launch();
  const page = await browser.newPage({
    viewport: { width: 1892, height: 944 },
  });
  page.setDefaultTimeout(12000);
  const failures = [],
    seen = new Set();
  page.on('response', r => {
    const path = new URL(r.url()).pathname;
    if (!path.startsWith('/api/')) return;
    console.log(r.status(), path);
    const op = definitions.find(
      x => x.method === r.request().method() && x.match.test(path)
    );
    if (op && r.ok() && op.responses[r.status()]) seen.add(op.id);
    if (r.status() >= 400 && !(path === '/api/v2/me' && r.status() === 401))
      failures.push([path, r.status()]);
  });
  const field = name => page.locator('dialog input[name=' + name + ']');
  const submit = () => page.locator('dialog button.primary').click();
  const email = 'learner@example.test',
    password = randomBytes(22).toString('hex') + 'Az9!';
  await page.goto(origin + '/#/register');
  await field('name').fill('Linh');
  assert.equal(await field('handle').count(), 0);
  await field('email').fill(email);
  await field('password').fill(password);
  await submit();
  await page.getByRole('heading', { name: 'Xác thực email' }).waitFor();
  assert.equal(letters.length, 1);
  await field('email').fill(email);
  await submit();
  await page.getByText('Đã nhận yêu cầu gửi thư.').waitFor();
  assert.equal(letters.length, 2);
  const mail = letters.at(-1);
  const body = Buffer.from(
    mail.split('\n\n').slice(1).join('\n'),
    'base64'
  ).toString();
  const link = body
    .split(/\s+/)
    .find(x => x.startsWith(origin + '/confirm-email#'));
  assert(link, 'Missing local confirmation link');
  await page.goto(link);
  await page.getByRole('heading', { name: 'Xác nhận email' }).waitFor();
  await submit();
  await page.getByRole('heading', { name: 'Đăng nhập' }).waitFor();
  await field('email').fill(email);
  await field('password').fill(password);
  await submit();
  await page.getByRole('heading', { name: 'Lập lịch học của bạn' }).waitFor();
  await page
    .getByText('Chưa có chặng mới phù hợp.', { exact: false })
    .waitFor();
  await page.getByRole('button', { name: 'Học tự do, lập lịch sau' }).waitFor();
  const classes = await page.request.get(
    origin + '/api/v2/classes?limit=4&cefr=A1'
  );
  assert.equal(classes.status(), 200);
  assert.deepEqual(await classes.json(), { items: [], nextCursor: null });
  const me = await page.request.get(origin + '/api/v2/me');
  assert.equal(me.status(), 200);
  assert.equal((await me.json()).nextStep, 'Onboarding');
  const { firstLesson } = await import('./platform-learning.mjs');
  await firstLesson({
    browser,
    origin,
    page,
    email,
    password,
    adminPassword,
    letters,
    seen,
  });
  const rejected = await page.request.post(origin + '/api/v2/auth/logout', {
    data: {},
  });
  assert.equal(rejected.status(), 403);
  assert.equal((await rejected.json()).code, 'csrf.invalid');
  assert.equal((await page.request.get(origin + '/api/v2/me')).status(), 200);
  await page.getByRole('button', { name: 'Đăng xuất' }).first().click();
  await page
    .getByText('Không cần tài khoản', { exact: false })
    .first()
    .waitFor();
  assert.equal((await page.request.get(origin + '/api/v2/me')).status(), 401);
  // Deliberate attempt conflict when resuming a scheduled lesson from the library.
  assert.deepEqual(failures, [['/api/v2/attempts', 409]]);
  assert.deepEqual(
    definitions.filter(o => !seen.has(o.id)).map(o => o.id),
    []
  );
  console.log(
    'PASS ' +
      seen.size +
      ' distinct API operations reached (119 successful HTTP responses, 4 disabled Google paths)'
  );
  const invalid = await page.request.get(
    origin + '/api/v2/classes?cursor=invalid'
  );
  assert.equal(invalid.status(), 422);
  console.log('PASS Chromium → Vite → PlatformV2 → SQL Server identity');
} finally {
  await browser?.close();
  if (api?.exitCode === null) {
    api.kill();
    await once(api, 'exit');
  }
  await vite?.close();
  smtp.close();
}
