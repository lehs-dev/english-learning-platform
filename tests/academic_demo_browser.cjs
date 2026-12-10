const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');
const { chromium } = require('playwright');

const base = new URL(process.env.ESTUDY_SMOKE_URL || 'http://127.0.0.1:5173');
assert.equal(base.protocol, 'http:');
assert.ok(['localhost', '127.0.0.1'].includes(base.hostname));

async function main() {
  const executablePath = process.env.ESTUDY_CHROMIUM_PATH;
  const browser = await chromium.launch(executablePath ? { executablePath } : {});
  const context = await browser.newContext();
  try {
    const page = await context.newPage();
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
    page.on('requestfailed', request => {
      if (request.failure()?.errorText !== 'net::ERR_ABORTED') errors.push(`${request.method()} ${new URL(request.url()).pathname}`);
    });
    page.on('response', response => { if (response.status() >= 400) errors.push(`${response.status()} ${new URL(response.url()).pathname}`); });

    for (const width of [1280, 390]) {
      await page.setViewportSize({ width, height: 900 });
      await page.goto(new URL('/#/giao-vien', base).href);
      await page.getByRole('heading', { name: 'Khóa học đã xuất bản' }).waitFor();
      await page.getByLabel('Học phí', { exact: true }).selectOption('true');
      const course = page.getByRole('link', { name: /Tiếng Anh khi đi du lịch/ });
      await course.waitFor();
      assert.match(await course.innerText(), /149[.\s]000/);
      await course.click();
      await page.getByText('Khóa học có phí đang chờ mở đăng ký.').waitFor();
      assert.equal(await page.getByRole('button', { name: /ghi danh/ }).count(), 0);
      console.log(`PASS catalog and paid course detail at ${width}px`);
    }

    await page.goto(new URL('/#/khoa-hoc', base).href);
    await page.getByRole('button', { name: 'Đăng ký', exact: true }).click();
    const dialog = page.getByRole('dialog');
    const email = `browser-${randomUUID().slice(0, 8)}@estudy.test`;
    const password = `${randomUUID()}Aa1!`;
    await dialog.getByLabel('Tên hiển thị', { exact: true }).fill('Học viên Browser Smoke');
    const emailField = dialog.getByLabel('Email', { exact: true });
    await emailField.fill('example@example.com');
    await dialog.getByLabel('Mật khẩu', { exact: true }).focus();
    await dialog.getByText(/Nhập địa chỉ email hợp lệ kết thúc bằng @estudy\.test/).waitFor();
    await emailField.fill(email);
    const passwordField = dialog.getByLabel('Mật khẩu', { exact: true });
    await passwordField.fill(password);
    await dialog.getByRole('button', { name: 'Hiện mật khẩu', exact: true }).click();
    assert.equal(await passwordField.getAttribute('type'), 'text');
    await dialog.getByRole('button', { name: 'Ẩn mật khẩu', exact: true }).click();
    assert.equal(await passwordField.getAttribute('type'), 'password');
    await dialog.getByLabel('Xác nhận mật khẩu', { exact: true }).fill(password);
    await dialog.getByRole('button', { name: 'Đăng ký →', exact: true }).click();
    await dialog.getByText(/Đã tiếp nhận đăng ký demo/).waitFor();
    await dialog.getByLabel('Mật khẩu', { exact: true }).fill(password);
    await dialog.getByLabel('Duy trì đăng nhập').check();
    await dialog.getByRole('button', { name: 'Đăng nhập →', exact: true }).click();
    await dialog.waitFor({ state: 'hidden' });
    assert.ok((await context.cookies()).some(cookie => cookie.name === '.AspNetCore.Identity.Application' && cookie.expires > 0));
    await page.reload();
    assert.equal((await (await page.request.get(new URL('/api/v1/auth/demo-account', base).href)).json()).kind, 'Learner');
    console.log('PASS mobile signup validation, password visibility, persistent login and account after reload');

    if (process.env.AcademicDemo__StudentEmail && process.env.AcademicDemo__LearnerPassword) {
      await context.clearCookies();
      await page.goto(new URL('/?smoke=student#/khoa-hoc', base).href);
      await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
      await dialog.getByLabel('Email hoặc tên đăng nhập giảng viên', { exact: true }).fill(process.env.AcademicDemo__StudentEmail);
      await dialog.getByLabel('Mật khẩu', { exact: true }).fill(process.env.AcademicDemo__LearnerPassword);
      await dialog.getByRole('button', { name: 'Đăng nhập →', exact: true }).click();
      await dialog.waitFor({ state: 'hidden' });
      await page.goto(new URL('/#/ngu-phap/a1-to-be', base).href);
      await page.getByRole('button', { name: 'Điền từ', exact: true }).click();
      await page.getByLabel('Hình thức').selectOption('Test');
      await page.getByRole('button', { name: /Bắt đầu luyện|Tiếp tục phiên đang học/ }).click();
      const runner = page.locator('.study-runner');
      await runner.getByRole('heading', { name: 'Câu 1/3' }).waitFor();
      assert.equal(await page.getByRole('heading', { name: 'Lịch sử luyện tập' }).count(), 0);
      const answer = runner.getByRole('textbox', { name: 'Đáp án của bạn' });
      await answer.fill('am');
      await runner.getByRole('button', { name: 'Tiếp tục →', exact: true }).click();
      await runner.getByRole('heading', { name: 'Câu 2/3' }).waitFor();
      await answer.fill('are');
      await runner.getByRole('button', { name: /Tạm dừng/ }).click();
      await page.getByRole('button', { name: 'Tiếp tục phiên đang học' }).waitFor();
      await page.reload();
      await page.getByRole('button', { name: 'Tiếp tục phiên đang học' }).click();
      await runner.getByRole('heading', { name: 'Câu 2/3' }).waitFor();
      assert.equal(await answer.inputValue(), 'are');
      await runner.getByRole('button', { name: 'Tiếp tục →', exact: true }).click();
      await runner.getByRole('heading', { name: 'Câu 3/3' }).waitFor();
      await answer.fill('is');
      await runner.getByRole('button', { name: 'Nộp bài', exact: true }).click();
      await page.getByRole('heading', { name: '100% chính xác' }).waitFor();
      console.log('PASS mobile Test advances in one action, pauses, reloads and resumes the draft');
    }
    assert.deepEqual(errors, []);
  } finally { await browser.close(); }
}

main().catch(error => { console.error(error); process.exitCode = 1; });
