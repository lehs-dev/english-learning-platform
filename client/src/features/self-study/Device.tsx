import { useEffect, useState, type ReactNode } from 'react';
import { HttpError, request } from '../../shared/api/v2';
import { go } from '../../shared/navigation/useHashRoute';
export function Device({ children }: { children: ReactNode }) {
  const [ready, set] = useState(false),
    [error, fail] = useState<Error>(),
    [token, ask] = useState(''),
    [round, retry] = useState(0);
  useEffect(() => {
    let timer: number;
    const controller = new AbortController(),
      signal = controller.signal;
    async function claim(transferToken?: string) {
      try {
        if (transferToken)
          await request('transferStudyDevice', {
            body: { transferToken },
            signal,
          });
        else await request('claimStudyDevice', { body: {}, signal });
        set(true);
        fail(undefined);
        ask('');
        timer = window.setTimeout(() => claim(), 30000);
      } catch (e) {
        if (signal.aborted) return;
        set(false);
        if (e instanceof HttpError && e.code === 'learning.transfer_expired')
          return void claim();
        if (e instanceof HttpError && e.transferToken) ask(e.transferToken);
        else fail(e as Error);
      }
    }
    claim(token || undefined);
    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, [round]);
  if (ready) return <>{children}</>;
  if (token && !error)
    return (
      <section
        className="sheet"
        role="alertdialog"
        aria-label="Chuyển thiết bị"
      >
        <h2>Chuyển sang máy này?</h2>
        <p>Máy cũ sẽ dừng học. Chỉ phần đã nộp được giữ lại.</p>
        <button onClick={() => go('/')}>Hủy</button>{' '}
        <button
          className="primary"
          onClick={() => retry(round + 1)}
        >
          Chuyển sang máy này
        </button>
      </section>
    );
  if (error)
    return (
      <p role="alert">
        {error.message}{' '}
        <button
          onClick={() => {
            ask('');
            retry(round + 1);
          }}
        >
          Thử lại
        </button>
      </p>
    );
  return <p role="status">Đang kiểm tra thiết bị…</p>;
}
