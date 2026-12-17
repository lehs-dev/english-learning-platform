import assert from 'node:assert/strict';
import { example } from '../scripts/mock/contract.mjs';

export async function workspaces({ browser, page, width, origin }) {
  const samples = example('A03', 'firstLesson', 0);
  const errors = [];
  const contexts = [];
  async function actor(name) {
    const p = await browser.newPage({ viewport: { width, height: 860 } });
    contexts.push(p);
    p.on('pageerror', e => errors.push(e.message));
    p.on('response', r => {
      if (r.status() >= 400 && r.status() !== 401 && r.status() !== 409)
        errors.push(r.status() + ' ' + new URL(r.url()).pathname);
    });
    p.setDefaultTimeout(5000);
    const open = async path => {
      await p.goto(origin + '/#/' + path);
    };
    const button = name =>
      p.getByRole('button', { name, exact: true }).first().click();
    const fill = (name, value) =>
      p.getByLabel(name, { exact: true }).first().fill(value);
    const visible = text =>
      p.getByText(text, { exact: false }).first().waitFor();
    const fits = async () =>
      assert(
        await p.evaluate(
          () => document.documentElement.scrollWidth <= innerWidth
        ),
        'Overflow ' + width + ' ' + p.url()
      );
    await open('login');
    await fill('Email', name + '@example.test');
    await fill('Mật khẩu', samples.password);
    await button('Đăng nhập');
    await visible('Đăng xuất');
    return { p, open, button, visible, fill, fits };
  }
  try {
    const learner = await actor('learner');
    const { open, button, visible, fill, p, fits } = learner;
    await open('dictionary');
    await p.getByRole('searchbox').fill('set');
    await button('Tìm');
    await p.getByRole('heading', { name: /set/ }).first().click();
    await visible('He set his bag');
    await fits();
    await open('decks/7');
    await button('Gỡ thẻ');
    await visible('Bộ này chưa');
    await open('decks/8');
    p.once('dialog', dialog => dialog.dismiss());
    await button('Gỡ thẻ');
    await visible('Gỡ thẻ');
    p.once('dialog', dialog => dialog.accept());
    await button('Gỡ thẻ');
    await visible('Bộ này chưa');
    await open('lessons');
    await visible('Ở quán cà phê');
    await fits();
    await open('study/9007199254740993');
    await visible('Ở quán cà phê');
    await button('Hoàn thành');
    await visible('20 XP');
    await open('study/49?mode=Read');
    await button('Xem hai cột');
    await visible('Thư viện mở cửa');
    await fits();
    await open('khoa-hoc/12');
    await button('Ghi danh');
    await p.getByText('Mở bài', { exact: true }).last().click();
    await button('Phần 3');
    await button('Hoàn thành');
    await visible('Đã hoàn thành');
    await open('khoa-hoc/12');
    await visible('1/4 bài');
    await button('Rời lớp');
    await button('Ở lại');
    await visible('1/4 bài');
    await button('Rời lớp');
    await button('Rời lớp và xóa tiến độ');
    await visible('Đã rời lớp');
    await open('khoa-hoc/12');
    await button('Ghi danh');
    await visible('0/4 bài');
    await fits();
    const teacher = await actor('teacher');
    await teacher.visible('Tổng quan giảng dạy');
    await teacher.open('manage');
    await teacher.button('Bài học');
    await teacher.button('Tạo bài học');
    await teacher.fill('Tiêu đề', 'Luyện phỏng vấn');
    await teacher.button('+ Tài liệu');
    await teacher.fill('Markdown', '## Mở đầu\n\n**Hello**\n\n- Xin chào');
    await teacher.p.getByRole('heading', { name: 'Mở đầu' }).waitFor();
    await teacher.button('+ Video');
    await teacher.p
      .locator('input[type=file]')
      .setInputFiles('public/media/cafe.mp4');
    await teacher.visible('Sẵn sàng');
    await teacher.button('+ Trắc nghiệm');
    await teacher.fill('Tiếng Anh', 'Choose the correct answer');
    await teacher.fill('Lựa chọn 1', 'Yes');
    await teacher.fill('Lựa chọn 2', 'No');
    await teacher.button('Lưu bản nháp');
    await teacher.visible('Xuất bản');
    await teacher.fits();
    await teacher.button('Xuất bản');
    await teacher.visible('Đã phát hành');
    const admin = await actor('admin');
    await admin.visible('Hoạt động từ');
    await admin.open('accounts');
    await admin.visible('@teacher');
    await admin.fits();
    await admin.open('roles');
    await admin.visible('Tạo nhóm quyền');
    await open('friends');
    await p.getByRole('searchbox').fill('@teacher');
    await button('Tìm');
    await button('Kết bạn');
    await visible('Hủy lời mời');
    await teacher.open('friends');
    await teacher.button('Đồng ý');
    await teacher.p.getByText('Nhắn tin', { exact: true }).click();
    await teacher.visible('Gửi');
    await open('friends');
    await p.getByText('Nhắn tin', { exact: true }).click();
    await fill('Tin nhắn', 'Chào bạn 👋');
    await button('Gửi');
    await teacher.visible('Chào bạn 👋');
    assert.equal(await p.getByText('Chào bạn 👋', { exact: true }).count(), 1);
    await fits();
    await teacher.open('friends');
    await teacher.button('Hủy kết bạn');
    await p.waitForURL('**/#/chat');
    await visible('Chưa có dữ liệu');
    assert.equal(await p.getByText('Chào bạn 👋').count(), 0);
    await button('Đăng xuất');
    await visible('Chơi thử ngay');
    assert.equal(await p.getByText('Hoài An').count(), 0);
    assert.deepEqual(errors, []);
    console.log(
      width,
      'learner, teacher, admin, multipart, messages and sign-out OK'
    );
  } catch (e) {
    for (const p of contexts)
      console.error(p.url(), (await p.locator('body').innerText()).slice(-400));
    console.error(errors);
    throw e;
  } finally {
    for (const p of contexts) await p.close();
  }
}
