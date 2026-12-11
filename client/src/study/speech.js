import clips from './speech-clips.json';

let current;

export function speak(text, accent, rate = 1, onError = () => {}, onStatus = () => {}, onEnd = () => {}) {
  current?.(true);
  const source = window.speechSynthesis;
  const language = accent === 'Anh-Anh' ? 'en-GB' : 'en-US';
  const phrase = text?.trim();
  const clip = Object.hasOwn(clips, phrase) ? clips[phrase] : null;
  let cleanup = () => {};
  let done = false;

  function stop(interrupted = false) {
    if (done) return;
    done = true;
    cleanup();
    if (current === stop) current = undefined;
    if (interrupted) onStatus('Đã dừng phát.');
  }
  function finish() {
    stop();
    onEnd();
  }
  function fallback(reason) {
    if (done) return;
    cleanup();
    if (!clip) {
      stop();
      onError(reason + ' Hãy thử lại hoặc chọn bài khác.');
      return;
    }
    const audio = new Audio('/media/speech/' + clip + '.wav');
    audio.playbackRate = rate;
    const timer = window.setTimeout(failed, 12000);
    function failed() {
      if (done) return;
      stop();
      onError(reason + ' Tệp âm thanh dự phòng cũng không phát được. Hãy thử lại.');
    }
    cleanup = () => {
      window.clearTimeout(timer);
      audio.onended = audio.onerror = audio.onplaying = null;
      audio.pause();
    };
    audio.onplaying = () => onStatus('Đang phát mẫu tổng hợp Anh-Anh có sẵn.');
    audio.onended = finish;
    audio.onerror = failed;
    audio.play().catch(failed);
  }

  function play(voice) {
    cleanup();
    const utterance = new window.SpeechSynthesisUtterance(text);
    utterance.voice = voice;
    utterance.lang = voice.lang;
    utterance.rate = rate;
    const timer = window.setTimeout(() => fallback('Giọng hệ thống phản hồi quá lâu (timeout).'),
      Math.max(7000, 3000 + text.length * 170 / rate));
    cleanup = () => {
      window.clearTimeout(timer);
      utterance.onstart = utterance.onend = utterance.onerror = null;
      source.cancel();
    };
    utterance.onstart = () => onStatus('Đang phát giọng hệ thống ' + (voice.name || voice.lang) + ' (' + voice.lang + ').');
    utterance.onerror = event => fallback('Giọng hệ thống gặp lỗi (' + (event.error || 'unknown') + ').');
    utterance.onend = finish;
    try { source.speak(utterance); }
    catch { fallback('Trình duyệt không khởi động được giọng hệ thống.'); }
  }

  current = stop;
  if (!source || !window.SpeechSynthesisUtterance) {
    fallback('Thiết bị chưa hỗ trợ giọng đọc.');
    return stop;
  }

  function findVoice(allowFallback) {
    const voices = source.getVoices();
    return voices.find(voice => voice.lang.toLowerCase() === language.toLowerCase()) ??
      (allowFallback ? voices.find(voice => /^en(?:[-_]|$)/i.test(voice.lang)) : undefined);
  }
  function ready() {
    const voice = findVoice(false);
    if (voice) play(voice);
  }
  const preferred = findVoice(false);
  if (preferred) {
    play(preferred);
  } else {
    onStatus('Đang đợi giọng tiếng Anh…');
    function chooseFallback() {
      const voice = findVoice(true);
      if (voice) play(voice);
      else fallback('Thiết bị chưa có giọng tiếng Anh phù hợp.');
    }
    const timer = window.setTimeout(chooseFallback, 1500);
    cleanup = () => {
      window.clearTimeout(timer);
      source.removeEventListener('voiceschanged', ready);
    };
    source.addEventListener('voiceschanged', ready);
    ready();
  }
  return stop;
}
