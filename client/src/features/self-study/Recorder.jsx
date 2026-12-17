import React, { useEffect, useRef, useState } from 'react';

const permissionTimeout = 10000;
const recordingLimit = 30000;
const stopTracks = stream => stream?.getTracks().forEach(track => track.stop());

const errors = {
  NotFoundError: 'Không tìm thấy micro. Hãy kết nối micro rồi thử lại.',
  NotAllowedError:
    'Không có quyền micro. Hãy cấp quyền trong cài đặt trang rồi thử lại.',
  NotReadableError: 'Micro đang bận hoặc hệ điều hành chưa cho phép truy cập.',
  AbortError: 'Thiết bị ngắt kết nối micro. Hãy kiểm tra rồi thử lại.',
  NotSupportedError: 'Trình duyệt không hỗ trợ định dạng ghi âm cho micro này.',
  SecurityError: 'Trình duyệt chặn ghi âm trên trang này.',
};

export function Recorder({ Button }) {
  const [phase, setPhase] = useState('Idle');
  const [seconds, setSeconds] = useState(0);
  const [message, setMessage] = useState('');
  const [url, setUrl] = useState('');
  const active = useRef(null);
  const playback = useRef('');

  function release(attempt) {
    if (!attempt) return;
    if (active.current === attempt) active.current = null;
    clearTimeout(attempt.timer);
    clearInterval(attempt.clock);
    const rec = attempt.rec;
    if (rec) {
      rec.onstop = rec.onerror = rec.ondataavailable = null;
      try {
        if (rec.state !== 'inactive') rec.stop();
      } catch {
        /* the stream can already be closed by the browser */
      }
    }
    stopTracks(attempt.stream);
  }

  function clearPlayback() {
    if (playback.current) URL.revokeObjectURL(playback.current);
    playback.current = '';
  }

  useEffect(
    () => () => {
      release(active.current);
      clearPlayback();
    },
    []
  );

  function fail(attempt, reason) {
    release(attempt);
    setPhase('Error');
    setMessage(reason);
  }

  function stop(attempt) {
    if (active.current !== attempt || !attempt.rec) return;
    clearTimeout(attempt.timer);
    clearInterval(attempt.clock);
    setPhase('Stopping');
    attempt.timer = setTimeout(
      () => fail(attempt, 'Không thể hoàn tất bản ghi. Hãy thử lại.'),
      4000
    );
    try {
      attempt.rec.stop();
    } catch {
      fail(attempt, 'Không thể dừng bản ghi. Hãy thử lại.');
    }
  }

  async function begin() {
    if (active.current) return;
    if (!window.isSecureContext) {
      fail(null, 'Trang cần HTTPS hoặc localhost để truy cập micro.');
      return;
    }
    if (!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder) {
      fail(null, 'Trình duyệt này chưa hỗ trợ thu âm.');
      return;
    }
    clearPlayback();
    setUrl('');
    setMessage('');
    setSeconds(0);
    setPhase('RequestingPermission');
    const attempt = {};
    active.current = attempt;
    attempt.timer = setTimeout(
      () =>
        fail(
          attempt,
          'Quyền micro chưa được quyết định. Hãy kiểm tra hộp cấp quyền rồi thử lại.'
        ),
      permissionTimeout
    );
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      if (active.current !== attempt) {
        stopTracks(stream);
        return;
      }
      clearTimeout(attempt.timer);
      attempt.stream = stream;
      const rec = new window.MediaRecorder(stream);
      attempt.rec = rec;
      const chunks = [];
      rec.ondataavailable = event => {
        if (event.data.size) chunks.push(event.data);
      };
      rec.onerror = event =>
        fail(
          attempt,
          errors[event.error?.name] || 'Ghi âm bị lỗi. Hãy thử lại.'
        );
      rec.onstop = () => {
        const blob = new Blob(chunks, {
          type: rec.mimeType || chunks[0]?.type,
        });
        if (!blob.size) {
          fail(attempt, 'Bản ghi trống. Hãy kiểm tra micro rồi thử lại.');
          return;
        }
        release(attempt);
        playback.current = URL.createObjectURL(blob);
        setUrl(playback.current);
        setPhase('Recorded');
      };
      rec.start();
      const started = Date.now();
      attempt.clock = setInterval(
        () => setSeconds(Math.floor((Date.now() - started) / 1000)),
        250
      );
      attempt.timer = setTimeout(() => stop(attempt), recordingLimit);
      setPhase('Recording');
    } catch (error) {
      if (active.current === attempt)
        fail(
          attempt,
          errors[error.name] || 'Không thể bắt đầu ghi âm. Hãy thử lại.'
        );
    }
  }

  return (
    <div
      className="study-record"
      data-phase={phase}
    >
      <div className="study-actions">
        <Button
          disabled={['RequestingPermission', 'Recording', 'Stopping'].includes(
            phase
          )}
          onClick={begin}
        >
          🎙 {phase === 'Error' ? 'Thử thu âm lại' : url ? 'Thu lại' : 'Thu âm'}
        </Button>
        <Button
          disabled={phase !== 'Recording'}
          onClick={() => stop(active.current)}
        >
          Dừng
        </Button>
        {phase === 'RequestingPermission' && (
          <Button
            onClick={() => {
              release(active.current);
              setPhase('Idle');
              setMessage('Đã hủy chờ quyền micro.');
            }}
          >
            Hủy chờ quyền
          </Button>
        )}
      </div>
      {phase === 'RequestingPermission' && (
        <small role="status">Đang chờ bạn cấp quyền micro…</small>
      )}
      {phase === 'Recording' && (
        <small role="status">Đang ghi âm · {seconds}s / 30s</small>
      )}
      {phase === 'Stopping' && (
        <small role="status">Đang hoàn tất bản ghi…</small>
      )}
      {phase === 'Recorded' && (
        <>
          <small role="status">Nghe lại để tự đối chiếu với mẫu.</small>
          <audio
            controls
            src={url}
          />
        </>
      )}
      {message && (
        <small role={phase === 'Error' ? 'alert' : 'status'}>{message}</small>
      )}
      <small>Bản ghi lưu trong câu đang mở để bạn tự đối chiếu.</small>
    </div>
  );
}
