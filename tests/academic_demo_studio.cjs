const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');
const { join } = require('node:path');
const { chromium } = require('playwright');

const base = new URL(process.env.ESTUDY_SMOKE_URL || 'http://127.0.0.1:5173');
assert.equal(base.protocol, 'http:');
assert.ok(['localhost', '127.0.0.1', 'teacher.localhost'].includes(base.hostname));

async function main() {
  const browser = await chromium.launch({ executablePath: process.env.ESTUDY_CHROMIUM_PATH });
  try {
    const page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    page.on('response', response => { if (response.status() >= 400) errors.push(`${response.status()} ${new URL(response.url()).pathname}`); });
    page.on('requestfailed', request => {
      if (request.failure()?.errorText !== 'net::ERR_ABORTED') errors.push(`${request.method()} ${new URL(request.url()).pathname}`);
    });

    const button = (root, name) => root.getByRole('button', { name, exact: true });
    const dialog = name => page.getByRole('dialog', { name, exact: true });
    function waitWrite(path) {
      return page.waitForResponse(response => response.request().method() === 'POST' && new URL(response.url()).pathname.endsWith(path));
    }
    async function submit(root, name, path, status = 200) {
      const response = waitWrite(path);
      await button(root, name).click();
      const result = await response;
      assert.equal(result.status(), status);
      return status === 204 ? null : result.json();
    }
    async function signIn(role, hash, learnerEmailKey = 'Student') {
      await page.context().clearCookies();
      const admin = role === 'Admin';
      await page.goto(new URL(`${admin ? '/admin' : '/'}?role=${role}#/khoa-hoc`, base).href);
      if (!admin) await button(page, 'Đăng nhập').click();
      const login = admin ? page.locator('.academic-admin-login') : page.getByRole('dialog');
      await login.getByLabel(admin ? 'Email' : 'Email hoặc tên đăng nhập giảng viên', { exact: true })
        .fill(process.env[`AcademicDemo__${role === 'Learner' ? learnerEmailKey : role}Email`]);
      await login.getByLabel('Mật khẩu', { exact: true }).fill(process.env[`AcademicDemo__${role}Password`]);
      await submit(login, 'Đăng nhập →', '/auth/demo-login', 204);
      await login.waitFor({ state: 'hidden' });
      await page.goto(new URL(`${admin ? '/admin' : '/'}#${hash}`, base).href);
    }
    async function play(player) {
      await player.waitFor();
      await player.evaluate(async element => { element.muted = true; await element.play(); });
      assert.ok(await player.evaluate(element => element.duration > 0));
      await player.evaluate(element => element.pause());
    }

    await page.goto(new URL('/#/khoa-hoc', base).href);
    await button(page, 'Đăng nhập').click();
    const auth = page.getByRole('dialog');
    await auth.getByLabel('Email hoặc tên đăng nhập giảng viên', { exact: true }).fill(process.env.AcademicDemo__TeacherEmail);
    await auth.getByLabel('Mật khẩu', { exact: true }).fill(process.env.AcademicDemo__TeacherPassword);
    await submit(auth, 'Đăng nhập →', '/auth/demo-login', 204);
    await auth.waitFor({ state: 'hidden' });
    await page.goto(new URL('/#/teacher/bank', base).href);
    const mark = randomUUID().slice(0, 8);
    const directory = process.env.ESTUDY_SMOKE_STUDIO_MEDIA_DIR;
    const prompts = ['Câu chào', 'Câu đọc', 'Câu thay thế'].map(title => `${title} ${mark}`);
    const initialExplanation = 'Good morning là lời chào buổi sáng.';
    const pinnedExplanation = 'Good morning chào người gặp vào buổi sáng.';
    const updatedExplanation = 'Good morning được dùng khi gặp nhau trước buổi trưa.';
    const clearedExplanation = 'Câu này sẽ bỏ phần giải thích.';
    const explanationField = form => form.getByRole('textbox', { name: 'Giải thích đáp án (tùy chọn)', exact: true });
    const bankSearch = page.getByPlaceholder('Tìm theo câu hỏi');
    const bankEntry = prompt => page.locator('.academic-list > details').filter({ hasText: prompt });
    async function editBankQuestion(prompt) {
      await bankSearch.fill(prompt);
      const entry = bankEntry(prompt);
      await entry.locator('summary').click();
      await button(entry, 'Sửa câu hỏi').click();
      return dialog('Sửa câu hỏi');
    }
    const questions = [];
    for (const [index, prompt] of prompts.entries()) {
      await button(page, 'Thêm câu hỏi').click();
      const form = dialog('Thêm câu hỏi');
      await form.getByLabel('Trình độ', { exact: true }).selectOption(['A1', 'A2', 'B1'][index]);
      await form.getByLabel('Câu hỏi', { exact: true }).fill(prompt);
      for (const [index, option] of ['Good morning', 'Good night', 'Goodbye', 'See you soon'].entries()) {
        await form.getByLabel('Lựa chọn ' + 'ABCD'[index], { exact: true }).fill(option);
      }
      await form.getByRole('radio', { name: 'Đáp án đúng A' }).check();
      const explanation = [initialExplanation, '', clearedExplanation][index];
      await explanationField(form).fill(explanation);
      const question = await submit(form, 'Lưu câu hỏi', '/teacher/demo/questions');
      assert.equal(question.level, ['A1', 'A2', 'B1'][index]);
      assert.equal(question.explanation ?? null, explanation || null);
      questions.push(question);
      await form.waitFor({ state: 'hidden' });
    }
    await bankSearch.fill('không có câu hỏi ' + mark);
    await page.getByText('Chưa tìm thấy câu hỏi.', { exact: true }).waitFor();
    const editQuestion = await editBankQuestion(prompts[0]);
    assert.equal(await editQuestion.getByLabel('Trình độ', { exact: true }).inputValue(), 'A1');
    assert.equal(await explanationField(editQuestion).inputValue(), initialExplanation);
    await editQuestion.getByLabel('Lựa chọn D', { exact: true }).fill('See you next time');
    await explanationField(editQuestion).fill(pinnedExplanation);
    const savedQuestion = await submit(editQuestion, 'Lưu câu hỏi', '/questions/' + questions[0].id);
    assert.equal(savedQuestion.explanation, pinnedExplanation);
    await editQuestion.waitFor({ state: 'hidden' });
    const editedEntry = bankEntry(prompts[0]);
    if (!await button(editedEntry, 'Sửa câu hỏi').isVisible()) await editedEntry.locator('summary').click();
    await editedEntry.getByText('See you next time', { exact: true }).waitFor();
    await editedEntry.getByText(pinnedExplanation, { exact: true }).waitFor();
    const clearQuestion = await editBankQuestion(prompts[2]);
    assert.equal(await explanationField(clearQuestion).inputValue(), clearedExplanation);
    await explanationField(clearQuestion).fill('');
    const clearedQuestion = await submit(clearQuestion, 'Lưu câu hỏi', '/questions/' + questions[2].id);
    assert.equal(clearedQuestion.explanation ?? null, null);
    await clearQuestion.waitFor({ state: 'hidden' });
    assert.deepEqual(errors, []);
    console.log('PASS Question Bank creates, searches and edits four-option questions and optional explanations in Chromium');

    await page.goto(new URL('/#/teacher/courses', base).href);
    await button(page, '+ Tạo khóa học').click();
    const draft = dialog('Tạo khóa học');
    const courseTitle = `Studio Browser ${mark}`;
    await draft.getByLabel(/Tên khóa học/).fill(courseTitle);
    assert.equal(await draft.getByLabel(/Học phí|Giá khóa học/).count(), 0);
    for (const label of ['Nghe', 'Nói', 'Từ vựng']) await draft.getByRole('checkbox', { name: label, exact: true }).check();
    assert.ok(await draft.getByRole('checkbox', { name: 'Viết', exact: true }).isDisabled());
    const course = await submit(draft, 'Tạo bản nháp', '/studio/courses');
    await draft.waitFor({ state: 'hidden' });
    await button(page, '+ Thêm bài học').click();
    const newLesson = dialog('Thêm bài học');
    await newLesson.getByLabel(/Tên bài học/).fill('Bài kiểm tra thao tác Quiz');
    await newLesson.getByLabel(/Hướng dẫn/).fill('Đọc và chọn đáp án.');
    const editedCourse = await submit(newLesson, 'Lưu', `/studio/courses/${course.id}/lessons`);
    const lesson = editedCourse.lessons[0];
    await newLesson.waitFor({ state: 'hidden' });
    const lessonCard = page.locator('.teacher-lesson-card').filter({ has: page.getByRole('heading', {
      name: 'Bài 1 · Bài kiểm tra thao tác Quiz', exact: true,
    }) });
    await button(lessonCard, 'Tải video lên').waitFor();
    await button(lessonCard, 'Tải audio lên').waitFor();
    await button(lessonCard, 'Tạo bài tập').click();
    const createQuiz = dialog('Tạo bài tập');
    await createQuiz.getByLabel('Tên bộ trắc nghiệm', { exact: true }).fill('Quiz ban đầu');
    await createQuiz.getByLabel('Số câu chọn tự động', { exact: true }).fill('2');
    await createQuiz.getByLabel('Từ trình độ', { exact: true }).selectOption('A1');
    await createQuiz.getByLabel('Đến trình độ', { exact: true }).selectOption('B1');
    const auto = await submit(createQuiz, 'Thêm tự động', '/teacher/demo/questions/select');
    assert.equal(auto.items.length, 2);
    assert.ok(auto.items.every(item => ['A1', 'A2', 'B1'].includes(item.level)));
    for (const row of auto.items)
      await button(createQuiz.locator('ol > li').filter({ hasText: row.prompt }), 'Bỏ câu hỏi').click();
    await button(createQuiz, 'Tạo nhanh').click();
    const quickPrompt = `Câu tạo nhanh ${mark}`;
    await createQuiz.getByLabel('Câu hỏi', { exact: true }).fill(quickPrompt);
    await createQuiz.getByLabel('Trình độ', { exact: true }).selectOption('A1');
    for (const [index, option] of ['Yes', 'No', 'Maybe', 'Never'].entries()) {
      await createQuiz.getByLabel('Lựa chọn ' + 'ABCD'[index], { exact: true }).fill(option);
    }
    await createQuiz.getByRole('radio', { name: 'Đáp án đúng A' }).check();
    await submit(createQuiz, 'Lưu câu hỏi', '/teacher/demo/questions');
    await button(createQuiz.locator('ol > li').filter({ hasText: quickPrompt }), 'Bỏ câu hỏi').click();
    await createQuiz.getByPlaceholder('Tìm theo câu hỏi').fill(mark);
    for (const prompt of prompts.slice(0, 2)) await button(createQuiz, 'Chọn ' + prompt).click();
    const quizPath = `/teacher/demo/courses/${course.id}/lessons/${lesson.id}/quiz`;
    const created = await submit(createQuiz, 'Lưu trắc nghiệm', quizPath);
    const quizBlock = created.lessons[0].blocks.find(block => block.schemaVersion === 'quiz/1');
    const pinnedId = questions[0].id.replaceAll('-', '');
    assert.equal(quizBlock.exercise.answer.answers.find(key => key.questionId === pinnedId).explanation, pinnedExplanation);
    await createQuiz.waitFor({ state: 'hidden' });
    assert.equal(await button(lessonCard, 'Tạo bài tập').count(), 0);

    await page.goto(new URL('/#/teacher/bank', base).href);
    const updateBank = await editBankQuestion(prompts[0]);
    assert.equal(await explanationField(updateBank).inputValue(), pinnedExplanation);
    await explanationField(updateBank).fill(updatedExplanation);
    const updated = await submit(updateBank, 'Lưu câu hỏi', '/questions/' + questions[0].id);
    assert.equal(updated.explanation, updatedExplanation);
    await updateBank.waitFor({ state: 'hidden' });
    await page.goto(new URL(`/#/teacher/courses/${course.id}`, base).href);
    await button(lessonCard, 'Sửa bài tập').click();
    const editQuiz = dialog('Sửa bài tập');
    assert.equal(await editQuiz.getByLabel('Tên bộ trắc nghiệm', { exact: true }).inputValue(), 'Quiz ban đầu');
    await editQuiz.getByLabel('Tên bộ trắc nghiệm', { exact: true }).fill('Quiz chỉnh sửa');
    const selected = editQuiz.locator('ol > li');
    await button(selected.filter({ hasText: prompts[1] }), 'Bỏ câu hỏi').click();
    await editQuiz.getByPlaceholder('Tìm theo câu hỏi').fill(mark);
    await button(editQuiz, 'Chọn ' + prompts[2]).click();
    await button(selected.filter({ hasText: prompts[2] }), 'Lên').click();
    const saved = await submit(editQuiz, 'Lưu trắc nghiệm', `${quizPath}/${quizBlock.id}`);
    const block = saved.lessons[0].blocks.find(row => row.id === quizBlock.id);
    assert.deepEqual(block.payload.questions.map(question => question.prompt), [prompts[2], prompts[0]]);
    assert.equal(block.exercise.id, quizBlock.exercise.id);
    assert.equal(block.exercise.answer.answers.find(key => key.questionId === pinnedId).explanation, pinnedExplanation);
    await editQuiz.waitFor({ state: 'hidden' });
    await page.reload();
    await button(lessonCard, 'Sửa bài tập').click();
    const reloadedQuestions = dialog('Sửa bài tập').locator('ol > li');
    await reloadedQuestions.nth(1).waitFor();
    assert.deepEqual(await reloadedQuestions.evaluateAll(items => items.map(item => item.firstChild.textContent)), [prompts[2], prompts[0]]);
    assert.deepEqual(errors, []);
    console.log('PASS Studio creates and edits a Quiz in Chromium, retains its identity and reloads question order');

    if (directory) {
      await button(dialog('Sửa bài tập'), 'Đóng ×').click();
      async function attach(action, file, kind) {
        await button(lessonCard, action).click();
        const media = dialog(action);
        await media.locator('input[type=file]').first().setInputFiles(join(directory, file));
        await media.getByLabel('Nguồn học liệu', { exact: true }).fill('EStudy Browser synthetic fixture');
        await media.getByRole('checkbox', { name: /Tôi có quyền/ }).check();
        const response = page.waitForResponse(response => response.request().method() === 'POST' &&
          new URL(response.url()).pathname.startsWith(`/api/v1/studio/courses/${course.id}/lessons/${lesson.id}/media/`));
        await button(media, 'Tải lên và gắn').click();
        const attached = await response;
        assert.equal(attached.status(), 200);
        const updated = (await attached.json()).lessons.find(row => row.id === lesson.id);
        assert.equal(updated.blocks.filter(block => block.payload.mediaKind === kind).length, 1);
        assert.ok(updated.blocks.some(block => block.payload.text === 'Đọc và chọn đáp án.' && !block.payload.hasVideo));
        await media.waitFor({ state: 'hidden' });
        const request = attached.request();
        const replay = await page.request.post(attached.url(), {
          data: request.postDataJSON(),
          headers: { 'X-CSRF-TOKEN': (await request.allHeaders())['x-csrf-token'] },
        });
        assert.equal(replay.status(), 200);
        assert.deepEqual((await replay.json()).lessons.find(row => row.id === lesson.id).blocks.map(block => block.id),
          updated.blocks.map(block => block.id));
      }
      await attach('Tải video lên', 'owned-upload.mp4', 'video');
      await attach('Tải audio lên', 'owned-upload.mp3', 'audio');
      await button(page, 'Xem trước').click();
      const preview = page.getByRole('region', { name: 'Preview bản nháp' });
      for (const player of [preview.locator('video'), preview.getByLabel('Âm thanh bản nháp')]) {
        await play(player);
      }
      assert.equal(await preview.locator('track').count(), 0);
      assert.deepEqual(errors, []);
      console.log('PASS Studio directly uploads and plays MP4 and MP3 in draft preview without companion files');

      if (process.env.ESTUDY_SMOKE_STUDIO_E2E === '1') {
        await button(dialog('Xem trước bài học'), 'Đóng ×').click();
        await submit(page, 'Gửi duyệt', `/studio/courses/${course.id}/submit`);
        await signIn('Admin', '/review');
        const pending = page.getByRole('row').filter({ hasText: courseTitle });
        const adminAccount = await (await page.request.get(new URL('/api/v1/auth/demo-account', base).href)).json();
        await page.getByLabel('Tìm khóa hoặc giảng viên').fill(courseTitle);
        await page.getByLabel('Trạng thái hàng chờ').selectOption('InReview');
        await button(pending, 'Xem hồ sơ').click();
        const review = dialog(courseTitle);
        await review.locator('summary').filter({ hasText: 'Bài kiểm tra thao tác Quiz' }).click();
        await play(review.locator('video'));
        await play(review.getByLabel('Âm thanh chờ duyệt'));
        const reviewNote = `Góp ý kiểm thử ${mark}`;
        await button(review, 'Yêu cầu sửa').click();
        await review.getByLabel('Góp ý gửi giảng viên').fill(reviewNote);
        await submit(review, 'Gửi yêu cầu sửa', `/admin/courses/${course.id}/return`);
        await page.getByText('Đã gửi yêu cầu sửa cho giảng viên.', { exact: true }).waitFor();
        await signIn('Teacher', `/teacher/courses/${course.id}`);
        await page.getByText(reviewNote).waitFor();
        await submit(page, 'Gửi duyệt', `/studio/courses/${course.id}/submit`);
        await signIn('Admin', '/review');
        await page.getByLabel('Tìm khóa hoặc giảng viên').fill(courseTitle);
        await page.getByLabel('Trạng thái hàng chờ').selectOption('InReview');
        await button(pending, 'Phân công người duyệt').click();
        const assign = dialog('Phân công người duyệt');
        await assign.getByLabel('Người duyệt').selectOption(adminAccount.id);
        await assign.getByLabel('Lý do phân công').fill('Phân công thử trong kịch bản Chromium.');
        await submit(assign, 'Lưu phân công', `/admin/courses/${course.id}/review-assignment`);
        await assign.waitFor({ state: 'hidden' });
        await pending.getByText(adminAccount.name, { exact: true }).waitFor();
        await button(pending, 'Xem hồ sơ').click();
        await submit(review, 'Duyệt khóa học', `/admin/courses/${course.id}/approve`);
        await review.waitFor({ state: 'hidden' });
        await page.getByText('Đã duyệt khóa học.', { exact: true }).waitFor();
        await page.getByLabel('Trạng thái hàng chờ').selectOption('Approved');
        await button(pending, 'Xem hồ sơ').click();
        await submit(review, 'Xuất bản khóa học', `/admin/courses/${course.id}/publish`);
        await page.getByText('Đã xuất bản khóa học.', { exact: true }).waitFor();
        console.log('PASS Admin plays both media files, requests changes, and publishes after Teacher reads feedback and resubmits');

        await page.context().clearCookies();
        await page.goto(new URL(`/#/khoa-hoc/${course.id}`, base).href);
        await page.getByRole('heading', { name: courseTitle }).waitFor();
        assert.equal(await page.getByRole('button', { name: 'Mở bài học →' }).count(), 0);
        await signIn('Learner', `/khoa-hoc/${course.id}`);
        const firstLearner = await (await page.request.get(new URL('/api/v1/auth/demo-account', base).href)).json();
        const totalCounts = page.locator('.teacher-course-totals').getByText('1 bài test · 1 video · 1 audio', { exact: true });
        const lessonCounts = page.locator('.teacher-lesson-outline').getByText('1 bài test · 1 video · 1 audio', { exact: true });
        await totalCounts.waitFor();
        await lessonCounts.waitFor();
        assert.match(await page.locator('.teacher-course-totals').innerText(), /1 bài học/);
        await submit(page, 'Ghi danh →', '/enrollments');
        await page.getByRole('link', { name: 'Bài 1 · Bài kiểm tra thao tác Quiz' }).click();
        await page.locator('.teacher-lesson-selected-counts').getByText('1 bài test · 1 video · 1 audio', { exact: true }).waitFor();
        console.log('PASS Learner sees course and lesson totals for Quiz, MP4 and MP3');
        const session = await submit(page, 'Mở bài học →', '/sessions');
        assert.ok(!JSON.stringify(session).includes(pinnedExplanation));
        await play(page.locator('video'));
        await play(page.locator('audio[aria-label="Âm thanh học tập"]'));
        assert.equal(await page.getByText(pinnedExplanation, { exact: true }).count(), 0);
        const correct = page.getByRole('radio', { name: 'A. Good morning', exact: true });
        await correct.nth(0).check();
        await page.getByRole('radio', { name: 'B. Good night', exact: true }).nth(1).check();
        const partial = await submit(page, 'Nộp bài', `/sessions/${session.id}/answers`);
        assert.equal(partial.earnedPoints, 1);
        assert.deepEqual(partial.quizReview.map(row => row.explanation ?? null), [null, pinnedExplanation]);
        const wrongReview = page.locator('form [role="status"]').filter({ hasText: '1/2 câu đúng' });
        await wrongReview.getByText('Đáp án · Good morning', { exact: true }).last().waitFor();
        await wrongReview.getByText(pinnedExplanation, { exact: true }).waitFor();
        await page.reload();
        await wrongReview.getByText(pinnedExplanation, { exact: true }).waitFor();

        await button(page, 'Làm lại trắc nghiệm').click();
        await correct.nth(0).check();
        await correct.nth(1).check();
        await submit(page, 'Nộp bài', `/sessions/${session.id}/answers`);
        await page.getByText('2/2 câu đúng · 2/2 điểm (100%)', { exact: true }).waitFor();
        await page.getByText('Đáp án · Good morning', { exact: true }).first().waitFor();
        await submit(page, 'Hoàn thành bài học', `/sessions/${session.id}/complete`);
        await page.getByRole('heading', { name: 'Đã hoàn thành bài học' }).waitFor();
        await page.reload();
        const result = page.getByRole('region', { name: 'Kết quả hoàn thành' });
        await result.getByText('Kết quả từng câu', { exact: true }).click();
        await result.locator('details[open]').getByText(pinnedExplanation, { exact: true }).waitFor();
        console.log('PASS Learner sees the pinned explanation only after grading and can reopen it after reload');

        const discussion = page.getByRole('region', { name: 'Thảo luận bài học' });
        const discussionPath = `/lesson-discussions/${course.id}/${lesson.id}`;
        const comment = `Học viên Chromium ${mark} <b>Xin chào</b>`;
        const reply = `Teacher Chromium ${mark}`;
        const reason = `Báo cáo Chromium ${mark}`;
        await button(discussion, 'Viết bình luận').click();
        const commentInput = discussion.getByLabel('Nội dung bình luận');
        await commentInput.fill('   ');
        await discussion.getByText('Nhập nội dung trước khi gửi.', { exact: true }).waitFor();
        assert.equal(await button(discussion, 'Gửi').isEnabled(), false);
        await commentInput.fill(comment);
        await submit(discussion, 'Gửi', discussionPath, 204);
        await discussion.getByText(comment, { exact: true }).waitFor();
        assert.equal(await discussion.locator('.academic-comment-text b').count(), 0);

        await signIn('Learner', `/khoa-hoc/${course.id}`, 'Ha');
        await submit(page, 'Ghi danh →', '/enrollments');
        await page.getByRole('link', { name: 'Bài 1 · Bài kiểm tra thao tác Quiz' }).click();
        const otherThread = discussion.locator('article.academic-comment').filter({ hasText: comment });
        await button(otherThread, 'Trả lời').click();
        const learnerReply = `Bạn học Chromium ${mark}`;
        await discussion.getByLabel('Nội dung trả lời').fill(learnerReply);
        await submit(discussion, 'Gửi', discussionPath, 204);
        await discussion.getByText(learnerReply, { exact: true }).waitFor();

        await signIn('Teacher', `/teacher/discussion/${course.id}/${lesson.id}`);
        const thread = discussion.locator('article.academic-comment').filter({ hasText: comment });
        await button(thread, 'Trả lời').click();
        await discussion.getByLabel('Nội dung trả lời').fill(reply);
        await submit(discussion, 'Gửi', discussionPath, 204);
        await discussion.getByText(reply, { exact: true }).waitFor();

        await page.goto(new URL('/#/teacher/assignments', base).href);
        await page.waitForURL('**/#/teacher/overview');
        assert.equal(await page.getByRole('link', { name: 'Giao bài', exact: true }).count(), 0);
        await page.goto(new URL('/#/teacher/students', base).href);
        await page.getByPlaceholder('Tìm kiếm…').fill(firstLearner.name);
        const grouped = page.getByRole('row').filter({ hasText: firstLearner.name });
        await grouped.locator('summary').waitFor();
        assert.equal(await grouped.count(), 1);
        assert.ok(Number.parseInt(await grouped.locator('summary').innerText(), 10) >= 2);
        const rosterTotal = page.getByText(/\d+ học viên · \d+ lượt ghi danh/);
        const totalBeforeFilter = await rosterTotal.innerText();
        await page.getByLabel('Khóa học', { exact: true }).selectOption(course.id);
        assert.equal(await rosterTotal.innerText(), totalBeforeFilter);
        const roster = page.getByRole('row').filter({ hasText: firstLearner.name });
        await roster.locator('summary').click();
        await roster.getByText('1/1 bài · Hoàn thành', { exact: true }).waitFor();
        await roster.getByText('Điểm Quiz cao nhất 100%', { exact: true }).waitFor();
        assert.equal(await roster.count(), 1);
        await page.goto(new URL('/#/teacher/reports', base).href);
        await page.getByLabel('Trạng thái khóa').selectOption('Published');
        await page.getByLabel('Phiên bản khóa').selectOption(course.id);
        const report = page.waitForResponse(response => new URL(response.url()).pathname.endsWith('/teacher/demo/report') &&
          new URL(response.url()).searchParams.get('courseVersionId') === course.id);
        await button(page, 'Áp dụng').click();
        const teacherReport = await (await report).json();
        assert.equal('assignments' in teacherReport, false);
        assert.ok(teacherReport.rows.some(row => row.completed === 1 && row.quizAttempts === 2 && row.averageQuiz === 75));
        assert.deepEqual(teacherReport.courseRows.map(row => [row.id, row.completed, row.enrollments]), [[course.id, 1, 2]]);
        await page.getByRole('heading', { name: 'Tiến độ theo bài học', exact: true }).waitFor();
        assert.equal(await page.getByRole('heading', { name: 'Kết quả theo nội dung được giao', exact: true }).count(), 0);

        await signIn('Learner', `/khoa-hoc/${course.id}/${lesson.id}`);
        await page.getByText(/1\/1 bài hoàn thành.*Hoàn thành khóa ngày/).waitFor();
        const teacherReply = discussion.locator('.academic-comment-replies article').filter({ hasText: reply });
        await button(teacherReply, 'Báo cáo').click();
        await discussion.getByLabel('Lý do báo cáo').fill(reason);
        const reportPosted = page.waitForResponse(response => response.request().method() === 'POST' &&
          new URL(response.url()).pathname.endsWith('/report'));
        await button(discussion, 'Gửi').click();
        assert.equal((await reportPosted).status(), 204);

        await signIn('Admin', '/discussion-reports');
        const reportRow = page.locator('article.academic-comment').filter({ hasText: reason });
        await button(reportRow, 'Phân công').click();
        await reportRow.getByLabel('Người xử lý').selectOption(adminAccount.id);
        await reportRow.getByLabel('Lý do phân công').fill('Xem báo cáo từ người học.');
        await submit(reportRow, 'Lưu', '/workflow', 204);
        await button(reportRow, 'Ghi nhận điều tra').click();
        await reportRow.getByLabel('Nội dung điều tra').fill('Đã đọc bình luận trong bài liên quan.');
        await submit(reportRow, 'Lưu', '/workflow', 204);
        await page.getByLabel('Trạng thái báo cáo').selectOption('Investigating');
        await page.getByLabel('Phạm vi báo cáo').selectOption('Mine');
        await reportRow.getByText('Ghi nhận điều tra · Đã đọc bình luận trong bài liên quan.', { exact: true }).waitFor();
        await button(reportRow, 'Ẩn bình luận').click();
        await reportRow.getByLabel('Lý do ẩn bình luận').fill('Xử lý báo cáo thử theo kịch bản browser.');
        const decision = page.waitForResponse(response => response.request().method() === 'POST' &&
          new URL(response.url()).pathname.includes('/admin/demo/discussion-reports/'));
        await button(reportRow, 'Lưu quyết định').click();
        assert.equal((await decision).status(), 204);
        await reportRow.waitFor({ state: 'hidden' });
        await page.getByLabel('Trạng thái báo cáo').selectOption('Resolved');
        await reportRow.getByText('Đã ẩn bình luận · Xử lý báo cáo thử theo kịch bản browser.', { exact: true }).waitFor();
        await page.goto(new URL('/admin#/audit', base).href);
        await page.getByLabel('Mã đối tượng').fill(course.id);
        await button(page, 'Lọc nhật ký').click();
        await page.locator('summary').filter({ hasText: /publish/i }).first().waitFor();
        for (const tab of ['courses', 'enrollments']) {
          await page.goto(new URL('/admin#/' + tab, base).href);
          const records = await page.request.get(new URL('/api/v1/admin/demo/' + tab + '?q=' + course.id, base).href);
          assert.equal(records.status(), 200);
          const [first] = (await records.json()).items;
          const recordedAt = tab === 'courses' ? first.recordedAt : first.enrolledAt;
          const today = new Date(Date.parse(recordedAt) + 7 * 3600 * 1000).toISOString().slice(0, 10);
          await page.getByLabel('Tìm theo tên hoặc mã').fill(course.id);
          await page.getByLabel('Từ ngày (UTC+7)').fill(today);
          await page.getByLabel('Đến ngày (UTC+7)').fill(today);
          await page.getByLabel('Trạng thái', { exact: true }).selectOption(tab === 'courses' ? 'Published' : 'Active');
          if (tab === 'enrollments') await page.getByLabel('Nguồn ghi danh').selectOption('SelfEnrollment');
          await button(page, 'Áp dụng').click();
          const rows = page.getByRole('row').filter({ hasText: course.title });
          await rows.first().waitFor();
          assert.equal(await rows.count(), tab === 'courses' ? 1 : 2);
        }
        await page.goto(new URL('/admin#/users', base).href);
        await page.getByPlaceholder('Tìm kiếm…').fill(process.env.AcademicDemo__StudentEmail);
        await page.getByRole('row').filter({ hasText: process.env.AcademicDemo__StudentEmail }).getByText('Hoạt động', { exact: true }).waitFor();
        assert.deepEqual(errors, []);
        console.log('PASS one browser course across four roles, assigned review, Quiz, Teacher roster and reports, and moderation through investigation, resolution and audit');
      }
    }
  } finally { await browser.close(); }
}

main().catch(error => { console.error(error); process.exitCode = 1; });
