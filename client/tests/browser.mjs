import { compareLayouts } from './browserShots.mjs';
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
      await page.goto(origin + '/auth/error');
      await visible('Đăng nhập Google chưa hoàn tất');
      await click('Đóng');
      await page.goto(origin);
      await visible('Không cần tài khoản');
      const trial = page.getByLabel('Nhập câu tiếng Anh');
      const shot = name => compareLayouts(page, name, fits);
      await shot('guest');
      await page.keyboard.press('Enter');
      assert(await trial.evaluate(el => el === document.activeElement));
      await trial.press('F2');
      await page.waitForFunction(
        () => document.querySelector('.trial-notebook audio')?.currentTime > 0
      );
      await trial.pressSequentially('trax');
      assert.equal(
        await page.locator('.ink-line [data-ink=slip]').textContent(),
        'x'
      );
      await page.locator('.trial-guide [data-status="revise"]').waitFor();
      await trial.press('Enter');
      await visible('Chưa đúng');
      await page
        .locator('.trial-feedback .feedback-mark[data-correct=false]')
        .waitFor();
      await shot('guest-error');
      await trial.press('Backspace');
      await trial.pressSequentially('in');
      await page.locator('.trial-guide [data-status="match"]').waitFor();
      await trial.press('Enter');
      await visible('Chính xác!');
      await page
        .locator('.trial-feedback .feedback-mark[data-correct=true]')
        .waitFor();
      await trial.press('Enter');
      await visible('chuyến tàu');
      await click('Ẩn câu mẫu');
      await trial.fill('Local only');
      assert.equal(await page.locator('.ink-line [data-ink]').count(), 0);
      await trial.press('Enter');
      await page.getByText('Chưa đúng.', { exact: false }).first().waitFor();
      await trial.press('F4');
      for (const line of [
        'the train',
        'We take the train.',
        'every Friday',
        'We take the train every Friday.',
        'Do you take the train?',
      ]) {
        await trial.fill(line);
        await trial.press('Enter');
        await visible('Chính xác!');
        if (line.startsWith('We take the train every'))
          await shot('guest-phrase');
        await trial.press('Enter');
      }
      await visible('6 đúng');
      await shot('guest-finished');
      await click('Chơi lại');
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
      const entryURL = page.url();
      await page
        .getByRole('link', { name: 'Đăng nhập', exact: true })
        .first()
        .click();
      await page.getByRole('dialog', { name: 'Đăng nhập' }).waitFor();
      await page.goBack();
      await page.getByRole('dialog').waitFor({ state: 'hidden' });
      assert.equal(page.url(), entryURL);
      await visible('He set his bag');
      await page.goto(origin);
      await visible('Không cần tài khoản');
      assert(!calls.some(r => r.method() !== 'GET'));
      const dialog = page.getByRole('dialog');
      const login = page.locator('.landing51-header .land-outline');
      await trial.fill('test in progress');
      await page.evaluate(() => window.scrollTo(0, 350));
      const scroll = await page.evaluate(() => scrollY);
      await login.click();
      await dialog.getByRole('heading', { name: 'Đăng nhập' }).waitFor();
      assert.equal(
        await page.evaluate(() => document.activeElement.name),
        'email'
      );
      const unavailable = dialog.getByRole('button', { name: /Google/ });
      assert(await unavailable.isDisabled());
      assert.equal(await dialog.locator('a[href*="google"]').count(), 0);
      await fill('Email', 'trial@example.test');
      await dialog.locator('input[name=password]').focus();
      await shot('private');
      await dialog.getByRole('link', { name: 'Quên mật khẩu?' }).click();
      await dialog.getByRole('heading', { name: 'Quên mật khẩu' }).waitFor();
      assert.equal(
        await dialog.locator('input[name=email]').inputValue(),
        'trial@example.test'
      );
      await shot('forgot');
      await dialog.getByRole('link', { name: 'Đăng nhập' }).click();
      await fill('Mật khẩu', 'local test');
      await dialog.getByRole('link', { name: 'Đăng ký' }).click();
      await dialog.getByRole('heading', { name: 'Tạo tài khoản' }).waitFor();
      assert.equal(
        await dialog.locator('input[name=password]').inputValue(),
        ''
      );
      await page.keyboard.press('Escape');
      await dialog.waitFor({ state: 'hidden' });
      assert.equal(await trial.inputValue(), 'test in progress');
      assert(await login.evaluate(el => document.activeElement === el));
      assert.equal(await page.evaluate(() => scrollY), scroll);
      await trial.clear();
      await page.evaluate(() => window.scrollTo(0, 0));
      await login.click();
      await dialog.getByRole('button', { name: 'Đóng' }).click();
      await dialog.waitFor({ state: 'hidden' });
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await login.click();
      await dialog.waitFor();
      assert.equal(
        await dialog.evaluate(el => el.getAnimations({ subtree: true }).length),
        0
      );
      await page.mouse.click(4, 4);
      await dialog.waitFor({ state: 'hidden' });
      await page.emulateMedia({ reducedMotion: 'no-preference' });
      await click('Đăng ký');
      await dialog.getByRole('heading', { name: 'Tạo tài khoản' }).waitFor();
      const u = example('A02', 'firstLesson', 0);
      await shot('register');
      await fill('Tên hiển thị', u.displayName);
      assert.equal(await dialog.locator('input[name=handle]').count(), 0);
      assert(!calls.some(r => r.method() !== 'GET'));
      await fill('Email', 'invalid');
      await click('Tạo tài khoản');
      await visible('Kiểm tra địa chỉ email');
      assert(
        await page
          .getByLabel('Email', { exact: true })
          .evaluate(
            el =>
              el === document.activeElement &&
              el.getAttribute('aria-invalid') === 'true'
          )
      );
      await shot('validation');
      await fill('Email', u.email);
      await fill('Mật khẩu', u.password);
      await click('Tạo tài khoản');
      await dialog.getByText('Mở hộp thư thử nghiệm').waitFor();
      await shot('verify');
      await page.getByText('Mở hộp thư thử nghiệm').click();
      await page.getByText('Mở liên kết EStudy').click();
      await click('Xác nhận email');
      await page.getByRole('heading', { name: 'Đăng nhập' }).waitFor();
      await shot('login');
      await click('Hiện mật khẩu');
      assert.equal(
        await page.locator('input[name=password]').getAttribute('type'),
        'text'
      );
      await click('Ẩn mật khẩu');
      await fill('Email', u.email);
      await fill('Mật khẩu', u.password);
      await dialog
        .getByRole('button', { name: 'Đăng nhập', exact: true })
        .click();
      await visible('Trình độ hiện tại');
      await shot('goals');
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
      const handle = writes[0].postDataJSON().handle;
      assert.match(handle, /^[a-z0-9]{1,20}_[a-f0-9]{8}$/);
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
        ].map(([id, k]) =>
          id === 'A02' ? { ...example(id, k, 0), handle } : example(id, k, 0)
        )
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
      const google = await browser.newPage({
        viewport: { width, height: 860 },
      });
      try {
        google.setDefaultTimeout(5000);
        await google.goto(origin + '/api/v2/auth/google/start');
        const form = google.getByRole('dialog');
        await form.getByLabel('Tên hiển thị').fill('Đặng Sơn');
        assert.equal(await form.locator('input').count(), 1);
        const registration = google.waitForRequest(
          r =>
            r.url().endsWith('/auth/google/register') && r.method() === 'POST'
        );
        await form.getByRole('button', { name: 'Đăng ký với Google' }).click();
        const profile = (await registration).postDataJSON();
        assert.equal(profile.displayName, 'Đặng Sơn');
        assert.match(profile.handle, /^son_[a-f0-9]{8}$/);
        await google
          .getByText('Trình độ hiện tại', { exact: false })
          .first()
          .waitFor();
        console.log(width, 'Google mock registration OK');
      } finally {
        await google.close();
      }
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
