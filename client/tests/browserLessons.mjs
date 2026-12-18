import assert from 'node:assert/strict';
import { compareLayouts } from './browserShots.mjs';

export async function lessons({ p, open, visible, button, fits }) {
  const main = p.locator('main');
  const capture = async name => {
    await p.locator('.study-page[aria-busy=false]').waitFor();
    await compareLayouts(p, name, fits);
  };
  const key = k => p.keyboard.press(k);
  const field = p.getByLabel('Câu trả lời', { exact: true });
  const sent = [];
  const track = r => {
    if (r.url().includes('/api/'))
      sent.push(r.url() + ' ' + (r.postData() || ''));
  };
  p.on('request', track);
  await open('typing');
  await p.locator('.level-list .path-link').first().click();
  const link = name => main.getByRole('link', { name, exact: true }).first();
  const dictation = await link('Nghe chép').getAttribute('href');
  await link('Gõ câu').click();
  await visible('Tôi là học sinh.');
  assert(!(await main.innerText()).includes('I am a student'));
  await field.fill('local draft 857');
  await button('Tra từ');
  const dialog = p.getByRole('dialog');
  await dialog.getByRole('searchbox').fill('set');
  await dialog
    .getByRole('option', { name: /^set\b/ })
    .first()
    .click();
  await dialog.getByText('He set his bag', { exact: false }).first().waitFor();
  await capture('lookup');
  await key('Escape');
  await dialog.waitFor({ state: 'hidden' });
  assert.equal(await field.inputValue(), 'local draft 857');
  await button('Tạm dừng');
  await capture('paused');
  await button('Tiếp tục học');
  await field.waitFor();
  assert.equal(await field.inputValue(), '');
  assert(!sent.some(x => x.includes('857') && x.includes('draft')));
  await field.pressSequentially('I am a studx');
  const ink = main.locator('.ink-line');
  assert.equal(await ink.textContent(), 'I am a studx');
  assert.equal(await ink.locator('[data-ink]').count(), 0);
  assert.equal(await ink.locator('[data-stroke=write]').textContent(), 'x');
  await capture('typing-live');
  await key('Backspace');
  assert.equal(await ink.textContent(), 'I am a stud');
  await field.dispatchEvent('compositionstart');
  assert.equal(await ink.count(), 0);
  await field.dispatchEvent('compositionend');
  await ink.waitFor();
  await field.fill('word '.repeat(36));
  await key('End');
  await p.waitForFunction(() => {
    const el = document.querySelector('.ink-field input');
    const overlay = document.querySelector('.ink-clip');
    return (
      el.scrollLeft > 0 && Math.abs(el.scrollLeft - overlay.scrollLeft) < 4
    );
  });
  await key('Home');
  await p.waitForFunction(
    () => document.querySelector('.ink-clip').scrollLeft === 0
  );
  await field.fill('I am a studxnt.');
  await field.press('Enter');
  await visible('Chưa đúng.');
  await main.locator('.feedback-mark[data-correct=false]').waitFor();
  await main.locator('del').filter({ hasText: 'studxnt' }).waitFor();
  await capture('typing-miss');
  await p.waitForFunction(
    () => document.activeElement?.textContent === 'Sửa câu trả lời'
  );
  await key('Enter');
  await field.waitFor();
  assert.deepEqual(
    await field.evaluate(e => [e.selectionStart, e.selectionEnd]),
    [11, 12]
  );
  assert.equal(await ink.locator('[data-ink=slip]').textContent(), 'x');
  await capture('typing-edit');
  await key('Backspace');
  assert.equal(await field.inputValue(), 'I am a studnt.');
  await ink.locator('[data-ink=gap]').waitFor();
  await key('e');
  assert.equal(await field.inputValue(), 'I am a student.');
  await main.locator('.ink-field[data-tone=match]').waitFor();
  assert.equal(await main.locator('.answer-good').count(), 0);
  await capture('typing-repaired');
  await field.press('Enter');
  await visible('Chính xác!');
  await capture('typing-right');
  await p.waitForFunction(
    () => document.activeElement?.textContent === 'Phần tiếp theo →'
  );
  await key('Enter');
  await visible('Cô ấy là bạn của tôi.');
  assert(
    !sent.some(line => line.includes('"kind":"Navigate"')),
    'Class-only navigation cannot be used for self-study'
  );
  assert.equal(await field.inputValue(), '');
  assert.equal(await ink.count(), 0);
  assert(await field.evaluate(e => e === document.activeElement));
  await button('Gợi ý');
  await main.locator('.answer-tip').waitFor();
  await field.fill('no match');
  assert.equal(await ink.locator('[data-ink]').count(), 0);
  await button('← Phần trước');
  await visible('Chính xác!');
  await main.getByLabel('Mục lục bài học').selectOption({ index: 1 });
  await visible('Cô ấy là bạn của tôi.');
  await button('Xem lời giải');
  await visible('Mẫu ·');
  await field.fill('Shx');
  assert.equal(await ink.locator('[data-ink=slip]').textContent(), 'x');
  await open(dictation.split('#/')[1]);
  await visible('Nghe rồi gõ lại');
  assert(!/học sinh|I am a student/.test(await main.innerText()));
  await key('F2');
  await p.waitForFunction(
    () => document.querySelector('main audio')?.currentTime > 0
  );
  await button('Chậm 0,75×');
  assert.equal(await main.locator('audio').evaluate(a => a.playbackRate), 0.75);
  await field.fill('I am a student');
  assert.equal(await ink.locator('[data-ink]').count(), 0);
  await capture('dictation');
  await button('Nộp câu');
  await visible('Chính xác!');
  for (const mode of ['Flashcards', 'Deep']) {
    await open('study/44?mode=' + mode);
    const face = main.locator('.card-face');
    await face.waitFor();
    assert.equal(await face.getAttribute('aria-expanded'), 'false');
    if (mode === 'Deep') {
      const local = main.getByPlaceholder('Gõ thử, không chấm điểm');
      const before = sent.length;
      await local.pressSequentially('sxt');
      assert.equal(await main.locator('.ink-line [data-ink]').count(), 0);
      await local.press('Enter');
      await main.locator('.ink-line [data-ink=slip]').waitFor();
      assert.deepEqual(
        await local.evaluate(e => [e.selectionStart, e.selectionEnd]),
        [1, 2]
      );
      await capture('deep-spelling');
      await key('e');
      assert.equal(await local.inputValue(), 'set');
      await visible('Khớp với thẻ');
      await button('Viết lại');
      assert.equal(await local.inputValue(), '');
      assert(!sent.slice(before).some(r => r.includes('sxt')));
      await local.fill('set');
      assert.equal(await face.locator('strong').innerText(), '•••');
      await local.press('Enter');
      assert.equal(await face.locator('strong').innerText(), 'set');
    }
    await capture(mode.toLowerCase() + '-front');
    assert.equal(await main.locator('.sense-detail').count(), 0);
    const actions = sent.length;
    await face.press('Space');
    await face.getByText('đặt', { exact: true }).waitFor();
    await main.locator('.sense-detail').waitFor();
    assert.equal(await face.getAttribute('aria-expanded'), 'true');
    await main.getByRole('button', { name: 'Nghe set giọng US' }).waitFor();
    await face.press('Space');
    assert.equal(await face.getAttribute('aria-expanded'), 'false');
    assert(!(await main.locator('.sense-detail').isVisible()));
    await p.emulateMedia({ reducedMotion: 'reduce' });
    await face.click();
    assert.equal(await face.getAttribute('aria-expanded'), 'true');
    assert.equal(
      await face.evaluate(el => el.getAnimations({ subtree: true }).length),
      0
    );
    await p.emulateMedia({ reducedMotion: 'no-preference' });
    await capture(mode.toLowerCase());
    assert(
      !sent
        .slice(actions)
        .some(r => r.includes('Progress') || r.includes('Answer'))
    );
    assert.equal(
      await face.locator('.card-back').getAttribute('aria-hidden'),
      'false'
    );
    await button('Đã xem thẻ');
    await visible('Đã ghi nhận');
    assert(await main.getByRole('button', { name: 'Hoàn thành' }).isEnabled());
  }
  await open('study/44?mode=Quiz');
  await main.getByRole('radio').first().waitFor();
  await key('1');
  await key('Enter');
  await visible('Chưa đúng.');
  await visible('Đáp án mẫu · reads');
  await capture('vocab-quiz');
  await button('Sửa câu trả lời');
  await key('2');
  await key('Enter');
  await visible('Chính xác!');
  await open('grammar');
  await button('Ngữ pháp cốt lõi');
  await p.locator('.grammar-list .path-link').first().click();
  await link('Tiêu chuẩn').click();
  await main.locator('.document p').first().waitFor();
  await capture('theory');
  await button('Phần tiếp theo →');
  await main.getByRole('radio').first().waitFor();
  await key('1');
  await key('Enter');
  await main.locator('.answer-good,.answer-retry').waitFor();
  await capture('grammar-check');
  await open('study/45?mode=Quiz&intent=Test');
  await main.getByRole('radio').first().waitFor();
  assert.equal(await main.getByText('Xem lời giải').count(), 0);
  assert.equal(await main.getByText('Tra từ').count(), 0);
  await key('2');
  assert(await main.getByRole('radio').nth(1).isChecked());
  await key('Enter');
  await visible('Đã nộp câu');
  assert.equal(await main.locator('.feedback-mark').count(), 0);
  assert(!/Chính xác|Chưa đúng|Điểm [0-9]/.test(await main.innerText()));
  await capture('test-blind');
  await button('Hoàn thành');
  await visible('Chính xác!');
  await capture('result');
  for (const [id, mode, source, target] of [
    ['47', 'EnVi', 'The library opens today.', 'Thư viện mở cửa hôm nay.'],
    ['48', 'ViEn', 'Thư viện mở cửa hôm nay.', 'The library opens today.'],
    ['49', 'EnVi', 'The library opens today.', 'Thư viện mở cửa hôm nay.'],
  ]) {
    await open('study/' + id + '?mode=' + mode);
    const draft = main.locator('textarea[name=answer]');
    await draft.waitFor();
    assert.equal(await main.locator('.prompt h2').textContent(), source);
    assert(!(await main.innerText()).includes(target));
    await draft.fill('abc');
    await draft.press('Enter');
    assert.equal(await draft.inputValue(), 'abc\n');
    await draft.fill(target);
    await capture('translate-' + id);
    await draft.press('Control+Enter');
    await visible('Chính xác!');
  }
  await open('study/49?mode=Read');
  await main.locator('.read-row summary').first().click();
  await visible('Thư viện mở cửa');
  const baseline = sent.length;
  await button('Chữ lớn');
  await button('Chỉ tiếng Anh');
  assert(!(await main.innerText()).includes('Thư viện mở cửa'));
  await button('Xem hai cột');
  await visible('Vào cửa miễn phí.');
  await capture('parallel');
  assert(!sent.slice(baseline).some(s => s.includes('attempts')));
  await open('study/9007199254740993?mode=Standard');
  await main.locator('video').waitFor();
  assert(await main.getByRole('button', { name: 'Hoàn thành' }).isEnabled());
  await capture('video-player');
  await open('study/9007199254740993?mode=Quiz');
  const video = main.locator('video');
  await video.waitFor();
  await video.evaluate(async v => {
    await v.play();
    v.pause();
    v.currentTime = 0.5;
  });
  await button('Phần tiếp theo →');
  await visible('What does the customer order?');
  assert((await video.evaluate(v => v.currentTime)) > 0);
  await key('2');
  await capture('video-quiz');
  await button('Nộp câu');
  await visible('Chính xác!');
  await button('Hoàn thành');
  await visible('Đã hoàn thành');
  p.off('request', track);
  console.log(
    p.viewportSize().width,
    'typing, dictation, flashcards, deep, theory, quiz, translations, reading, video OK'
  );
}
