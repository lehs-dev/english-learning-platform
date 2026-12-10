const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');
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

    await page.goto(new URL('/#/khoa-hoc', base).href);
    await button(page, 'Đăng nhập').click();
    const auth = page.getByRole('dialog');
    await auth.getByLabel('Email hoặc tên đăng nhập giảng viên', { exact: true }).fill(process.env.AcademicDemo__TeacherEmail);
    await auth.getByLabel('Mật khẩu', { exact: true }).fill(process.env.AcademicDemo__TeacherPassword);
    await submit(auth, 'Đăng nhập →', '/auth/demo-login', 204);
    await auth.waitFor({ state: 'hidden' });
    await page.goto(new URL('/#/teacher/bank', base).href);
    const mark = randomUUID().slice(0, 8);
    const prompts = ['Câu chào', 'Câu đọc', 'Câu thay thế'].map(title => `${title} ${mark}`);
    const questions = [];
    for (const prompt of prompts) {
      await button(page, 'Thêm câu hỏi').click();
      const form = dialog('Thêm câu hỏi');
      await form.getByLabel('Câu hỏi', { exact: true }).fill(prompt);
      await form.getByLabel('Chủ đề', { exact: true }).fill(mark);
      await form.getByLabel('Đoạn đọc', { exact: true }).fill('Read the short question.');
      await form.getByLabel('Lựa chọn 1', { exact: true }).fill('Good morning');
      await form.getByLabel('Lựa chọn 2', { exact: true }).fill('Good night');
      await form.getByLabel('Lời giải', { exact: true }).fill('Đáp án cho buổi sáng.');
      questions.push(await submit(form, 'Lưu câu hỏi', '/teacher/demo/questions'));
      await form.waitFor({ state: 'hidden' });
    }
    await page.getByPlaceholder('Tìm theo câu hỏi').fill(prompts[0]);
    const bankEntry = page.locator('details').filter({ hasText: prompts[0] });
    await bankEntry.locator('summary').click();
    await bankEntry.getByText('Read the short question.', { exact: true }).waitFor();
    await button(bankEntry, 'Sửa câu hỏi').click();
    const editQuestion = dialog('Sửa câu hỏi');
    await editQuestion.getByLabel(/^Đoạn đọc/).fill('Read the updated passage.');
    await submit(editQuestion, 'Lưu câu hỏi', '/questions/' + questions[0].id);
    await editQuestion.waitFor({ state: 'hidden' });
    const original = bankEntry.first();
    if (!await button(original, 'Nhân bản').isVisible()) await original.locator('summary').click();
    await original.getByText('Read the updated passage.', { exact: true }).waitFor();
    const copy = await submit(original, 'Nhân bản', '/clone');
    await bankEntry.nth(1).locator('summary').waitFor();
    const clone = bankEntry.first();
    if (!await button(clone, 'Lưu trữ').isVisible()) await clone.locator('summary').click();
    await submit(clone, 'Lưu trữ', `/${copy.id}/archive`, 204);
    await page.getByRole('checkbox', { name: 'Đã lưu trữ', exact: true }).check();
    await bankEntry.first().locator('summary').waitFor();
    assert.deepEqual(errors, []);
    console.log('PASS Question Bank create, search, passage edit, duplicate and archive in Chromium');

    await page.goto(new URL('/#/teacher/courses', base).href);
    await button(page, '+ Tạo khóa học').click();
    const draft = dialog('Tạo khóa học');
    const courseTitle = `Studio Browser ${mark}`;
    await draft.getByLabel(/Tên khóa học/).fill(courseTitle);
    const course = await submit(draft, 'Lưu', '/studio/courses');
    await draft.waitFor({ state: 'hidden' });
    await button(page, '+ Thêm bài học').click();
    const newLesson = dialog('Thêm bài học');
    await newLesson.getByLabel(/Tên bài học/).fill('Bài kiểm tra thao tác Quiz');
    await newLesson.getByLabel(/Hướng dẫn/).fill('Đọc và chọn đáp án.');
    const editedCourse = await submit(newLesson, 'Lưu', `/studio/courses/${course.id}/lessons`);
    const lesson = editedCourse.lessons[0];
    await newLesson.waitFor({ state: 'hidden' });
    await page.getByText('Bài 1 · Bài kiểm tra thao tác Quiz', { exact: true }).click();
    await button(page, '+ Quiz').click();
    const createQuiz = dialog('Tạo Quiz');
    await createQuiz.getByLabel('Tên Quiz', { exact: true }).fill('Quiz ban đầu');
    await createQuiz.getByPlaceholder('Tìm theo câu hỏi').fill(mark);
    for (const prompt of prompts.slice(0, 2)) await button(createQuiz, 'Chọn ' + prompt).click();
    const quizPath = `/teacher/demo/courses/${course.id}/lessons/${lesson.id}/quiz`;
    const created = await submit(createQuiz, 'Lưu Quiz vào bài học', quizPath);
    const quizBlock = created.lessons[0].blocks.find(block => block.schemaVersion === 'quiz/1');
    await createQuiz.waitFor({ state: 'hidden' });
    await button(page, 'Sửa Quiz').click();
    const editQuiz = dialog('Sửa Quiz');
    assert.equal(await editQuiz.getByLabel('Tên Quiz', { exact: true }).inputValue(), 'Quiz ban đầu');
    await editQuiz.getByLabel('Tên Quiz', { exact: true }).fill('Quiz chỉnh sửa');
    const selected = editQuiz.locator('ol > li');
    await button(selected.filter({ hasText: prompts[1] }), 'Bỏ câu hỏi').click();
    await editQuiz.getByPlaceholder('Tìm theo câu hỏi').fill(mark);
    await button(editQuiz, 'Chọn ' + prompts[2]).click();
    await button(selected.filter({ hasText: prompts[2] }), 'Lên').click();
    const saved = await submit(editQuiz, 'Lưu Quiz vào bài học', `${quizPath}/${quizBlock.id}`);
    const block = saved.lessons[0].blocks.find(row => row.id === quizBlock.id);
    assert.deepEqual(block.payload.questions.map(question => question.prompt), [prompts[2], prompts[0]]);
    assert.equal(block.exercise.id, quizBlock.exercise.id);
    await editQuiz.waitFor({ state: 'hidden' });
    await page.reload();
    await page.getByText('Bài 1 · Bài kiểm tra thao tác Quiz', { exact: true }).click();
    await button(page, 'Sửa Quiz').click();
    const reloadedQuestions = dialog('Sửa Quiz').locator('ol > li');
    await reloadedQuestions.nth(1).waitFor();
    assert.deepEqual(await reloadedQuestions.evaluateAll(items => items.map(item => item.firstChild.textContent)), [prompts[2], prompts[0]]);
    assert.deepEqual(errors, []);
    console.log('PASS Studio creates and edits a Quiz in Chromium, retains its identity and reloads question order');
  } finally { await browser.close(); }
}

main().catch(error => { console.error(error); process.exitCode = 1; });
