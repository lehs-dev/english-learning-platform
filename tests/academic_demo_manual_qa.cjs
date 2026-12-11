const assert = require('node:assert/strict');
const { randomUUID } = require('node:crypto');
const { chromium } = require('playwright');

const base = new URL(process.env.ESTUDY_SMOKE_URL || 'http://localhost:5173');
assert.ok(['localhost', '127.0.0.1'].includes(base.hostname));
const address = path => new URL(path, base).href;

async function send(page, path, data, status = 200) {
  const csrf = await page.request.get(address('/api/v1/auth/csrf'));
  const response = await page.request.post(address('/api/v1' + path), {
    data, headers: {'X-CSRF-TOKEN': (await csrf.json()).token},
  });
  assert.equal(response.status(), status, path + ' ' + await response.text());
  return status === 204 ? null : response.json();
}
async function read(page, path) {
  const response = await page.request.get(address('/api/v1' + path));
  assert.equal(response.status(), 200, path);
  return response.json();
}

async function guest(page) {
  const answers = ['I like the blue sky.', 'She is my friend.', 'They are at school.', 'This is an apple.', 'We learn English every day.'];
  await page.goto(address('/#/landing'));
  const trial = page.locator('#try-demo');
  const input = trial.getByRole('textbox');
  await input.fill('I like the red sky very much.');
  await input.press('Enter');
  await trial.getByText('Chưa đúng. Sửa câu hoặc chuyển tiếp.').waitFor();
  const diff = trial.getByLabel('Đối chiếu câu trả lời');
  for (const kind of ['Đúng', 'Sai', 'Thiếu', 'Thừa']) await diff.getByText(new RegExp('^' + kind)).first().waitFor();
  await trial.getByRole('button', {name: /Gợi ý/}).click();
  await trial.getByText('Gợi ý · 5 từ, bắt đầu bằng “I…”', {exact: true}).waitFor();
  assert.equal(await trial.getByText(answers[0], {exact: true}).count(), 0);
  for (const answer of answers) {
    await input.fill(answer);
    await input.press('Enter');
    await trial.getByText(/Chính xác!/).waitFor();
    if (answer === answers[0]) await trial.getByRole('button', {name: /Câu tiếp/}).click();
    else await input.press('Enter');
  }
  await trial.getByRole('heading', {name: 'Tổng kết bài học thử'}).waitFor();
  await trial.getByText('5 đúng · 0 sai · 0 bỏ qua').waitFor();
  await trial.getByRole('button', {name: 'Chơi lại'}).click();
  await input.fill('wrong');
  await input.press('Enter');
  await trial.getByRole('button', {name: 'Chuyển tiếp (câu sai)'}).click();
  for (let skipped = 0; skipped < 4; skipped++) await trial.getByRole('button', {name: 'Bỏ qua'}).click();
  await trial.getByText('0 đúng · 1 sai · 4 bỏ qua').waitFor();
  await trial.getByRole('button', {name: /Đăng ký học tiếp/}).click();
  await page.getByRole('heading', {name: 'Tạo tài khoản'}).waitFor();
  await page.getByRole('button', {name: 'Đóng', exact: true}).click();
  await page.getByRole('button', {name: 'Đăng nhập', exact: true}).first().click();
  const dialog = page.getByRole('dialog');
  let loginRequests = 0;
  page.on('request', request => {
    if (request.method() === 'POST' && request.url().endsWith('/auth/demo-login')) loginRequests++;
  });
  await dialog.getByRole('button', {name: 'Đăng ký', exact: true}).click();
  await dialog.getByRole('heading', {name: 'Tạo tài khoản'}).waitFor();
  assert.equal(loginRequests, 0);
  await dialog.getByLabel('Xác nhận mật khẩu', {exact: true}).scrollIntoViewIfNeeded();
  await dialog.getByRole('button', {name: 'Đóng', exact: true}).click();
  assert.equal((await page.request.get(address('/api/v1/auth/demo-account'))).status(), 204);
  await page.goto(address('/#/khoa-hoc'));
  await page.getByLabel('Kỹ năng').selectOption('listening');
  await page.getByText('1 kết quả', {exact: true}).waitFor();
  await page.getByText('Giao tiếp tiếng Anh hằng ngày', {exact: true}).waitFor();
  await page.getByRole('button', {name: 'Xóa bộ lọc'}).click();
  assert.equal(await page.getByLabel('Kỹ năng').inputValue(), '');
  console.log('PASS Guest finite trial, hint after error, final skip, CTA, login-to-register and catalog filter');
}

