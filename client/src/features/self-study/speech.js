import clips from './speech-clips.json';
import { api } from '../../shared/api/client.ts';

let current;

export function speak(
  text,
  accent,
  rate = 1,
  onError = () => {},
  onEnd = () => {},
  onPlaying = () => {}
) {
  current?.();
  const source = window.speechSynthesis;
  const language = accent === 'Anh-Anh' ? 'en-GB' : 'en-US';
  const phrase = text?.trim();
  const clip = Object.hasOwn(clips, phrase)
    ? '/media/speech/' + clips[phrase] + '.wav'
    : null;
  let cleanup = () => {};
  let done = false;

  function stop() {
    if (done) return;
    done = true;
    cleanup();
    onPlaying(false);
    if (current === stop) current = undefined;
  }
  function finish() {
    stop();
    onEnd();
  }
  async function fallback() {
    if (done) return;
    cleanup();
    const controller = new AbortController();
    cleanup = () => controller.abort();
    const { signal } = controller;

    async function playClip() {
      if (!clip || signal.aborted) return false;
      try {
        await playAudio(clip, rate, signal, onPlaying);
        return true;
      } catch {
        return false;
      }
    }

    if (language === 'en-GB' && (await playClip())) {
      finish();
      return;
    }
    try {
      for (const chunk of speechChunks(phrase)) {
        signal.throwIfAborted();
        const audio = await api(
          '/demo/speech',
          { text: chunk, accent: language },
          signal,
          undefined,
          'blob'
        );
        const url = URL.createObjectURL(audio);
        try {
          await playAudio(url, rate, signal, onPlaying);
        } finally {
          URL.revokeObjectURL(url);
        }
      }
      finish();
    } catch {
      if (language === 'en-US' && (await playClip())) {
        finish();
        return;
      }
      if (!done) {
        stop();
        onError('Chưa phát được mẫu âm thanh. Hãy thử lại.');
      }
    }
  }

  function play(voice) {
    cleanup();
    const utterance = new window.SpeechSynthesisUtterance(text);
    utterance.voice = voice;
    utterance.lang = voice.lang;
    utterance.rate = rate;
    const timer = window.setTimeout(
      fallback,
      Math.max(7000, 3000 + (text.length * 170) / rate)
    );
    cleanup = () => {
      window.clearTimeout(timer);
      utterance.onstart = utterance.onend = utterance.onerror = null;
      onPlaying(false);
      source.cancel();
    };
    utterance.onerror = fallback;
    utterance.onstart = () => onPlaying(true);
    utterance.onend = finish;
    try {
      source.speak(utterance);
    } catch {
      fallback();
    }
  }

  current = stop;
  if (!phrase) {
    stop();
    onError('Mục này chưa có nội dung để đọc.');
    return stop;
  }
  if (!source || !window.SpeechSynthesisUtterance) {
    fallback();
    return stop;
  }

  function findVoice(allowFallback) {
    const voices = source.getVoices();
    return (
      voices.find(
        voice => voice.lang.toLowerCase() === language.toLowerCase()
      ) ??
      (allowFallback
        ? voices.find(voice => /^en(?:[-_]|$)/i.test(voice.lang))
        : undefined)
    );
  }
  function ready() {
    const voice = findVoice(false);
    if (voice) play(voice);
  }
  const preferred = findVoice(false);
  if (preferred) {
    play(preferred);
  } else {
    function chooseFallback() {
      const voice = findVoice(true);
      if (voice) play(voice);
      else fallback();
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

function* speechChunks(phrase) {
  const limit = 2000;
  while (phrase.length > limit) {
    const space = phrase.lastIndexOf(' ', limit);
    const end = space > limit / 2 ? space : limit;
    yield phrase.slice(0, end);
    phrase = phrase.slice(end).trimStart();
  }
  if (phrase) yield phrase;
}

function playAudio(url, rate, signal, onPlaying) {
  return new Promise((resolve, reject) => {
    signal.throwIfAborted();
    const audio = new Audio();
    audio.playbackRate = rate;
    const timer = window.setTimeout(fail, 12000);

    function release() {
      onPlaying(false);
      window.clearTimeout(timer);
      signal.removeEventListener('abort', fail);
      audio.onended = audio.onerror = audio.onplaying = null;
      audio.pause();
      audio.removeAttribute('src');
    }

    function fail() {
      release();
      reject(new Error('Không phát được âm thanh.'));
    }

    signal.addEventListener('abort', fail, { once: true });
    audio.onended = () => {
      release();
      resolve();
    };
    audio.onerror = fail;
    audio.onplaying = () => {
      window.clearTimeout(timer);
      onPlaying(true);
    };
    audio.src = url;
    audio.play().catch(fail);
  });
}
