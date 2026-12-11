const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');
const { readFileSync } = require('node:fs');
const { chromium } = require('playwright');

const base = new URL(process.env.ESTUDY_SMOKE_URL || 'http://127.0.0.1:5173');
assert.equal(base.protocol, 'http:');
assert.ok(['localhost', '127.0.0.1'].includes(base.hostname));

async function openGuestSession(page, context, path) {
  // Unload the previous workspace before clearing its session cookies.
  await page.goto('about:blank');
  await context.clearCookies();
  await page.goto(new URL(path, base).href);
}

async function checkRecovery(page, context, email, oldPassword) {
  const mailpit = new URL(process.env.ESTUDY_SMOKE_MAILPIT);
  assert.equal(mailpit.protocol, 'http:');
  assert.ok(['localhost', '127.0.0.1'].includes(mailpit.hostname));
  const oldCookie = (await context.cookies()).find(cookie => cookie.name === '.AspNetCore.Identity.Application');
  assert.ok(oldCookie);
  await openGuestSession(page, context, '/?smoke=recovery#/khoa-hoc');
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByRole('button', { name: 'Quên mật khẩu?', exact: true }).click();
  const notice = 'Nếu email đủ điều kiện, liên kết sẽ có trong hộp thư demo Mailpit.';
  for (const address of [`missing-${email}`, email]) {
    await dialog.getByLabel('Email', { exact: true }).fill(address);
    const response = page.waitForResponse(result => result.url().endsWith('/auth/forgot-password'));
    await dialog.getByRole('button', { name: 'Gửi liên kết khôi phục' }).click();
    assert.equal((await response).status(), 204);
    await dialog.getByText(notice, { exact: true }).waitFor();
  }
  const messages = await (await fetch(new URL('/api/v1/messages', mailpit))).json();
  const item = messages.messages.find(message => message.Subject === 'EStudy – đặt lại mật khẩu' &&
    message.To.some(recipient => recipient.Address === email));
  assert.ok(item, 'Mailpit did not capture a reset message for the synthetic account');
  assert.ok(!messages.messages.some(message => message.To.some(recipient => recipient.Address === `missing-${email}`)));
  const message = await (await fetch(new URL(`/api/v1/message/${encodeURIComponent(item.ID)}`, mailpit))).json();
  const link = new URL(message.Text.match(/https?:\/\/[^\s]+\/reset-password#[^\s]+/)[0]);
  assert.equal(link.origin, base.origin);
  const params = new URLSearchParams(link.hash.slice(1));
  const newPassword = `${randomUUID()}Aa2!`;

  await page.goto(link.href);
  await dialog.getByRole('heading', { name: 'Đặt lại mật khẩu' }).waitFor();
  assert.equal(new URL(page.url()).hash, '#/landing');
  await dialog.getByLabel('Mật khẩu mới', { exact: true }).fill(newPassword);
  await dialog.getByLabel('Xác nhận mật khẩu', { exact: true }).fill(newPassword);
  await dialog.getByRole('button', { name: 'Lưu mật khẩu mới' }).click();
  await dialog.getByText('Đã đổi mật khẩu. Hãy đăng nhập bằng mật khẩu mới.', { exact: true }).waitFor();
  const whoAmI = new URL('/api/v1/auth/demo-account', base);
  const stale = await fetch(whoAmI, { headers: { cookie: `${oldCookie.name}=${oldCookie.value}` } });
  assert.equal(stale.status, 204);

  async function post(path, data) {
    const response = await page.request.get(new URL('/api/v1/auth/csrf', base).href);
    return page.request.post(new URL(`/api/v1/auth/${path}`, base).href,
      { data, headers: { 'X-CSRF-TOKEN': (await response.json()).token } });
  }
  const replay = await post('reset-password', { userId: params.get('userId'), token: params.get('token'),
    newPassword, confirmPassword: newPassword });
  assert.equal(replay.status(), 400);
  assert.equal((await replay.json()).code, 'identity.invalid_reset');
  assert.equal((await post('demo-login', { email, password: oldPassword, portal: 'web' })).status(), 401);
  await dialog.getByLabel('Email hoặc tên đăng nhập giảng viên').fill(email);
  await dialog.getByLabel('Mật khẩu', { exact: true }).fill(newPassword);
  await dialog.getByRole('button', { name: 'Đăng nhập →', exact: true }).click();
  await dialog.waitFor({ state: 'hidden' });
  assert.equal((await (await page.request.get(whoAmI.href)).json()).kind, 'Learner');
  console.log('PASS Mailpit password recovery, identical unknown-email response, single-use link and old session revoked');
}

async function checkAvatar(page) {
  const account = await (await page.request.get('/api/v1/auth/demo-account')).json();
  const path = '/api/v1/demo/profile/avatar';
  const image = await page.evaluate(() => {
    const canvas = document.createElement('canvas');
    canvas.width = canvas.height = 8;
    const context = canvas.getContext('2d');
    context.fillStyle = '#705030';
    context.fillRect(0, 0, 8, 8);
    return Object.fromEntries(['image/png', 'image/jpeg', 'image/webp'].map(type => [type, canvas.toDataURL(type).split(',')[1]]));
  });
  async function upload(accountId, imageType, data, expectedRevision) {
    const csrf = await (await page.request.get('/api/v1/auth/csrf')).json();
    const params = new URLSearchParams({ expectedAccountId: accountId });
    if (expectedRevision) params.set('expectedRevision', expectedRevision);
    return page.request.post(path + '?' + params, { data, headers: { 'Content-Type': imageType, 'X-CSRF-TOKEN': csrf.token } });
  }
  assert.equal((await fetch(new URL(path, base))).status, 401);
  assert.equal((await upload(randomUUID(), 'image/png', Buffer.from(image['image/png'], 'base64'))).status(), 409);
  assert.equal((await upload(account.id, 'image/jpeg', Buffer.from(image['image/png'], 'base64'))).status(), 400);
  assert.equal((await upload(account.id, 'image/png', Buffer.alloc(2 * 1024 * 1024 + 1))).status(), 413);
  assert.equal((await upload(account.id, 'image/png', Buffer.from(image['image/png'], 'base64').subarray(0, 12))).status(), 400);
  const file = page.getByLabel('Ảnh đại diện', { exact: true });
  await file.setInputFiles({ name: 'avatar.png', mimeType: 'image/png', buffer: Buffer.from(image['image/png'], 'base64') });
  await page.getByRole('button', { name: 'Tải ảnh lên' }).click();
  await page.getByText('Đã lưu ảnh đại diện.', { exact: true }).waitFor();
  const avatar = page.getByRole('img', { name: 'Ảnh đại diện hiện tại' });
  await avatar.waitFor();
  await page.reload();
  await avatar.waitFor();
  await page.waitForFunction(() => document.querySelector('.academic-avatar-preview')?.naturalWidth > 0);
  for (const type of ['image/jpeg', 'image/webp']) {
    const home = await (await page.request.get('/api/v1/demo/home')).json();
    assert.equal((await upload(account.id, type, Buffer.from(image[type], 'base64'), home.avatarRevision)).status(), 204);
    assert.equal((await upload(account.id, type, Buffer.from(image[type], 'base64'), home.avatarRevision)).status(), 409);
  }
  await page.reload();
  await avatar.waitFor();
  await page.getByRole('button', { name: 'Gỡ ảnh', exact: true }).click();
  await page.getByText('Đã gỡ ảnh đại diện.', { exact: true }).waitFor();
  assert.equal(await avatar.count(), 0);
  console.log('PASS private Learner avatar upload JPG/PNG/WebP, thumbnail, reload, stale change, size and content validation, remove');
}

async function checkTeacherReport(page, context, courseId) {
  await openGuestSession(page, context, '/?smoke=teacher#/khoa-hoc');
  await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Email hoặc tên đăng nhập giảng viên', { exact: true }).fill(process.env.AcademicDemo__TeacherEmail);
  await dialog.getByLabel('Mật khẩu', { exact: true }).fill(process.env.AcademicDemo__TeacherPassword);
  await dialog.getByRole('button', { name: 'Đăng nhập →', exact: true }).click();
  await dialog.waitFor({ state: 'hidden' });
  await page.goto(new URL('/#/teacher/reports', base).href);
  await page.getByLabel('Phiên bản khóa', { exact: true }).selectOption(courseId);
  await page.getByLabel('Bài học', { exact: true }).selectOption({ label: 'Bài gõ đã sửa' });
  await page.getByRole('button', { name: 'Áp dụng', exact: true }).click();
  await page.getByRole('heading', { name: 'Nhiệm vụ giao trong kỳ' }).waitFor();
  await page.getByText('Trạng thái hiện tại của 4 nhiệm vụ.', { exact: true }).waitFor();
  console.log('PASS Teacher report shows assigned cohort for the selected course and lesson');
}

async function checkSelfStudy(page, context) {
  const modules = [
    ['go-cau', /Học qua gõ câu/], ['tu-vung', /Từ vựng/], ['ngu-phap', /Ngữ pháp/],
    ['phat-am', /Phát âm/], ['luyen-dich-thuat', /Đọc & dịch/i], ['video', /Video luyện tập/], ['lo-trinh', /Lộ trình/],
  ];
  for (const [path, title] of modules) {
    await page.goto(new URL(`/#/${path}`, base).href);
    await page.getByRole('heading', { name: title, level: 1 }).waitFor();
  }
  await page.goto(new URL('/#/phat-am/i-long', base).href);
  await page.getByRole('heading', { name: /Luyện âm/, level: 1 }).waitFor();
  await page.evaluate(() => {
    const voices = new EventTarget();
    window.demoVoice = { voices: [], spoken: [], source: voices };
    voices.getVoices = () => window.demoVoice.voices;
    voices.cancel = () => {};
    voices.speak = utterance => window.demoVoice.spoken.push({ word: utterance.text, lang: utterance.lang, selected: utterance.voice?.lang });
    Object.defineProperty(window, 'speechSynthesis', { value: voices, configurable: true });
    Object.defineProperty(window, 'SpeechSynthesisUtterance', { configurable: true, value: class { constructor(text) { this.text = text; } } });
  });
  const example = page.getByRole('button', { name: '🔊 Nghe', exact: true }).first();
  await example.click();
  assert.equal(await page.evaluate(() => window.demoVoice.spoken.length), 0);
  await page.evaluate(() => {
    window.demoVoice.voices = [{ lang: 'en-AU' }];
    window.demoVoice.source.dispatchEvent(new Event('voiceschanged'));
  });
  await page.waitForFunction(() => window.demoVoice.spoken.some(call => call.word === 'sheep' && call.selected === 'en-AU'));
  await page.evaluate(() => Object.defineProperty(window, 'speechSynthesis', { value: undefined, configurable: true }));
  const clip = page.waitForResponse(response => response.url().endsWith('/media/speech/18.wav'));
  await example.click();
  assert.ok((await clip).ok());
  assert.equal(await page.getByText(/Đã phát|Đang phát|Đang đợi giọng/).count(), 0);

  await page.getByRole('button', { name: 'Nghe & nhại', exact: true }).click();
  await page.getByRole('button', { name: /Bắt đầu luyện|Tiếp tục phiên đang học/ }).click();
  const recorder = page.locator('.study-record');
  await page.evaluate(() => {
    window.originalMicrophone = navigator.mediaDevices.getUserMedia.bind(navigator.mediaDevices);
    navigator.mediaDevices.getUserMedia = async () => { throw new DOMException('Permission denied', 'NotAllowedError'); };
  });
  await recorder.getByRole('button', { name: /Thu âm/ }).click();
  await recorder.getByText(/Không có quyền micro/).waitFor();
  await context.grantPermissions(['microphone'], { origin: base.origin });
  await page.evaluate(() => {
    navigator.mediaDevices.getUserMedia = async constraints => {
      try { return await window.originalMicrophone(constraints); }
      catch {
        const audio = new AudioContext();
        const source = audio.createOscillator();
        const destination = audio.createMediaStreamDestination();
        source.connect(destination);
        source.start();
        await audio.resume();
        window.recordingFixture = { audio, source };
        return destination.stream;
      }
    };
  });
  await recorder.getByRole('button', { name: /Thử thu âm lại/ }).click();
  await recorder.getByText(/Đang ghi âm/).waitFor();
  await recorder.getByRole('button', { name: 'Dừng', exact: true }).click();
  await recorder.getByText(/Nghe lại để tự đối chiếu/).waitFor();
  await recorder.locator('audio[src^="blob:"]').waitFor();
  await page.evaluate(() => {
    window.recordingFixture?.source.stop();
    return window.recordingFixture?.audio.close();
  });
  console.log('PASS seven self-study modules, delayed voice discovery and fallback, permission denial and recording with Chromium mock microphone');
}

async function main() {
  const executablePath = process.env.ESTUDY_CHROMIUM_PATH;
  const studyChecks = process.env.ESTUDY_SMOKE_SELF_STUDY === '1';
  const browser = await chromium.launch({ executablePath, args: studyChecks ? ['--use-fake-device-for-media-stream'] : [] });
  const context = await browser.newContext({ baseURL: base.href });
  try {
    const page = await context.newPage();
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
    page.on('requestfailed', request => {
      if (request.failure()?.errorText !== 'net::ERR_ABORTED') errors.push(`${request.method()} ${new URL(request.url()).pathname}`);
    });
    page.on('response', response => { if (response.status() >= 400) errors.push(`${response.status()} ${new URL(response.url()).pathname}`); });

    let travelCourseHref;
    for (const width of [1280, 390]) {
      await page.setViewportSize({ width, height: 900 });
      await openGuestSession(page, context, '/#/giao-vien');
      await page.getByRole('heading', { name: 'Khóa học đã xuất bản' }).waitFor();
      assert.equal(await page.getByLabel('Học phí', { exact: true }).count(), 0);
      const filtered = page.waitForResponse(response => {
        const url = new URL(response.url());
        return url.pathname === '/api/v1/catalog' && url.searchParams.get('level') === 'A1';
      });
      const filterToggle = page.getByRole('button', { name: /^Bộ lọc/ });
      if (await filterToggle.isVisible()) await filterToggle.click();
      await page.getByLabel('Trình độ', { exact: true }).selectOption('A1');
      assert.equal((await filtered).status(), 200);
      const course = page.locator('a.course-hub__course[data-level=A1]').filter({
        has: page.getByRole('heading', { name: 'Tiếng Anh khi đi du lịch', exact: true }),
      });
      await course.waitFor();
      assert.doesNotMatch(await course.innerText(), /149[.\s]000|miễn phí|có phí/i);
      travelCourseHref = await course.getAttribute('href');
      await course.click();
      await page.getByText(/Thời lượng dự kiến.*\d+ phút/).waitFor();
      await page.getByRole('button', { name: 'Đăng nhập để ghi danh', exact: true }).waitFor();
      assert.equal(await page.getByText(/149[.\s]000|Khóa học có phí/).count(), 0);
      console.log(`PASS catalog and A1 travel course preview without tuition at ${width}px`);
    }

    await openGuestSession(page, context, '/#/khoa-hoc');
    if (process.env.ESTUDY_SMOKE_CATALOG_PAGES === '1') {
      const catalog = page.locator('.course-hub__section').filter({ has: page.getByRole('heading', { name: 'Khóa học đã xuất bản' }) });
      const tiles = catalog.locator('a.course-hub__course');
      const links = () => tiles.evaluateAll(elements => elements.map(element => element.href));
      await catalog.getByText(/Trang 1\/\d+/).waitFor();
      const firstPage = await links();
      assert.equal(firstPage.length, 30);
      await catalog.getByRole('button', { name: 'Sau →' }).click();
      await catalog.getByText(/Trang 2\/\d+/).waitFor();
      const secondPage = await links();
      assert.ok(secondPage.length && secondPage.every(url => !firstPage.includes(url)));
      await catalog.getByRole('button', { name: '← Trước' }).click();
      await catalog.getByText(/Trang 1\/\d+/).waitFor();
      assert.deepEqual(await links(), firstPage);
      console.log('PASS catalog uses distinct SQL result pages and restores the first page');
    }
    await page.getByRole('button', { name: 'Đăng ký', exact: true }).click();
    const dialog = page.getByRole('dialog');
    const emailDomain = process.env.ESTUDY_SMOKE_MAILPIT ? 'estudy.test' : 'example.test';
    const email = `browser-${randomUUID().slice(0, 8)}@${emailDomain}`;
    const password = `${randomUUID()}Aa1!`;
    await dialog.getByLabel('Tên hiển thị', { exact: true }).fill('Học viên Browser Smoke');
    const emailField = dialog.getByLabel('Email', { exact: true });
    await emailField.fill('email-sai-dinh-dang');
    await dialog.getByLabel('Mật khẩu', { exact: true }).focus();
    await dialog.getByText('Nhập địa chỉ email hợp lệ.', { exact: true }).waitFor();
    await emailField.fill(email);
    const passwordField = dialog.getByLabel('Mật khẩu', { exact: true });
    await passwordField.fill(password);
    await dialog.getByRole('button', { name: 'Hiện mật khẩu', exact: true }).click();
    assert.equal(await passwordField.getAttribute('type'), 'text');
    await dialog.getByRole('button', { name: 'Ẩn mật khẩu', exact: true }).click();
    assert.equal(await passwordField.getAttribute('type'), 'password');
    await dialog.getByLabel('Xác nhận mật khẩu', { exact: true }).fill(password);
    await dialog.getByRole('button', { name: 'Đăng ký →', exact: true }).click();
    await dialog.getByText(/Yêu cầu đăng ký đã được tiếp nhận/).waitFor();
    await dialog.getByLabel('Mật khẩu', { exact: true }).fill(password);
    await dialog.getByLabel('Duy trì đăng nhập').check();
    const signIn = page.waitForResponse(response => response.url().endsWith('/auth/demo-login'));
    await dialog.getByRole('button', { name: 'Đăng nhập →', exact: true }).click();
    assert.equal((await signIn).status(), 204);
    await dialog.waitFor({ state: 'hidden' });
    assert.ok((await context.cookies()).some(cookie => cookie.name === '.AspNetCore.Identity.Application' && cookie.expires > 0));
    await page.reload();
    assert.equal((await (await page.request.get(new URL('/api/v1/auth/demo-account', base).href)).json()).kind, 'Learner');
    console.log('PASS mobile signup validation, password visibility, persistent login and account after reload');
    if (process.env.ESTUDY_SMOKE_MAILPIT) await checkRecovery(page, context, email, password);

    if (process.env.ESTUDY_SMOKE_HISTORY_SNAPSHOT) {
      const { email: historyEmail, oldSessionId, openSessionId } = JSON.parse(readFileSync(process.env.ESTUDY_SMOKE_HISTORY_SNAPSHOT, 'utf8'));
      await openGuestSession(page, context, '/?smoke=history#/khoa-hoc');
      await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
      await dialog.getByLabel('Email hoặc tên đăng nhập giảng viên', { exact: true }).fill(historyEmail);
      await dialog.getByLabel('Mật khẩu', { exact: true }).fill(process.env.AcademicDemo__LearnerPassword);
      await dialog.getByRole('button', { name: 'Đăng nhập →', exact: true }).click();
      await dialog.waitFor({ state: 'hidden' });
      await page.goto(new URL('/#/hoat-dong', base).href);
      const pager = page.getByRole('navigation', { name: 'Phân trang lịch sử' });
      const next = pager.getByRole('button', { name: 'Sau →', exact: true });
      for (let index = 2; index <= 8; index++) {
        const requested = page.waitForResponse(response => response.url().includes(`/demo/history?page=${index}&pageSize=20`));
        await next.click();
        const data = await (await requested).json();
        assert.equal(data.page, index);
        await pager.getByText(`Trang ${index}`, { exact: true }).waitFor();
        if (index === 8) assert.equal(data.items.at(-1).id, oldSessionId);
      }
      assert.equal(await next.isDisabled(), true);
      await page.goto(new URL('/#/ngu-phap/a1-to-be', base).href);
      await page.getByRole('button', { name: 'Điền từ', exact: true }).click();
      const resume = page.waitForResponse(response => response.url().endsWith('/demo/sessions') && response.request().method() === 'POST');
      await page.getByRole('button', { name: 'Tiếp tục phiên đang học' }).click();
      assert.equal((await (await resume).json()).id, openSessionId);
      assert.equal(await page.getByRole('textbox', { name: 'Đáp án của bạn' }).inputValue(), 'am');
      console.log('PASS Chromium loads history pages from SQL and resumes the original paused Test beyond 150 newer rows');
    }

    if (process.env.AcademicDemo__StudentEmail && process.env.AcademicDemo__LearnerPassword) {
      await openGuestSession(page, context, '/?smoke=student#/khoa-hoc');
      await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
      await dialog.getByLabel('Email hoặc tên đăng nhập giảng viên', { exact: true }).fill(process.env.AcademicDemo__StudentEmail);
      await dialog.getByLabel('Mật khẩu', { exact: true }).fill(process.env.AcademicDemo__LearnerPassword);
      await dialog.getByRole('button', { name: 'Đăng nhập →', exact: true }).click();
      await dialog.waitFor({ state: 'hidden' });
      await page.goto(new URL(travelCourseHref, base).href);
      const travelEnroll = page.getByRole('button', { name: 'Ghi danh →', exact: true });
      const travelLesson = page.getByRole('link', { name: /^Bài 1 · / });
      await travelEnroll.or(travelLesson).first().waitFor();
      assert.equal(await page.getByText(/149[.\s]000|Khóa học có phí/).count(), 0);
      if (process.env.ESTUDY_SMOKE_PINNED_SNAPSHOT) {
        const { title, previousId, currentId } = JSON.parse(readFileSync(process.env.ESTUDY_SMOKE_PINNED_SNAPSHOT, 'utf8'));
        await page.goto(new URL('/#/khoa-hoc', base).href);
        const discovery = page.waitForResponse(response => response.url().includes('excludeEnrolled=true') &&
          new URL(response.url()).searchParams.get('q') === title);
        await page.getByPlaceholder('Tìm tên khóa học…').fill(title);
        assert.equal((await (await discovery).json()).total, 0);
        await page.getByText('Không có khóa học phù hợp.').waitFor();
        await page.goto(new URL(`/#/khoa-hoc/${currentId}`, base).href);
        const pinned = page.getByRole('link', { name: /Mở khóa đã ghi danh/ });
        assert.equal(await pinned.getAttribute('href'), `#/khoa-hoc/${previousId}`);
        await pinned.click();
        await page.getByRole('link', { name: /Bài 1 · Video và audio/ }).waitFor();
        console.log('PASS Learner Discovery hides the enrolled course, and replacement detail links to the pinned version');
      }
      await page.goto(new URL('/#/cai-dat', base).href);
      await page.getByText('Đang hoạt động', { exact: true }).waitFor();
      await page.getByText('Ngày tham gia', { exact: true }).waitFor();
      assert.equal(await page.getByLabel('Email', { exact: true }).inputValue(), process.env.AcademicDemo__StudentEmail);
      console.log('PASS self-owned Learner email, account status and join time');
      if (process.env.ESTUDY_SMOKE_AVATAR === '1') await checkAvatar(page);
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
      await page.getByRole('heading', { name: 'Kết quả 100%' }).waitFor();
      console.log('PASS mobile Test advances in one action, pauses, reloads and resumes the draft');

      await page.goto(new URL('/#/tu-vung', base).href);
      await page.getByRole('heading', { name: 'Bộ từ theo trình độ', exact: true }).waitFor();
      const advanced = await page.request.get('/api/v1/demo/vocabulary?bank=nang-cao');
      assert.equal(advanced.status(), 200);
      const firstWordPage = await advanced.json();
      assert.ok(firstWordPage.total > 4800);
      assert.equal(firstWordPage.items.length, 20);
      const secondPageResponse = await page.request.get('/api/v1/demo/vocabulary?bank=nang-cao&page=2');
      assert.equal(secondPageResponse.status(), 200);
      const secondWordPage = await secondPageResponse.json();
      assert.ok(secondWordPage.items.every(word => !firstWordPage.items.some(previous => previous.id === word.id)));
      await page.getByRole('link', { name: /Từ vựng mở rộng/ }).click();
      await page.getByRole('link', { name: /^Lượt 1\b/ }).click();
      const flash = page.getByRole('region', { name: 'Phiên flashcard', exact: true });
      await page.evaluate(() => {
        const synthesis = new EventTarget();
        window.flashSpeech = [];
        synthesis.getVoices = () => [{ lang: 'en-GB' }, { lang: 'en-US' }];
        synthesis.cancel = () => {};
        synthesis.speak = utterance => {
          window.flashSpeech.push(utterance.text);
          utterance.onend();
        };
        Object.defineProperty(window, 'speechSynthesis', { value: synthesis, configurable: true });
        Object.defineProperty(window, 'SpeechSynthesisUtterance', { configurable: true, value: class { constructor(text) { this.text = text; } } });
      });
      const speaker = flash.locator('.vocab-card-word').getByRole('button', { name: 'Nghe phát âm', exact: true });
      const word = await flash.locator('.vocab-flip-front strong').innerText();
      await speaker.click();
      assert.deepEqual(await page.evaluate(() => window.flashSpeech), [word]);
      assert.equal(await flash.getByText(/Đã phát|Đang phát/).count(), 0);
      await flash.getByRole('button', { name: 'Hiện đáp án', exact: true }).press('Space');
      await speaker.click();
      assert.deepEqual(await page.evaluate(() => window.flashSpeech), [word, word]);
      await flash.getByRole('button', { name: 'Lật lại thẻ', exact: true }).waitFor();
      await flash.getByRole('button', { name: '✓ Đã học từ này', exact: true }).click();
      await flash.getByText('1/20', { exact: true }).waitFor();
      await flash.getByRole('button', { name: 'Hiện đáp án', exact: true }).waitFor();
      await flash.getByRole('button', { name: '← Tạm dừng', exact: true }).click();
      await page.getByRole('heading', { name: 'Chọn lượt học', exact: true }).waitFor();
      await page.goto(new URL('/#/tu-vung', base).href);
      await page.getByRole('link', { name: /Từ vựng C2/ }).click();
      await page.getByRole('heading', { name: 'Từ vựng C2', level: 1 }).waitFor();
      await page.getByRole('button', { name: /ubiquitous/ }).click();
      const dictionary = page.getByRole('dialog', { name: 'Tra từ nhanh' });
      await dictionary.getByLabel('Ngôn ngữ tra cứu').selectOption('vi');
      await dictionary.getByRole('textbox').fill('xin chao');
      await dictionary.getByRole('button', { name: 'Tra từ', exact: true }).click();
      await dictionary.getByRole('heading', { name: 'hello', exact: true }).waitFor();
      await dictionary.getByRole('textbox').fill('thuat toan');
      await dictionary.getByRole('button', { name: 'Tra từ', exact: true }).click();
      await dictionary.getByRole('heading', { name: 'algorithm', exact: true }).waitFor();
      await dictionary.getByRole('button', { name: 'Đóng tra từ', exact: true }).click();
      console.log('PASS C2 vocabulary group and Vietnamese lookup in the same catalog');

      const courseId = process.env.ESTUDY_SMOKE_COURSE_ID;
      if (courseId) {
        await page.goto(new URL(`/#/khoa-hoc/${courseId}`, base).href);
        const enroll = page.getByRole('button', { name: 'Ghi danh →', exact: true });
        const firstLesson = page.getByRole('link', { name: /Bài 1/ });
        await enroll.or(firstLesson).first().waitFor();
        if (await enroll.isVisible()) await enroll.click();
        await firstLesson.click();
        await page.getByRole('button', { name: /^(Mở bài học|Học lại bài) →$/ }).click();
        const quiz = page.getByRole('button', { name: 'Nộp bài', exact: true });
        await quiz.waitFor();
        assert.equal(await page.getByText('Đáp án · Good morning', { exact: true }).count(), 0);
        await page.getByRole('radio', { name: 'A. Good morning', exact: true }).check();
        await page.getByRole('radio', { name: 'B. Goodbye', exact: true }).check();
        await quiz.click();
        await page.getByText('2/2 câu đúng · 2/2 điểm (100%)', { exact: true }).waitFor();
        await page.getByRole('status').getByText('Đáp án · Good morning', { exact: true }).waitFor();
        const discussion = page.getByRole('region', { name: 'Thảo luận bài học' });
        await discussion.getByRole('button', { name: 'Viết bình luận' }).click();
        const comment = `<b>Bình luận Chromium ${randomUUID().slice(0, 8)}</b>`;
        await discussion.getByLabel('Nội dung bình luận').fill(comment);
        const posted = page.waitForResponse(response => response.request().method() === 'POST' &&
          response.url().includes('/lesson-discussions/'));
        await discussion.getByRole('button', { name: 'Gửi', exact: true }).click();
        assert.equal((await posted).status(), 204);
        const savedComment = discussion.locator('.academic-comment-text').filter({ hasText: comment });
        await savedComment.waitFor();
        assert.equal(await discussion.locator('.academic-comment-text b').count(), 0);
        await page.reload();
        await savedComment.waitFor();
        const lessonNavigation = page.getByRole('navigation', { name: 'Điều hướng bài học' });
        await lessonNavigation.getByRole('link', { name: /Bài tiếp theo/ }).click();
        await page.getByRole('heading', { name: 'Bài ôn tiếp theo', exact: true }).waitFor();
        await lessonNavigation.getByRole('link', { name: /Bài trước/ }).click();
        await page.getByRole('link', { name: /Tiếp tục bài học/ }).click();
        await page.getByText('2/2 câu đúng · 2/2 điểm (100%)', { exact: true }).waitFor();
        await page.getByRole('button', { name: 'Làm lại trắc nghiệm', exact: true }).click();
        await page.getByRole('radio', { name: 'B. Good night', exact: true }).check();
        await page.getByRole('radio', { name: 'A. Hello', exact: true }).check();
        await quiz.click();
        await page.getByText('0/2 câu đúng · 0/2 điểm (0%)', { exact: true }).waitFor();
        await page.getByRole('button', { name: 'Hoàn thành bài học', exact: true }).click();
        const result = page.getByRole('region', { name: 'Kết quả hoàn thành' });
        await result.getByText('Lịch sử làm trắc nghiệm (2 lượt)', { exact: true }).click();
        await result.getByText(/Lượt 1 · 2\/2 câu đúng/).waitFor();
        await page.reload();
        await result.getByText('Lịch sử làm trắc nghiệm (2 lượt)', { exact: true }).click();
        await result.getByText(/Lượt 2 · 0\/2 câu đúng/).waitFor();
        console.log('PASS published Quiz, persistent discussion and previous/next navigation with session resume');
      }

      if (studyChecks) await checkSelfStudy(page, context);
      let releaseCaption;
      const captionGate = new Promise(resolve => { releaseCaption = resolve; });
      if (studyChecks) await page.route('**/media/greetings-en.vtt', async route => {
        await captionGate;
        await route.continue();
      });
      await page.goto(new URL('/#/video/english-greetings-estudy', base).href);
      const video = page.locator('video');
      await video.waitFor();
      await video.evaluate(async element => { element.muted = true; await element.play(); });
      await page.waitForFunction(() => document.querySelector('video')?.currentTime > 0);
      await page.getByLabel('Phụ đề', { exact: true }).selectOption('en');
      if (studyChecks) {
        await page.getByText('Đang tải phụ đề…', { exact: true }).waitFor();
        releaseCaption();
      }
      await page.waitForFunction(() => Array.from(document.querySelector('video').textTracks)
        .some(track => track.mode === 'showing' && track.cues?.length > 0));
      if (studyChecks) {
        await page.getByText('Đang tải phụ đề…', { exact: true }).waitFor({ state: 'hidden' });
        await page.locator('track[srclang="en"]').dispatchEvent('error');
        await page.getByText('Không tải được phụ đề. Bạn có thể xem lời thoại.', { exact: true }).waitFor();
        await page.getByRole('button', { name: 'Xem lời thoại', exact: true }).click();
        await page.getByText('Good morning! How are you?', { exact: true }).waitFor();
      }
      await video.evaluate(element => element.pause());
      console.log('PASS bundled video playback and caption selection');

      if (process.env.ESTUDY_SMOKE_MEDIA_SNAPSHOT) {
        const { audioPath } = JSON.parse(readFileSync(process.env.ESTUDY_SMOKE_MEDIA_SNAPSHOT, 'utf8'));
        assert.match(audioPath, /^\/khoa-hoc(?:\/[\da-f-]{36}){3}$/);
        await page.goto(new URL('/#' + audioPath, base).href);
        const audio = page.locator('audio[controls]');
        const resume = page.getByRole('button', { name: 'Tiếp tục bài học', exact: true });
        await audio.or(resume).first().waitFor();
        if (await resume.isVisible()) await resume.click();
        await audio.waitFor();
        await audio.evaluate(async element => { element.muted = true; await element.play(); });
        await page.waitForFunction(() => document.querySelector('audio')?.currentTime > 0);
        await audio.evaluate(element => element.pause());
        const audioPanel = page.getByRole('region', { name: 'Âm thanh học tập' });
        await audioPanel.getByText('Bản chép lời', { exact: true }).click();
        await audioPanel.locator('details[open] p[lang="en"]').waitFor();
        console.log('PASS protected audio playback and transcript on the pinned course version');
      }
    }
    if (process.env.ESTUDY_SMOKE_TEACHER_REPORT === '1') {
      await checkTeacherReport(page, context, process.env.ESTUDY_SMOKE_REPORT_COURSE_ID || process.env.ESTUDY_SMOKE_COURSE_ID);
    }
    assert.deepEqual(errors, []);
  } finally { await browser.close(); }
}

main().catch(error => { console.error(error); process.exitCode = 1; });