async function createLearner(page) {
  const email = `qa-round1-ui-${randomUUID().slice(0, 10)}@estudy.test`;
  const name = 'Học viên QA trình duyệt';
  const password = randomUUID() + 'Aa1!';
  await send(page, '/auth/demo-register', {email, name, password, confirmPassword: password}, 204);
  await send(page, '/auth/demo-login', {email, password, rememberMe: true, portal: 'web'}, 204);
  await send(page, '/demo/profile', {name, level: 'A1', targetLevel: 'B1', goal: 'Giao tiếp', minutes: 15,
    accent: 'Anh-Anh', certificate: 'Chưa rõ / Chỉ muốn học', privacy: false}, 204);
  const accountId = (await read(page, '/auth/demo-account')).id;
  await page.reload();
  return accountId;
}

async function audioAndMicrophone(page) {
  await page.goto(address('/#/phat-am/i-long'));
  await page.getByRole('heading', {name:/Luyện âm/, level:1}).waitFor();
  const realVoices = await page.evaluate(() => window.speechSynthesis?.getVoices().map(v => v.lang) ?? []);
  console.log('Headless Chromium system voice languages:', JSON.stringify(realVoices));
  const example = page.getByRole('button', {name: '🔊 Nghe', exact: true}).first();
  await page.evaluate(() => {
    const synthesis = new EventTarget();
    window.mockTts = { voices: [], calls: [], fail: false, synthesis };
    synthesis.getVoices = () => window.mockTts.voices;
    synthesis.cancel = () => {};
    synthesis.speak = utterance => {
      window.mockTts.calls.push(utterance.voice.lang);
      if (window.mockTts.fail) utterance.onerror({error: 'audio-hardware'});
      else utterance.onend();
    };
    Object.defineProperty(window, 'speechSynthesis', {value: synthesis, configurable: true});
    Object.defineProperty(window, 'SpeechSynthesisUtterance', {value: class {}, configurable: true});
  });
  await example.click();
  assert.equal(await page.evaluate(() => window.mockTts.calls.length), 0);
  await page.evaluate(() => {
    window.mockTts.voices = [{lang: 'en-US', name: 'Test US'}, {lang: 'en-GB', name: 'Test UK'}];
    window.mockTts.synthesis.dispatchEvent(new Event('voiceschanged'));
  });
  await page.waitForFunction(() => window.mockTts.calls.length === 1);
  await page.evaluate(() => { window.mockTts.voices = [{lang: 'en-US', name: 'Test US'}]; });
  await example.click();
  await page.waitForFunction(() => window.mockTts.calls.length === 2);
  assert.deepEqual(await page.evaluate(() => window.mockTts.calls), ['en-GB', 'en-US']);
  await page.evaluate(() => { window.mockTts.voices = []; });
  const clip = page.waitForResponse(response => response.url().endsWith('/media/speech/18.wav'));
  await example.click();
  assert.ok((await clip).ok());
  assert.equal(await page.getByText(/Đã phát|Đang phát|Đang đợi giọng/).count(), 0);

  await page.getByRole('button', {name: 'Phân biệt từ', exact: true}).click();
  const start = page.getByRole('button', {name: /Bắt đầu luyện/});
  await start.waitFor();
  assert.ok(await start.isDisabled());
  await page.getByRole('button', {name: '🔊 Nghe mẫu', exact: true}).click();
  await page.waitForFunction(() => ![...document.querySelectorAll('button')].find(button => button.textContent.includes('Bắt đầu luyện'))?.disabled);
  await start.click();
  await page.getByRole('heading', {name: 'Câu 1/6'}).waitFor();
  assert.ok(await page.locator('.study-choices').isVisible());
  await page.getByRole('button', {name: 'Câu 2', exact: true}).click();
  await page.getByText('Hãy nghe mẫu trước khi trả lời.').waitFor();
  assert.equal(await page.locator('.study-choices').count(), 0);

  await page.goto(address('/#/phat-am/v'));
  await page.evaluate(() => {
    const synthesis = new EventTarget();
    synthesis.cancel = () => {};
    synthesis.getVoices = () => [{lang: 'en-GB'}];
    synthesis.speak = utterance => utterance.onerror({error: 'audio-hardware'});
    Object.defineProperty(window, 'speechSynthesis', {value: synthesis, configurable: true});
    Object.defineProperty(window, 'SpeechSynthesisUtterance', {value: class {}, configurable: true});
  });
  const freshExample = page.getByRole('button', {name: '🔊 Nghe', exact: true}).first();
  const synthesized = page.waitForResponse(response => response.url().endsWith('/demo/speech'));
  await freshExample.click();
  const audio = await synthesized;
  assert.ok(audio.ok());
  assert.equal((await audio.body()).subarray(0, 4).toString(), 'RIFF');
  await page.evaluate(() => { window.speechSynthesis.getVoices = () => []; });
  await page.route('**/api/v1/demo/speech', route => route.fulfill({status: 503}));
  await freshExample.click();
  await page.getByText('Chưa phát được mẫu âm thanh. Hãy thử lại.', {exact:true}).first().waitFor();
  await page.unroute('**/api/v1/demo/speech');

  await page.getByRole('button', {name: 'Nghe & nhại', exact: true}).click();
  await page.getByRole('button', {name: /Bắt đầu luyện|Tiếp tục phiên đang học/ }).click();
  const recorder = page.locator('.study-record');
  await recorder.waitFor();
  await page.clock.install();
  await page.evaluate(() => {
    window.pendingMic = [];
    window.testMic = async () => {
      const audio = new AudioContext();
      const source = audio.createOscillator();
      const out = audio.createMediaStreamDestination();
      source.connect(out);
      source.start();
      await audio.resume();
      return {audio, source, stream: out.stream};
    };
    navigator.mediaDevices.getUserMedia = () => new Promise(resolve => window.pendingMic.push(resolve));
  });
  await recorder.getByRole('button', {name: /Thu âm/}).click();
  await recorder.getByText(/Đang chờ bạn cấp quyền/).waitFor();
  await page.clock.fastForward(10100);
  await recorder.getByRole('alert').getByText(/chưa được quyết định/).waitFor();
  await page.evaluate(async () => {
    window.lateMic = await window.testMic();
    window.pendingMic.shift()(window.lateMic.stream);
  });
  await page.waitForFunction(() => window.lateMic.stream.getTracks().every(track => track.readyState === 'ended'));
  await page.evaluate(() => { window.lateMic.source.stop(); return window.lateMic.audio.close(); });
  await recorder.getByRole('button', {name: /Thử thu âm lại/}).click();
  await recorder.getByRole('button', {name: 'Hủy chờ quyền'}).click();
  await recorder.getByText('Đã hủy chờ quyền micro.').waitFor();
  await page.evaluate(() => {
    navigator.mediaDevices.getUserMedia = async () => { throw new DOMException('denied', 'NotAllowedError'); };
  });
  await recorder.getByRole('button', {name: /Thu âm/}).click();
  await recorder.getByText(/Không có quyền micro/).waitFor();
  await page.evaluate(() => {
    window.testRecordings = [];
    navigator.mediaDevices.getUserMedia = async () => {
      const capture = await window.testMic();
      window.testRecordings.push(capture);
      return capture.stream;
    };
  });
  await page.evaluate(() => {
    window.RealRecorder = window.MediaRecorder;
    window.MediaRecorder = class {
      start() {
        this.state = 'recording';
        queueMicrotask(() => this.onerror({error: new DOMException('', 'NotSupportedError')}));
      }
      stop() { this.state = 'inactive'; }
    };
  });
  await recorder.getByRole('button', {name: /Thử thu âm lại/}).click();
  await recorder.getByText(/không hỗ trợ định dạng ghi âm/).waitFor();
  await page.evaluate(() => { window.MediaRecorder = window.RealRecorder; });
  for (let i = 0; i < 2; i++) {
    await recorder.getByRole('button', {name: i ? /Thu lại/ : /Thử thu âm lại/}).click();
    await recorder.getByText(/Đang ghi âm/).waitFor();
    await page.waitForTimeout(300);
    await recorder.getByRole('button', {name: 'Dừng', exact: true}).click();
    await recorder.locator('audio[src^="blob:"]').waitFor();
  }
  await recorder.getByRole('button', {name: /Thu lại/ }).click();
  await recorder.getByText(/Đang ghi âm/).waitFor();
  await page.getByRole('button', {name: 'Câu 2', exact: true}).click();
  await page.getByRole('heading', {name: 'Câu 2/3'}).waitFor();
  assert.equal(await recorder.locator('audio[src^="blob:"]').count(), 0);
  await page.evaluate(() => {
    navigator.mediaDevices.getUserMedia = () => new Promise(resolve => window.pendingMic.push(resolve));
  });
  await recorder.getByRole('button', {name: /Thu âm/}).click();
  await page.getByRole('button', {name: 'Câu 3', exact: true}).click();
  await page.getByRole('heading', {name: 'Câu 3/3'}).waitFor();
  await page.evaluate(async () => {
    const capture = await window.testMic();
    window.pendingMic.pop()(capture.stream);
    window.testRecordings.push(capture);
  });
  await page.waitForFunction(() => window.testRecordings.every(recording =>
    recording.stream.getTracks().every(track => track.readyState === 'ended')));
  await page.evaluate(async () => {
    for (const capture of window.testRecordings) {
      capture.source.stop();
      await capture.audio.close();
    }
  });
  console.log('PASS delayed/preferred and alternate TTS, real WAV fallback, speech failure, listen gate and simulated mic retry/cleanup');
}

