import { workspaces } from './browserWorkspaces.mjs';
import { chromium } from 'playwright';
import { createServer } from 'vite';
import assert from 'node:assert/strict';
import { example } from '../scripts/mock/contract.mjs';
const browser = await chromium.launch({
  args: [
    '--use-fake-device-for-media-stream',
    '--use-fake-ui-for-media-stream',
  ],
});
try {
  for (const width of [1280, 390]) {
    const stream = {};
    const server = await createServer({
      plugins: [
        {
          name: 'test-stream',
          enforce: 'pre',
          configureServer(server) {
            server.middlewares.use('/api/v2/me/events', (req, res, next) =>
              stream.interrupt ? stream.interrupt(req, res, next) : next()
            );
          },
        },
      ],
      mode: 'mock',
      server: { host: '127.0.0.1', port: 5194, strictPort: true },
    });
    await server.listen();
    const page = await browser.newPage({ viewport: { width, height: 860 } });
    const origin = 'http://127.0.0.1:5194';
    page.setDefaultTimeout(5000);
    const errors = [],
      calls = [];
    page.on('pageerror', e => errors.push(e.message));
    page.on('response', r => {
      if (r.status() >= 400 && r.status() !== 401)
        console.log(r.status(), new URL(r.url()).pathname);
    });
    page.on('request', r => {
      if (r.url().includes('/api/')) calls.push(r);
    });
    const click = name =>
      page.getByRole('button', { name, exact: true }).first().click();
    const fill = (name, value) =>
      page.getByLabel(name, { exact: true }).first().fill(value);
    const visible = text =>
      page
        .getByText(text, { exact: false })
        .filter({ visible: true })
        .first()
        .waitFor();
    const fits = async () =>
      assert.equal(
        await page.evaluate(
          () => document.documentElement.scrollWidth <= innerWidth
        ),
        true
      );
    try {
      await page.goto(origin);
      await visible('Không cần tài khoản');
      const trial = page.getByLabel('Nhập câu tiếng Anh');
      await trial.fill('Local only');
      await trial.press('Enter');
      await fits();
      await page
        .getByRole('link', { name: 'Giảng viên', exact: true })
        .first()
        .click();
      await visible('Minh Anh');
      await page.goto(origin + '/#/dictionary');
      await page.getByRole('searchbox').fill('set');
      await click('Tìm');
      await page.getByRole('link', { name: /set ·/ }).first().click();
      await visible('He set his bag');
      await page.goto(origin);
      await visible('Không cần tài khoản');
      assert(!calls.some(r => r.method() !== 'GET'));
      await click('Đăng ký');
      const u = example('A02', 'firstLesson', 0);
      await fill('Tên hiển thị', u.displayName);
      await fill('Tên tìm bạn cố định', u.handle);
      await fill('Email', u.email);
      await fill('Mật khẩu', u.password);
      await click('Tạo tài khoản');
      await page.getByText('Mở hộp thư thử nghiệm').click();
      await page.getByText('Mở liên kết EStudy').click();
      await click('Xác nhận email');
      await fill('Email', u.email);
      await fill('Mật khẩu', u.password);
      await click('Đăng nhập');
      await visible('Trình độ hiện tại');
      assert.equal(await page.locator('select').count(), 3);
      await fits();
      await click('Bắt đầu học');
      await visible('Học ngay');
      await visible('chặng đường đến');
      if (process.env.ESTUDY_SHOTS)
        await page.screenshot({ path: '/tmp/estudy-today-' + width + '.png' });
      await click('Điểm danh');
      await visible('15 XP');
      await fits();
      await page.getByText('Học ngay').click();
      await visible('Nhà ga ở đâu?');
      await fill('Câu trả lời', example('L03', 'answer', 0).answerText);
      await click('Nộp câu');
      await visible('Chính xác!');
      await fits();
      if (process.env.ESTUDY_SHOTS)
        await page.screenshot({ path: '/tmp/estudy-study-' + width + '.png' });
      await click('Hoàn thành');
      await visible('95 XP · Cấp 1');
      await fits();
      if (process.env.ESTUDY_SHOTS)
        await page.screenshot({
          path: '/tmp/estudy-xp-' + width + '.png',
          fullPage: true,
        });
      const writes = calls.filter(r => r.method() === 'POST');
      assert.deepEqual(
        writes.map(r => r.postDataJSON()),
        [
          ['A02'],
          ['A06'],
          ['A03'],
          ['P07', 'onboarding'],
          ['P06', 'checkIn'],
          ['L06'],
          ['L01'],
          ['L03', 'answer'],
          ['L03'],
        ].map(([id, k]) => example(id, k, 0))
      );
      assert(writes.every(r => r.headers()['x-csrf-token']));
      assert.equal(
        new Set(writes.slice(3).map(r => r.headers()['idempotency-key'])).size,
        6
      );
      assert(
        !calls.some(
          r => r.headers()['x-estudy-account'] || r.url().includes('/api/v1')
        )
      );
      assert.deepEqual(errors, []);
      console.log(width, 'firstLesson OK');
      await workspaces({ browser, page, width, origin, stream });
    } catch (e) {
      console.error(
        errors,
        (await page.locator('body').innerText()).slice(-600)
      );
      throw e;
    } finally {
      await page.close();
      await server.close();
    }
  }
} finally {
  await browser.close();
}
