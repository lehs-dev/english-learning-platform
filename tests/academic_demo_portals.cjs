const assert = require('node:assert/strict');
const { chromium } = require('playwright');
const { randomUUID } = require('node:crypto');

const portals = [
  { host: 'guest', port: process.env.GUEST_PORT || 5173, role: null, endpoint: '/catalog' },
  { host: 'learner', port: process.env.LEARNER_PORT || 5174, role: 'Learner', emailKey: 'StudentEmail', endpoint: '/demo/home' },
  { host: 'teacher', port: process.env.TEACHER_PORT || 5175, role: 'Teacher', emailKey: 'TeacherEmail', endpoint: '/teacher/demo' },
  { host: 'admin', port: process.env.ADMIN_PORT || 5176, role: 'Admin', emailKey: 'AdminEmail', endpoint: '/admin/demo' },
];

const account = '/auth/demo-account';
const origin = portal => `http://${portal.host}.localhost:${Number(portal.port)}`;
const credential = key => {
  const value = process.env[`AcademicDemo__${key}`];
  assert.ok(value, `Export AcademicDemo__${key} from the local demo .env file`);
  return value;
};

async function main() {
  const browser = await chromium.launch({ args: ['--host-resolver-rules=MAP *.localhost 127.0.0.1'] });
  try {
    const context = await browser.newContext();
    const page = await context.newPage();
    const visit = portal => page.goto(origin(portal) + (portal.role === 'Admin' ? '/admin' : '/'));
    const request = (path, body) => page.evaluate(async ({ path, body }) => {
      const options = { cache: 'no-store' };
      if (body !== undefined) {
        const csrf = await fetch('/api/v1/auth/csrf', options);
        if (!csrf.ok) return { status: csrf.status };
        options.method = 'POST';
        options.headers = { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': (await csrf.json()).token };
        options.body = JSON.stringify(body);
      }
      const response = await fetch('/api/v1' + path, options);
      return { status: response.status, data: await response.json().catch(() => null) };
    }, { path, body });

    for (const portal of portals) {
      await visit(portal);
      assert.equal((await request(account)).status, 204);
      if (portal.role) {
        const result = await request('/auth/demo-login', {
          email: credential(portal.emailKey), password: credential(`${portal.role}Password`),
          portal: portal.role === 'Admin' ? 'admin' : 'web',
        });
        assert.equal(result.status, 204, `${portal.role} through Nginx`);
        assert.equal((await request(account)).data.kind, portal.role);
      }
      assert.equal((await request(portal.endpoint)).status, 200);
    }

    const admin = portals.find(portal => portal.role === 'Admin');
    if (process.env.ESTUDY_SMOKE_STAFF === '1') {
      const teacher = portals.find(portal => portal.role === 'Teacher');
      const guest = portals.find(portal => !portal.role);
      const marker = 'Chuyên môn giao tiếp ' + randomUUID().slice(0, 8);
      await page.goto(origin(teacher) + '/#/teacher/profile');
      const editor = page.getByRole('region', { name: 'Hồ sơ nghề nghiệp' });
      const pending = editor.getByRole('button', { name: 'Rút bản gửi duyệt', exact: true });
      await editor.getByRole('button', { name: 'Lưu bản nháp', exact: true }).or(pending).first().waitFor();
      if (await pending.isVisible()) await pending.click();
      const displayName = editor.getByLabel('Tên hiển thị');
      const name = await displayName.inputValue();
      await editor.getByLabel('Giới thiệu').fill('Phụ trách luyện tiếng Anh giao tiếp.');
      await editor.getByLabel('Chuyên môn').fill(marker);
      await editor.getByLabel('Kinh nghiệm').fill('Hướng dẫn câu lạc bộ tiếng Anh tại trường.');
      const qualifications = 'Bằng cấp mô phỏng ' + randomUUID().slice(0, 8);
      await editor.getByRole('textbox', { name: /Bằng cấp/ }).fill(qualifications);
      await editor.getByRole('checkbox', { name: 'A2', exact: true }).check();
      const saved = page.waitForResponse(response => response.request().method() === 'POST' &&
        new URL(response.url()).pathname.endsWith('/teacher/public-profile'));
      await editor.getByRole('button', { name: 'Lưu bản nháp' }).click();
      assert.equal((await (await saved).json()).qualifications, qualifications);
      const image = await page.evaluate(() => {
        const canvas = document.createElement('canvas');
        canvas.width = canvas.height = 8;
        const drawing = canvas.getContext('2d');
        drawing.fillStyle = '#124a70';
        drawing.fillRect(0, 0, 8, 8);
        return canvas.toDataURL().split(',')[1];
      });
      await editor.getByLabel('Ảnh đại diện', { exact: true }).setInputFiles({ name: 'teacher.png',
        mimeType: 'image/png', buffer: Buffer.from(image, 'base64') });
      await editor.getByRole('button', { name: 'Tải ảnh đại diện', exact: true }).click();
      await editor.getByRole('img', { name: 'Ảnh đại diện trong bản hiện tại' }).waitFor();
      await editor.getByRole('button', { name: 'Gửi duyệt hồ sơ' }).click();
      await editor.getByText(/Chờ duyệt ·/).waitFor();
      const teacherId = (await request(account)).data.id;

      await page.goto(origin(admin) + '/admin#/accounts');
      const review = page.getByRole('region', { name: 'Duyệt hồ sơ công khai' });
      await review.getByRole('button', { name: 'Xem hồ sơ ' + name, exact: true }).click();
      await review.getByText(qualifications, { exact: false }).first().waitFor();
      await page.waitForFunction(() => [...document.querySelectorAll('img.academic-avatar-preview')].some(image => image.naturalWidth > 0));
      await review.getByLabel('Lý do').fill('Thông tin nghề nghiệp đã được đối chiếu.');
      await review.getByRole('button', { name: 'Ghi quyết định' }).click();
      await review.getByRole('button', { name: 'Xem hồ sơ ' + name, exact: true }).waitFor({ state: 'hidden' });
      await page.goto(origin(admin) + '/admin#/reports');
      await page.getByRole('heading', { name: 'Hoạt động theo ngày (UTC+7)' }).waitFor();
      await page.getByLabel('Khoảng thời gian (UTC+7)').selectOption('30');
      await page.waitForFunction(() => document.querySelectorAll('.academic-day-chart li').length === 30);

      await page.goto(origin(guest) + '/#/giao-vien?tab=courses&teacher=' + teacherId);
      await page.getByText(marker, { exact: false }).waitFor();
      await page.getByText(qualifications, { exact: false }).waitFor();
      await page.waitForFunction(() => document.querySelector('img.academic-avatar-preview')?.naturalWidth > 0);
      console.log('PASS Teacher edits qualifications and avatar, Admin previews and approves, Guest sees the published assets');
      await page.goto(origin(teacher) + '/#/teacher/reports');
      await page.getByRole('heading', { name: 'Tiến độ theo bài học' }).waitFor();
      await page.getByLabel('Phiên bản khóa', { exact: true }).selectOption({ index: 1 });
      const lesson = page.getByLabel('Bài học', { exact: true });
      await lesson.selectOption({ index: 1 });
      await page.getByRole('button', { name: 'Áp dụng', exact: true }).click();
      await page.getByRole('heading', { name: 'Tiến độ theo bài học' }).waitFor();
      await page.locator('.v6-card').filter({ has: page.getByRole('heading', { name: 'Tiến độ theo bài học' }) })
        .getByText('1/1 mục', { exact: true }).waitFor();
      console.log('PASS Teacher report filters by owned course and lesson in Chromium');
    }
    if (process.env.ESTUDY_SMOKE_ACCOUNTS === '1') {
      await page.goto(origin(admin) + '/admin#/users');
      await page.getByRole('button', { name: 'Tạo tài khoản', exact: true }).click();
      const form = page.getByRole('dialog', { name: 'Tạo tài khoản demo' });
      const email = 'provided-' + randomUUID().slice(0, 8) + '@estudy.test';
      const password = randomUUID() + 'Aa1!';
      await form.getByLabel('Vai trò').selectOption('Learner');
      await form.getByLabel('Tên hiển thị').fill('Học viên do Admin tạo');
      await form.getByLabel('Email @estudy.test').fill(email);
      await form.getByLabel(/^Mật khẩu/).fill(password);
      await form.getByLabel('Xác nhận mật khẩu').fill(password);
      await form.getByRole('button', { name: 'Tạo tài khoản', exact: true }).click();
      await form.waitFor({ state: 'hidden' });
      await page.getByRole('searchbox', { name: 'Tìm kiếm' }).fill(email);
      await page.getByLabel('Trạng thái tài khoản').selectOption('Active');
      const row = page.getByRole('row').filter({ hasText: email });
      await row.getByText('Hoạt động', { exact: true }).waitFor();
      const createdDay = page.getByLabel('Ngày tạo (UTC+7)', { exact: true });
      const localTime = Date.now() + 7 * 3600 * 1000;
      await createdDay.fill(new Date(localTime - 24 * 3600 * 1000).toISOString().slice(0, 10));
      await row.waitFor({ state: 'hidden' });
      await createdDay.fill(new Date(localTime).toISOString().slice(0, 10));
      await row.getByText('Hoạt động', { exact: true }).waitFor();
      await row.getByRole('button', { name: 'Vô hiệu hóa', exact: true }).click();
      const disable = page.getByRole('dialog', { name: 'Vô hiệu hóa tài khoản' });
      await disable.getByLabel('Lý do').fill('Kiểm tra thao tác trên tài khoản mẫu.');
      await disable.getByRole('button', { name: 'Xác nhận', exact: true }).click();
      await disable.waitFor({ state: 'hidden' });
      await page.getByLabel('Trạng thái tài khoản').selectOption('Disabled');
      await row.getByRole('button', { name: 'Kích hoạt lại', exact: true }).waitFor();
      await page.goto(origin(admin) + '/admin#/profile');
      const displayName = page.getByLabel('Tên hiển thị');
      const originalName = await displayName.inputValue();
      const renamed = 'Quản trị Chromium ' + randomUUID().slice(0, 7);
      async function rename(value) {
        const persisted = page.waitForResponse(response => response.request().method() === 'POST' &&
          new URL(response.url()).pathname.endsWith('/admin/demo/profile'));
        await displayName.fill(value);
        await page.getByRole('button', { name: 'Lưu', exact: true }).click();
        assert.equal((await persisted).status(), 204);
        assert.equal((await request(account)).data.name, value);
      }
      await rename(renamed);
      await rename(originalName);
      console.log('PASS Admin creates, filters by creation date and status, disables an account and updates the own profile in Chromium');

      const teacher = portals.find(portal => portal.role === 'Teacher');
      const teacherEmail = credential(teacher.emailKey);
      const openRoles = async () => {
        await page.goto(origin(admin) + '/admin#/roles');
        await page.getByRole('searchbox', { name: 'Tìm kiếm' }).fill(teacherEmail);
        return page.getByRole('row').filter({ hasText: teacherEmail });
      };
      const revoke = await openRoles();
      await revoke.getByRole('button', { name: 'Thu quyền soạn khóa', exact: true }).click();
      await revoke.getByText('Chưa cấp', { exact: true }).waitFor();
      await visit(teacher);
      assert.equal((await request('/studio/courses')).status, 401);
      const grant = await openRoles();
      await grant.getByRole('button', { name: 'Cấp quyền soạn khóa', exact: true }).click();
      await grant.getByText('Đã cấp', { exact: true }).waitFor();
      await visit(teacher);
      assert.equal((await request('/studio/courses')).status, 401);
      assert.equal((await request('/auth/demo-login', {
        email: teacherEmail, password: credential('TeacherPassword'), portal: 'web',
      })).status, 204);
      assert.equal((await request('/studio/courses')).status, 200);
      console.log('PASS Admin grants and revokes authoring through the UI, old Teacher cookie is rejected and new login restores access');
    }
    await visit(admin);
    assert.equal((await request('/auth/logout', {})).status, 204);
    for (const portal of portals) {
      await visit(portal);
      const current = await request(account);
      if (portal.role === 'Learner' || portal.role === 'Teacher') {
        assert.equal(current.data.kind, portal.role);
        assert.equal((await request('/admin/demo')).status, 403);
      } else assert.equal(current.status, 204);
    }
    const cookieDomains = (await context.cookies()).filter(cookie => cookie.name === '.AspNetCore.Identity.Application')
      .map(cookie => cookie.domain).sort();
    assert.deepEqual(cookieDomains, ['learner.localhost', 'teacher.localhost']);
    console.log('PASS Nginx Guest/Learner/Teacher/Admin hosts, role-scoped routes and isolated logout');
  } finally { await browser.close(); }
}

main().catch(error => { console.error(error); process.exitCode = 1; });