async function grammarRetry(page) {
  await page.goto(address('/#/ngu-phap/a1-to-be'));
  await page.getByRole('button', {name:'Điền từ', exact:true}).click();
  await page.getByRole('button', {name:/Bắt đầu luyện/}).click();
  const runner = page.locator('.study-runner');
  for (let index = 0; index < 3; index++) {
    await runner.getByRole('heading', {name:`Câu ${index + 1}/3`, exact:true}).waitFor();
    await runner.getByRole('button', {name:'Bỏ qua', exact:true}).click();
    await runner.getByRole('button', {name:'Tiếp tục →', exact:true}).click();
  }
  await page.getByRole('heading', {name:'Lịch sử luyện tập'}).waitFor();
  await page.getByRole('button', {name:'Ôn 3 câu chưa đạt điểm', exact:true}).click();
  await runner.getByLabel('Đáp án của bạn').fill('draft retry');
  await runner.getByRole('button', {name:'← Tạm dừng', exact:true}).click();
  await page.getByRole('button', {name:'Trắc nghiệm', exact:true}).click();
  await page.getByRole('button', {name:'Điền từ', exact:true}).click();
  await page.reload();
  await page.getByRole('button', {name:'Tiếp tục ôn câu sai', exact:true}).click();
  assert.equal(await runner.getByLabel('Đáp án của bạn').inputValue(), 'draft retry');
  console.log('PASS grammar result history remains visible and retry draft resumes after mode change and reload');
}

