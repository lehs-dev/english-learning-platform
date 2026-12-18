import { useState, useEffect, useRef } from 'react';

export function Recorder() {
  const recorder = useRef<MediaRecorder>(),
    player = useRef<HTMLAudioElement>(null),
    live = useRef(true);
  const [state, change] = useState<'idle' | 'asking' | 'active' | 'stopping'>(
    'idle'
  );
  const [url, save] = useState(''),
    [error, fail] = useState('');
  const [seconds, tick] = useState(0);
  useEffect(() => {
    live.current = true;
    return () => {
      live.current = false;
      const r = recorder.current;
      if (r?.state === 'recording') r.stop();
      r?.stream.getTracks().forEach(t => t.stop());
    };
  }, []);
  useEffect(() => {
    if (state !== 'active') return;
    const start = performance.now();
    const timer = setInterval(
      () => tick(Math.floor((performance.now() - start) / 1000)),
      500
    );
    return () => clearInterval(timer);
  }, [state]);
  useEffect(
    () => () => {
      if (url) URL.revokeObjectURL(url);
    },
    [url]
  );
  async function start() {
    player.current?.pause();
    change('asking');
    fail('');
    let stream: MediaStream | undefined;
    try {
      stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      if (!live.current) {
        stream.getTracks().forEach(t => t.stop());
        return;
      }
      const r = new MediaRecorder(stream);
      recorder.current = r;
      const chunks: Blob[] = [];
      r.ondataavailable = e => {
        if (e.data.size) chunks.push(e.data);
      };
      r.onerror = () => {
        r.stream.getTracks().forEach(t => t.stop());
        if (live.current) {
          fail('Ghi âm bị gián đoạn. Thử lại khi micro sẵn sàng.');
          change('idle');
        }
      };
      r.onstop = () => {
        r.stream.getTracks().forEach(t => t.stop());
        if (live.current && r === recorder.current) {
          if (chunks.length)
            save(URL.createObjectURL(new Blob(chunks, { type: r.mimeType })));
          else fail('Chưa thu được âm thanh. Hãy thử lại.');
          change('idle');
        }
      };
      r.start();
      tick(0);
      change('active');
    } catch {
      stream?.getTracks().forEach(t => t.stop());
      fail('Không mở được micro. Bạn vẫn có thể nghe âm mẫu.');
      change('idle');
    }
  }
  const active = state === 'active';
  return (
    <div className="voice-recorder">
      <strong>Ghi và nghe lại</strong>
      <div className="bar">
        <button
          type="button"
          disabled={state === 'asking' || state === 'stopping'}
          data-recording={active}
          onClick={() => {
            if (active) {
              if (recorder.current?.state === 'recording') {
                change('stopping');
                recorder.current.stop();
              }
            } else start();
          }}
        >
          {active
            ? 'Dừng ghi'
            : state === 'asking'
              ? 'Đang mở micro…'
              : state === 'stopping'
                ? 'Đang dừng…'
                : 'Ghi âm trên máy'}
        </button>
        {active ? (
          <time>
            {Math.floor(seconds / 60)}:{String(seconds % 60).padStart(2, '0')}
          </time>
        ) : (
          <small>Chỉ nghe lại trên thiết bị này.</small>
        )}
      </div>
      <div className="recording-preview">
        {url && state === 'idle' ? (
          <audio
            ref={player}
            controls
            src={url}
            aria-label="Nghe lại bản ghi"
          />
        ) : (
          <small aria-live="polite">
            {active
              ? 'Đang thu âm… Bấm Dừng ghi để nghe lại.'
              : state === 'idle'
                ? 'Bản ghi sẽ xuất hiện ở đây.'
                : 'Vui lòng đợi…'}
          </small>
        )}
      </div>
      {error && <p role="alert">{error}</p>}
    </div>
  );
}
