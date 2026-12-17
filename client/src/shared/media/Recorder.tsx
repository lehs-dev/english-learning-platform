import { useState, useEffect, useRef } from 'react';
export function Recorder() {
  const recorder = useRef<MediaRecorder>(),
    live = useRef(true);
  const [active, set] = useState(false),
    [url, save] = useState(''),
    [error, fail] = useState(false);
  useEffect(
    () => () => {
      live.current = false;
      recorder.current?.stream.getTracks().forEach(t => t.stop());
    },
    []
  );
  useEffect(
    () => () => {
      if (url) URL.revokeObjectURL(url);
    },
    [url]
  );
  async function start() {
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
      r.ondataavailable = e => chunks.push(e.data);
      r.onstop = () => {
        r.stream.getTracks().forEach(t => t.stop());
        if (live.current) {
          save(URL.createObjectURL(new Blob(chunks, { type: r.mimeType })));
          set(false);
        }
      };
      r.start();
      set(true);
      fail(false);
    } catch {
      stream?.getTracks().forEach(t => t.stop());
      fail(true);
    }
  }
  return (
    <div className="bar">
      <button
        type="button"
        onClick={() => (active ? recorder.current?.stop() : start())}
      >
        {active ? 'Dừng ghi' : 'Ghi âm trên máy'}
      </button>
      {url && (
        <audio
          controls
          src={url}
          aria-label="Nghe lại bản ghi"
        />
      )}
      {error && (
        <p role="alert">Không mở được micro. Bạn vẫn có thể nghe âm mẫu.</p>
      )}
    </div>
  );
}