async function removalAndDraft(page, accountId) {
  const catalog = await read(page, '/catalog?q=' + encodeURIComponent('Ngữ pháp A1 nền tảng'));
  const course = await read(page, '/catalog/' + catalog.items[0].id);
  const lessonId = course.lessons[0].id;
  const enrollment = await send(page, '/enrollments', {courseVersionId: course.id, expectedAccountId: accountId});
  const session = await send(page, '/sessions', {enrollmentId: enrollment.id, lessonId, mode: 'Study', requestKey: randomUUID()});
  const root = `/lesson-discussions/${course.id}/${lessonId}`;
  const comment = randomUUID(), reply = randomUUID();
  await send(page, root, {requestId: comment, text: 'QA browser root'}, 204);
  await send(page, root, {requestId: reply, parentId: comment, text: 'QA browser reply'}, 204);
  await page.goto(address(`/#/khoa-hoc/${course.id}/${lessonId}/${session.id}`));
  const draft = page.getByRole('group', {name:/She ___ a student/});
  const wrongOption = draft.getByRole('radio', {name:'B. are', exact:true});
  await wrongOption.check();
  await page.reload();
  await wrongOption.waitFor();
  assert.ok(await wrongOption.isChecked());

  const thread = page.locator('.academic-comment').filter({hasText:'QA browser root'});
  const confirm = page.getByRole('dialog', {name:'Gỡ bình luận'});
  await thread.locator('.academic-comment-replies').getByRole('button', {name:'Gỡ bình luận'}).click();
  await confirm.getByRole('button', {name:'Hủy', exact:true}).click();
  await thread.getByText('QA browser reply').waitFor();

  // Simulate a network error for one request, then send the real operation to SQL.
  const changeReply = '**' + root + '/' + reply + '/change';
  await page.route(changeReply, route => route.abort(), {times:1});
  await thread.locator('.academic-comment-replies').getByRole('button', {name:'Gỡ bình luận'}).click();
  await confirm.getByRole('button', {name:'Gỡ bình luận', exact:true}).click();
  await confirm.getByRole('alert').waitFor();
  await confirm.getByRole('button', {name:'Gỡ bình luận', exact:true}).click();
  await page.getByText('Đã gỡ bình luận.', {exact:true}).waitFor();
  await thread.getByText('Bình luận đã được gỡ.', {exact:true}).waitFor();
  await thread.getByRole('button', {name:'Gỡ bình luận', exact:true}).click();
  await confirm.getByRole('button', {name:'Gỡ bình luận', exact:true}).click();
  await page.getByText('Đã gỡ bình luận.', {exact:true}).waitFor();
  await page.reload();
  await page.getByText('Bình luận đã được gỡ.', {exact:true}).last().waitFor();
  const stored = (await read(page, root)).items.find(row => row.comment.id === comment);
  assert.ok(stored?.comment.removedAt);
  assert.ok(stored.replies.find(row => row.id === reply)?.removedAt);
  async function selectOtherAnswers() {
    await page.getByRole('group', {name:/I ___ ready/}).getByRole('radio', {name:'A. am', exact:true}).check();
    await page.getByRole('group', {name:/They ___ in/}).getByRole('radio', {name:'C. are', exact:true}).check();
  }
  await selectOtherAnswers();
  await page.getByRole('button', {name:'Nộp bài', exact:true}).click();
  await page.getByText(/^2\/3 câu đúng · 2\/3 điểm/).waitFor();
  await page.getByRole('status').getByText('Đáp án · is', {exact:true}).waitFor();
  await page.getByRole('button', {name:'Làm lại trắc nghiệm', exact:true}).click();
  await draft.getByRole('radio', {name:'D. is', exact:true}).check();
  await selectOtherAnswers();
  await page.getByRole('button', {name:'Nộp bài', exact:true}).click();
  await page.getByText(/^3\/3 câu đúng · 3\/3 điểm/).waitFor();
  await page.getByRole('button', {name:'Hoàn thành bài học', exact:true}).click();
  await page.getByRole('heading', {name:'Đã hoàn thành bài học', exact:true}).waitFor();
  await page.getByText('Lịch sử làm trắc nghiệm (2 lượt)', {exact:true}).waitFor();
  const xp = page.getByRole('list', {name:'XP của bài học'});
  for (const delta of [20, 10, 50]) await xp.getByText(new RegExp('^\\+' + delta + ' XP')).waitFor();

  await page.goto(address('/#/hoat-dong'));
  await page.locator('summary').filter({hasText:'Động từ to be · 100%'}).click();
  await page.getByRole('heading', {name:'Đã hoàn thành bài học', exact:true}).waitFor();
  console.log('PASS Teacher-course draft reload, app modal cancel/network retry/root/reply and persisted soft removal');
}

