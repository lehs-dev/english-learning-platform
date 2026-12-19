import { lessons } from './browserLessons.mjs';
import { compareLayouts } from './browserShots.mjs';
import assert from 'node:assert/strict';
import { example } from '../scripts/mock/contract.mjs';

export async function workspaces({ browser, page, width, origin, stream }) {
  const samples = example('A03', 'firstLesson', 0);
  const errors = [];
  const contexts = [];
  async function actor(name) {
    const context = await browser.newContext({
      viewport: { width, height: 860 },
    });
    const p = await context.newPage();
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
      p
        .getByText(text, { exact: false })
        .filter({ visible: true })
        .first()
        .waitFor();
    const shot = async name => {
      await p
        .locator('main [role=status]')
        .filter({ hasText: 'Đang tải' })
        .first()
        .waitFor({ state: 'hidden' });
      await fits();
      if (process.env.ESTUDY_SHOTS)
        await p.screenshot({
          path: '/tmp/estudy-' + name + '-' + width + '.png',
        });
    };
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
    await p
      .getByRole('dialog')
      .getByRole('button', { name: 'Đăng nhập', exact: true })
      .click();
    await visible('Đăng xuất');
    return { p, open, button, visible, fill, fits, shot };
  }
  try {
    const learner = await actor('learner');
    const { open, button, visible, fill, p, fits } = learner;
    // Compare the wide learner workspace with a narrow stacked layout.
    const wide = width === 1280;
    if (wide) await p.setViewportSize({ width: 1892, height: 944 });
    const capture = async name => {
      await p
        .locator('main [role=status]')
        .first()
        .waitFor({ state: 'hidden' });
      await fits();
      assert.equal(await p.locator('main [role=alert]').count(), 0);
      if (process.env.ESTUDY_SHOTS)
        await p.screenshot({
          path: '/tmp/estudy-' + name + '-' + (wide ? 1892 : width) + '.png',
        });
    };
    await visible('Kế hoạch hôm nay');
    await visible('chặng đường đến');
    await capture('home');
    assert.equal(await p.locator('.skill-grid a[href="#/sounds"]').count(), 1);
    const nextLink = await p
      .locator('.task-line[data-next=true] a')
      .first()
      .getAttribute('href');
    assert(nextLink.includes('?task='));
    assert(
      await p
        .locator('.book-streak')
        .evaluate(
          streak =>
            streak.querySelector('small').getBoundingClientRect().top >=
            streak.querySelector('b').getBoundingClientRect().bottom
        )
    );
    for (const [route, label] of [
      ['typing', 'Môi trường công việc'],
      ['vocabulary', 'Oxford 3000'],
      ['grammar', 'Động từ to be'],
      ['sounds', 'Nguyên âm đơn'],
      ['reading', 'The benefits of learning English'],
      ['videos', 'Gợi ý bắt đầu'],
      ['friends', 'Tên tìm bạn'],
      ['paths', 'Mục lục'],
      ['profile', 'Quyền riêng tư'],
    ]) {
      if (route === 'profile')
        await p.getByRole('link', { name: 'Cài đặt', exact: true }).click();
      else if (wide) await p.locator('nav a[href="#/' + route + '"]').click();
      else await p.getByLabel('Chuyển màn hình').selectOption(route);
      await visible(label);
      await capture(route);
      if (route === 'typing') {
        await p
          .getByRole('link', { name: /Du lịch/ })
          .first()
          .click();
        await p.locator('main .lesson-link').first().waitFor();
        await fits();
      }
      if (route === 'vocabulary') {
        await p
          .getByRole('link', { name: /Oxford 3000/ })
          .first()
          .click();
        await visible('set ·');
        await p.getByRole('button', { name: /^A1 ·/ }).click();
        await p.getByRole('button', { name: /Du lịch/ }).click();
        await visible('ticket · A1');
        await capture('oxford');
        await p.getByRole('button', { name: '＋ Lưu' }).first().click();
        await p.getByLabel('Bộ từ', { exact: true }).waitFor();

        await fits();
      }
      if (route === 'grammar') {
        await button('C2');
        await visible('Câu chẻ với what');
        await button('Ngữ pháp cốt lõi');
        await visible('51 bài');
        await p.locator('.grammar-list .path-link').first().waitFor();
      }
      if (route === 'paths') {
        assert.equal(
          await p
            .getByRole('link', { name: /^Tiếp theo ·/ })
            .getAttribute('href'),
          nextLink
        );
        await p.locator('.chapters button').nth(1).click();
        await visible('Chương 2/');
      }
      if (route === 'sounds') {
        await button('Anh – Anh');
        await visible('/ɒ/');
        await p.getByRole('button', { name: /sheep/ }).click();
        await visible('Luyện âm /iː/');
        const duration = await p
          .locator('main audio')
          .first()
          .evaluate(async a => {
            await a.play();
            a.pause();
            return a.duration;
          });
        assert(duration > 0 && Number.isFinite(duration));
      }
      if (route === 'reading') {
        await button('A2');
        await p
          .getByLabel('Chủ đề', { exact: true })
          .selectOption({ label: 'Du lịch' });
        await visible('Du lịch · Câu 3');
        await button('Dịch ngẫu nhiên');
        await p.getByLabel('Câu trả lời', { exact: true }).waitFor();
        await p
          .getByText(
            /Nhà ga ở đâu\?|Tôi muốn một vé khứ hồi\.|Bữa sáng có được bao gồm không\?/
          )
          .first()
          .waitFor();
        await fits();
      }
      if (route === 'videos') {
        await p.getByLabel('Độ khó', { exact: true }).selectOption('3');
        await visible('Cuộc họp đầu tuần');
        await p.getByLabel('Độ khó', { exact: true }).selectOption('');
        await p.getByRole('searchbox').fill('chào');
        await button('Tìm');
        await visible('Chào hỏi và làm quen');
        await p.getByText('Ở quán cà phê').first().waitFor({ state: 'hidden' });
      }
    }
    if (wide) await p.setViewportSize({ width, height: 860 });
    await open('typing');
    await p.locator('.level-list .path-link').first().click();
    await p.getByRole('link', { name: 'Nói nhại' }).first().click();
    await visible('Đã luyện âm');
    await compareLayouts(p, 'shadowing', fits);
    await button('Đã luyện âm');
    await button('Phần tiếp theo →');
    await visible('She is my friend.');
    await open('study/46');
    await visible('Ghi âm trên máy');
    await p.locator('.sound-guide strong').filter({ hasText: '/e/' }).waitFor();
    const sent = [];
    const recordRequest = r => {
      if (r.method() !== 'GET') sent.push(r.url());
    };
    p.on('request', recordRequest);
    await button('Ghi âm trên máy');
    await p
      .locator('.voice-recorder time')
      .filter({ hasText: /0:0[1-9]/ })
      .waitFor();
    await button('Dừng ghi');
    const recording = p.locator('audio[src^="blob:"]');
    await recording.press('Space');
    await p.waitForFunction(
      () => document.querySelector('audio[src^="blob:"]')?.currentTime > 0
    );
    await recording.press('Space');
    p.off('request', recordRequest);
    await compareLayouts(p, 'recorded', fits);
    assert.deepEqual(sent, []);
    await p.context().clearPermissions();
    await p.evaluate(() => {
      navigator.mediaDevices.getUserMedia = () =>
        Promise.reject(new DOMException('denied', 'NotAllowedError'));
    });
    await button('Ghi âm trên máy');
    await visible('Không mở được micro');
    assert.equal(await recording.count(), 1);
    assert.equal(await p.locator('audio[src*="assets"]').count(), 1);
    const released = p.waitForResponse('**/me/study-device/release');
    await button('Kết thúc phiên học trên máy');
    assert.equal((await released).status(), 204);
    await p.waitForURL('**/#/');
    await open('dictionary');
    await visible('He set his bag');
    await button('Nghe set giọng US');
    await p.waitForFunction(
      () => document.querySelector('.dictionary-entry audio')?.duration > 0
    );
    const search = p.getByRole('searchbox');
    await search.fill('tick');
    await p
      .getByRole('option', { name: /ticket/ })
      .first()
      .waitFor();
    await learner.shot('autocomplete');
    await search.press('ArrowDown');
    await search.press('Enter');
    await p
      .locator('.dictionary-entry h1')
      .filter({ hasText: 'ticket' })
      .waitFor();
    await search.fill('set');
    await button('Tìm');
    await p.getByRole('link', { name: /set ·/ }).first().click();
    await visible('He set his bag');
    if (wide) await p.setViewportSize({ width: 1892, height: 944 });
    await capture('dictionary');
    if (wide) await p.setViewportSize({ width, height: 860 });
    await fits();
    await open('verbs');
    await visible('235 động từ');
    await learner.shot('verbs');
    await p.getByRole('searchbox').fill('went');
    await button('Tìm');
    await p.getByRole('link', { name: 'go', exact: true }).click();
    await visible('Quá khứ đơn · went');
    await open('affixes');
    await button('Hậu tố · 46');
    await learner.shot('affixes');
    await p.getByRole('link', { name: /^-er/ }).first().click();
    await visible('teacher');
    await open('decks');
    const retryKeys = [];
    await p.route('**/api/v2/me/decks', async route => {
      if (route.request().method() !== 'POST') return route.continue();
      retryKeys.push(route.request().headers()['idempotency-key']);
      if (retryKeys.length === 1) {
        await route.fetch();
        return route.abort('failed');
      }
      return route.continue();
    });
    await fill('Tên bộ', 'Công việc');
    await button('Tạo bộ từ');
    await visible('Không thể kết nối');
    await button('Tạo bộ từ');
    await visible('Công việc ·');
    assert.equal(await p.getByText('Công việc ·', { exact: false }).count(), 1);
    assert(
      retryKeys[0] && retryKeys.length === 2 && retryKeys[0] === retryKeys[1]
    );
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
    await open('paths/25');
    await visible('ticket · A1');
    const ticket = p
      .locator('.word-progress article')
      .filter({ hasText: 'ticket · A1' })
      .first();
    await ticket.getByRole('button', { name: '＋ Lưu' }).click();
    await ticket.getByLabel('Bộ từ', { exact: true }).selectOption('7');
    await button('Lưu từ');
    await visible('Đã lưu vào bộ từ');
    await open('decks/7');
    await visible('ticket');
    await open('lessons');
    await visible('Ở quán cà phê');
    await fits();
    await open('study/9007199254740993');
    await visible('Ở quán cà phê');
    await button('Hoàn thành');
    await visible('20 XP · Cấp 1');
    await open('study/49?mode=Read');
    await button('Xem hai cột');
    await visible('Thư viện mở cửa');
    await fits();
    await open('khoa-hoc');
    await visible('Giao tiếp cơ bản');
    await learner.shot('classes');
    await open('giao-vien');
    await visible('Minh Anh');
    await learner.shot('teachers');
    await open('khoa-hoc/12');
    await visible('Ghi danh');
    await learner.shot('detail');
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
    await p
      .getByRole('link', { name: 'Thảo luận', exact: true })
      .first()
      .click();
    await fill('Bình luận', 'Khi nào dùng Good evening ạ?');
    await p.getByLabel('Đặt câu hỏi').check();
    await button('Gửi bình luận');
    await visible('Khi nào dùng Good evening ạ?');
    const teacher = await actor('teacher');
    await teacher.visible('Tổng quan giảng dạy');
    await teacher.shot('teacher');
    await teacher.open('questions');
    await teacher.visible('Câu hỏi cần trả lời');
    await teacher.shot('questions');
    await teacher.p.locator('main a[href^="#/comments/"]').first().click();
    await teacher.visible('Khi nào dùng Good evening ạ?');
    await teacher.button('Trả lời');
    await teacher.fill('Bình luận', 'Em dùng khi chào ai đó vào buổi tối nhé.');
    await teacher.button('Gửi bình luận');
    await teacher.visible('Em dùng khi chào');
    await teacher.shot('discussion');
    await teacher.open('questions');
    await teacher.visible('Bạn đã trả lời hết');
    await teacher.open('students');
    await teacher.visible('Hoài An');
    await teacher.shot('roster');
    await teacher.p.getByLabel('Chọn lớp').selectOption('13');
    await teacher.visible('Chưa có học viên phù hợp');
    await teacher.open('manage');
    await teacher.visible('Giao tiếp cơ bản');
    await teacher.shot('manage');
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
    await teacher.button('Thêm lựa chọn');
    await teacher.button('Xóa lựa chọn 3');
    await teacher.p
      .locator('.studio-editor article')
      .last()
      .evaluate(el => el.scrollIntoView({ block: 'center' }));
    await teacher.shot('studio');
    await teacher.button('Lưu bản nháp');
    await teacher.visible('Xuất bản');
    await teacher.fits();
    const tab = await teacher.p.context().newPage();
    contexts.push(tab);
    tab.setDefaultTimeout(6000);
    await tab.goto(origin + '/#/manage');
    await tab
      .getByRole('button', { name: 'Bài học', exact: true })
      .first()
      .click();
    await tab
      .getByRole('button', { name: 'Mở bài', exact: true })
      .first()
      .click();
    await tab.getByLabel('Tiêu đề', { exact: true }).fill('Nội dung giữ lại');
    await teacher.fill('Tiêu đề', 'Luyện phỏng vấn mới');
    const replaced = teacher.p.waitForResponse(
      r => r.request().method() === 'PUT'
    );
    await teacher.button('Lưu bản nháp');
    assert.equal((await replaced).status(), 200);
    await tab.getByRole('button', { name: 'Lưu bản nháp' }).click();
    await tab.getByText('Bản đang soạn', { exact: false }).waitFor();
    assert.equal(
      await tab.getByLabel('Tiêu đề', { exact: true }).inputValue(),
      'Nội dung giữ lại'
    );
    await tab.close();
    contexts.pop();
    await teacher.button('Xuất bản');
    await teacher.visible('Đã phát hành');
    await teacher.open('manage/new');
    await teacher.fill('Tên lớp', 'Tiếng Anh cho kỳ nghỉ');
    await teacher.fill(
      'Giới thiệu',
      'Cùng luyện giao tiếp khi đặt phòng và mua vé.'
    );
    await teacher.p.getByLabel('Chủ đề lớp học').selectOption({ index: 1 });
    await teacher.shot('new-class');
    await teacher.button('Tạo lớp mới');
    await teacher.visible('Gửi duyệt');
    await teacher.button('Gửi duyệt');
    await teacher.visible('Chờ duyệt');
    const admin = await actor('admin');
    await admin.visible('Hoạt động từ');
    await admin.shot('admin');
    await admin.open('approvals');
    await admin.visible('Vòng 1');
    await admin.shot('approvals');
    await admin.button('Duyệt lớp');
    await admin.visible('Không còn lớp chờ duyệt');
    await admin.button('Đã duyệt');
    await admin.visible('Vòng 1');
    await teacher.visible('Đã đóng');
    await teacher.shot('managed-detail');
    await admin.open('editor');
    await admin.p.getByLabel('Lọc theo kỹ năng').selectOption('Grammar');
    await admin.visible('Động từ to be');
    await admin.shot('editor');
    await admin.fill('Tìm theo tên bài', 'Mạo từ');
    await admin.button('Tìm');
    await admin.visible('Mạo từ (a, an, the)');
    await admin.fits();
    await admin.button('Ẩn bài');
    await admin.fill('Lý do thay đổi hiển thị', 'Kiểm tra nội dung');
    await admin.button('Xác nhận ẩn');
    await admin.button('Hiện bài');
    await admin.fill('Lý do thay đổi hiển thị', 'Đã kiểm tra');
    await admin.button('Xác nhận hiện');
    await admin.visible('Ẩn bài');
    await admin.p
      .getByLabel('Kỹ năng', { exact: true })
      .selectOption('Passage');
    await admin.button('Tạo bài học');
    await admin.fill('Tiêu đề', 'Dịch đoạn văn');
    await admin.button('+ Dịch');
    const rule = admin.p.getByLabel('Hoàn thành', { exact: true });
    assert.equal(await rule.inputValue(), 'AllRequired');
    assert(await rule.locator('option[value=Manual]').isDisabled());
    await admin.fill('Tiếng Anh', 'I read books.');
    await admin.fill('Tiếng Việt', 'Tôi đọc sách.');
    await admin.button('Lưu bản nháp');
    await admin.button('Xuất bản');
    await admin.visible('Chặn phiên bản');
    await admin.open('classroom');
    await admin.fill('Mã lớp', '12');
    await admin.button('Mở lớp');
    await admin.visible('Bài học trong lớp #12');
    await admin.button('Mở bài');
    await admin.p.getByRole('heading', { name: 'Mở đầu' }).waitFor();
    await admin.fits();
    await admin.open('accounts');
    await admin.visible('@teacher');
    await admin.shot('accounts');
    await admin.fits();
    await admin.open('publish');
    await admin.fill('Tên lộ trình', 'Hai nhóm bài');
    await admin.fill('Mã lộ trình', 'two-groups');
    await admin.fill('Tên nhóm bài', 'Lời chào');
    await admin.button('Chọn từ kho học liệu');
    await admin.fill('Tìm bài học', 'Lời chào');
    await admin.button('Thêm vào nhóm');
    await admin.button('Đóng danh sách');
    await admin.button('Thêm nhóm bài');
    await admin.p.getByLabel('Tên nhóm bài').last().fill('Video');
    await admin.p
      .getByLabel('Mã bài theo thứ tự', { exact: false })
      .last()
      .fill('9007199254740993');
    await admin.button('↑ Đưa lên');
    await admin.fits();
    const create = admin.p.waitForRequest(r => r.method() === 'POST');
    await admin.button('Tạo phiên bản');
    const payload = (await create).postDataJSON();
    assert.deepEqual(payload.groups, [
      { title: 'Video', items: [{ lessonId: '9007199254740993' }] },
      { title: 'Lời chào', items: [{ lessonId: '43' }] },
    ]);
    await admin.visible('2 bài · Bản nháp');
    await admin.button('Xuất bản lộ trình');
    await admin.visible('2 bài · Đã xuất bản');
    await admin.fits();
    await admin.open('roles');
    await admin.visible('Tạo nhóm quyền');
    await admin.p.getByText('Tạo nhóm quyền', { exact: false }).first().click();
    await admin.shot('roles');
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
    // The recipient can get the event before the sender receives the POST response.
    await Promise.all(
      [p, teacher.p].map(async chat => {
        const delivered = chat
          .getByRole('log')
          .getByText('Chào bạn 👋', { exact: true });
        await delivered.first().waitFor({ state: 'visible' });
        assert.equal(await delivered.count(), 1);
      })
    );
    await fits();
    if (width === 1280) {
      let connections = 0,
        resumed;
      const note = {
        kind: 'NotificationCreated',
        eventId: '9007199254740993',
        occurredAt: '2026-12-18T01:00:00Z',
        otherId: null,
        message: null,
        notification: {
          kind: 'Friendship',
          notificationId: '12',
          targetType: 'Friendship',
          targetId: '12',
          readAt: null,
          title: 'Bạn bè',
          createdAt: '2026-12-18T01:00:00Z',
        },
      };
      const frame =
        'id: ' +
        note.eventId +
        '\nevent: ' +
        note.kind +
        '\ndata: ' +
        JSON.stringify(note) +
        '\n\n';
      stream.interrupt = (req, res, next) => {
        if (++connections === 1) {
          res.writeHead(200, { 'Content-Type': 'text/event-stream' });
          res.write('retry: 700\n' + frame + frame);
          setTimeout(() => res.end(), 150);
          return;
        }
        resumed = req.headers['last-event-id'];
        delete stream.interrupt;
        next();
      };
      const timeline = [];
      p.on('request', r => {
        if (r.url().endsWith('/messages')) timeline.push(r.url());
      });
      await p.reload();
      await visible('Chào bạn 👋');
      await p.waitForRequest(
        r => r.url().endsWith('/messages') && timeline.length >= 2,
        { timeout: 7000 }
      );
      assert.equal(resumed, note.eventId);
      assert.equal(
        await p.getByText('Chào bạn 👋', { exact: true }).count(),
        1
      );
    }
    await teacher.open('notifications');
    await teacher.visible('Bạn có tin nhắn mới');
    await teacher.button('Đánh dấu đã xem');
    await teacher.open('friends');
    await teacher.button('Hủy kết bạn');
    await p.waitForURL('**/#/chat');
    await visible('Chưa có dữ liệu');
    assert.equal(await p.getByText('Chào bạn 👋').count(), 0);
    await open('review');
    const flip = p.locator('.due-card .card-face').first();
    await flip.press('3');
    assert.equal(await p.locator('.rating-options').count(), 0);
    await flip.press('Space');
    await p.locator('.due-card .rating-options').first().waitFor();
    await p.evaluate(() =>
      Promise.all(
        document
          .getAnimations()
          .filter(a => a.effect.getTiming().iterations !== Infinity)
          .map(a => a.finished.catch(() => {}))
      )
    );
    await learner.shot('review');
    await flip.press('3');
    await visible('Đã ôn · +2 XP');
    await lessons(learner);
    await open('study/43');
    await fill('Câu trả lời', 'Bản đang gõ');
    const second = await actor('learner');
    await second.open('study/43');
    await second.button('Hủy');
    await second.visible('Hoài An');
    assert.equal(
      await p.locator('input[name=answer]').inputValue(),
      'Bản đang gõ'
    );
    await second.open('study/43');
    await second.button('Chuyển sang máy này');
    await second.visible('Tôi khỏe.');
    assert.equal(await second.p.locator('input[name=answer]').inputValue(), '');
    await p.waitForURL('**/#/');
    assert.equal(await p.locator('input[name=answer]').count(), 0);
    await button('Đăng xuất');
    await visible('Chơi thử ngay');
    assert.equal(await p.getByText('Hoài An').count(), 0);
    await second.p.getByRole('link', { name: 'Cài đặt', exact: true }).click();
    await second.p
      .getByRole('link', { name: 'Đăng ký dạy', exact: true })
      .click();
    await second.fill('Học vấn', 'Đại học');
    await second.fill('Giới thiệu', 'Giảng dạy tiếng Anh');
    await second.p.locator('input[type=file]').setInputFiles({
      name: 'degree.png',
      mimeType: 'image/png',
      buffer: Buffer.from(
        'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=',
        'base64'
      ),
    });
    await second.visible('Sẵn sàng');
    await second.button('Gửi hồ sơ');
    await second.visible('Chờ duyệt');
    const oldTab = await second.p.context().newPage();
    await oldTab.goto(origin + '/#/lessons');
    await oldTab.getByText('Ở quán cà phê').first().waitFor();
    await admin.open('teachers');
    await admin.visible('Giảng dạy tiếng Anh');
    await admin.shot('applications');
    await admin.button('Duyệt');
    await second.visible('Chơi thử ngay');
    await oldTab
      .getByText('Chơi thử ngay', { exact: false })
      .first()
      .waitFor({ timeout: 5000 });
    await oldTab.close();
    await second.open('login');
    await second.fill('Email', 'learner@example.test');
    await second.fill('Mật khẩu', samples.password);
    await second.p
      .getByRole('dialog')
      .getByRole('button', { name: 'Đăng nhập', exact: true })
      .click();
    await second.visible('Tổng quan giảng dạy');
    assert.equal(
      await second.p.getByText('Tự học', { exact: true }).count(),
      0
    );
    await second.open('friends');
    await second.visible('@teacher');
    assert.deepEqual(errors, []);
    console.log(
      width,
      'learner, teacher, admin, multipart, messages and sign-out OK'
    );
  } catch (e) {
    for (const p of contexts)
      if (!p.isClosed())
        console.error(
          p.url(),
          (await p.locator('body').innerText()).slice(-400)
        );
    console.error(errors);
    throw e;
  } finally {
    for (const p of contexts) await p.context().close();
  }
}