async function videoAndProfile(page) {
  await page.goto(address('/#/video/at-the-cafe-estudy'));
  const captions = page.getByRole('combobox', {name:'Phụ đề'});
  await captions.selectOption('en');
  await page.getByRole('button', {name:'Xem lời thoại'}).click();
  await page.getByText('Can I see the menu?', {exact:true}).waitFor();
  await page.getByRole('button', {name:'Nghe chép', exact:true}).click();
  await page.getByRole('combobox', {name:'Hình thức'}).selectOption('Test');
  await page.getByRole('button', {name:'🔊 Phát đoạn video', exact:true}).click();
  await page.getByRole('button', {name:/Bắt đầu luyện/}).click();
  await page.getByRole('heading', {name:'Câu 1/4'}).waitFor();
  assert.equal(await page.locator('video track').count(), 0);
  assert.equal(await page.getByText('Can I see the menu?', {exact:true}).count(), 0);
  assert.equal(await page.getByRole('button', {name:'Hiện đáp án hỗ trợ'}).count(), 0);
  assert.ok(await page.getByRole('button', {name:'Xem video', exact:true}).isDisabled());
  await page.reload();
  await page.getByRole('button', {name:/Tiếp tục phiên đang học/}).waitFor();
  assert.equal(await captions.count(), 0);
  await page.getByRole('button', {name:'Hủy bài kiểm tra', exact:true}).click();
  await page.getByRole('button', {name:'Xem video', exact:true}).click();
  assert.equal(await captions.inputValue(), 'off');

  await page.getByRole('button', {name:'Nghe chép', exact:true}).click();
  await page.getByRole('combobox', {name:'Hình thức'}).selectOption('Study');
  await page.getByRole('button', {name:'🔊 Phát đoạn video', exact:true}).click();
  await page.getByRole('button', {name:/Bắt đầu luyện/}).click();
  await page.getByRole('button', {name:'Hiện đáp án hỗ trợ'}).click();
  const hint = page.getByText('Câu này sẽ không được cộng điểm.', {exact:true});
  await hint.waitFor();
  await page.getByRole('button', {name:'Ẩn đáp án hỗ trợ'}).click();
  await hint.waitFor({state:'hidden'});
  await page.getByLabel('Đáp án của bạn').fill('Can I see the menu');
  await page.getByRole('button', {name:'Kiểm tra', exact:true}).click();
  await page.getByText('Chính xác! · Có hỗ trợ', {exact:true}).waitFor();

  await page.goto(address('/#/luyen-dich-thuat/bai-doc/repair-cafe-pilot'));
  await page.locator('.study-paragraph').getByRole('button', {name:'café', exact:true}).first().click();
  await page.getByRole('dialog', {name:'Tra từ nhanh'}).waitFor();
  assert.equal(await page.getByRole('textbox', {name:'Từ tiếng Anh hoặc nghĩa tiếng Việt'}).inputValue(), 'café');
  await page.getByRole('button', {name:'Đóng tra từ'}).click();

  await page.goto(address('/#/cai-dat'));
  await page.getByLabel('Giọng đọc mặc định').selectOption('Anh-Mỹ');
  await page.getByLabel('Thời lượng mỗi ngày').selectOption('45');
  await page.getByRole('button', {name:'Lưu hồ sơ'}).click();
  await page.getByText('Đã cập nhật hồ sơ', {exact:true}).waitFor();
  await page.reload();
  await page.getByLabel('Giọng đọc mặc định').waitFor();
  assert.equal(await page.getByLabel('Giọng đọc mặc định').inputValue(), 'Anh-Mỹ');
  assert.equal(await page.getByLabel('Thời lượng mỗi ngày').inputValue(), '45');
  await page.setViewportSize({width:390,height:844});
  const dark = page.getByLabel('Giao diện tối');
  await dark.check();
  assert.ok(await dark.isChecked());
  const wraps = await dark.evaluate(input => {
    const text = document.createRange();
    text.selectNodeContents(input.closest('label').querySelector('span:not(.settings-toggle)'));
    return text.getClientRects().length > 1;
  });
  assert.equal(wraps, false);
  await dark.uncheck();
  await page.setViewportSize({width:1280,height:850});
  console.log('PASS normal captions and transcript, Test redaction through reload, direct LearningProfile edit');
}

async function srsHistory(page) {
  await send(page, '/demo/bank', {saved:['hello']}, 204);
  await page.goto(address('/#/tu-vung/review'));
  await page.reload();
  await page.getByRole('button', {name:/Bắt đầu luyện/}).click();
  const runner = page.locator('.study-runner');
  await runner.getByRole('button', {name:/Chạm để lật thẻ/}).click();
  await runner.getByRole('button', {name:'Nhớ', exact:true}).click();
  await runner.getByRole('button', {name:'Tiếp tục →', exact:true}).click();
  await page.getByText('+2 XP · Ôn từ đến hạn đủ điều kiện', {exact:true}).waitFor();
  await page.goto(address('/#/hoat-dong'));
  await page.locator('summary').filter({hasText:'Ôn từ đến hạn'}).click();
  await page.getByText('Mức nhớ · Nhớ', {exact:true}).waitFor();
  console.log('PASS SRS award and owned session detail from aggregate history');
}

(async () => {
  const browser = await chromium.launch({channel:'chromium', args:['--disable-dev-shm-usage']});
  try {
    const context = await browser.newContext({viewport:{width:390,height:844}});
    const page = await context.newPage();
    page.on('pageerror', error => console.error(error));
    page.setDefaultTimeout(12000);
    await guest(page);
    await page.setViewportSize({width:1280,height:850});
    const accountId = await createLearner(page);
    await audioAndMicrophone(page);
    await grammarRetry(page);
    await removalAndDraft(page, accountId);
    await videoAndProfile(page);
    await srsHistory(page);
  } finally {
    await browser.close();
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
