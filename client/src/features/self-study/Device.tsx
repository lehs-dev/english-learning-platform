import { useEffect, useRef, useState, type ReactNode } from 'react';
import { HttpError, request, sessionEvents } from '../../shared/api/v2';
import { go } from '../../shared/navigation/useHashRoute';
export function Device({ children }: { children: ReactNode }) {
  const sharedLock = useRef(Promise.resolve());
  const [lease, save] = useState(''),
    [stop, release] = useState(false);
  const [ready, set] = useState(false),
    [error, fail] = useState<Error>(),
    [token, ask] = useState(''),
    [round, retry] = useState(0);
  useEffect(() => {
    if (stop) return;
    let timer: number,
      last = 0;
    const expired = () => {
      if (last && Date.now() - last >= 120000) {
        clearTimeout(timer);
        set(false);
        fail(new Error('Quyền học đã hết hạn. Hãy kết nối lại để tiếp tục.'));
        return true;
      }
      return false;
    };
    const visible = () => {
      if (!document.hidden) expired();
    };
    document.addEventListener('visibilitychange', visible);
    const controller = new AbortController(),
      signal = controller.signal;
    async function claim(transferToken?: string) {
      try {
        if (expired()) return;
        const device = transferToken
          ? await request('transferStudyDevice', {
              body: { transferToken },
              signal,
            })
          : await request('claimStudyDevice', { body: {}, signal });
        if (signal.aborted) return;
        clearTimeout(timer);
        last = Date.now();
        save(device.leaseId);
        set(true);
        fail(undefined);
        ask('');
        timer = window.setTimeout(() => claim(), 30000);
      } catch (e) {
        if (signal.aborted) return;
        if (
          last &&
          e instanceof HttpError &&
          e.code === 'learning.device_in_use'
        ) {
          go('/');
          return;
        }
        last = 0;
        set(false);
        if (e instanceof HttpError && e.code === 'learning.transfer_expired')
          return void claim();
        if (e instanceof HttpError && e.transferToken) ask(e.transferToken);
        else fail(e as Error);
      }
    }
    function checkDevice() {
      if (!last || signal.aborted) return;
      clearTimeout(timer);
      void claim();
    }
    sessionEvents.addEventListener('device-change', checkDevice);
    claim(token || undefined);
    return () => {
      sessionEvents.removeEventListener('device-change', checkDevice);
      clearTimeout(timer);
      document.removeEventListener('visibilitychange', visible);
      controller.abort();
    };
  }, [round, stop]);
  // Shared while studying. Never release the server lease beneath another tab.
  useEffect(() => {
    if (!ready || stop || !navigator.locks) return;
    let unlock: () => void;
    const held = new Promise<void>(resolve => {
      unlock = resolve;
    });
    sharedLock.current = navigator.locks.request(
      'estudy-learning',
      { mode: 'shared' },
      () => held
    );
    return () => unlock();
  }, [ready, stop]);
  useEffect(() => {
    if (!stop) return;
    const controller = new AbortController();
    // Resolving the shared callback only schedules its release. Wait for the
    // browser to drop our own lock before checking for other studying tabs.
    sharedLock.current
      .then(() => {
        if (controller.signal.aborted) return;
        return navigator.locks.request(
          'estudy-learning',
          { ifAvailable: true },
          async lock => {
            if (lock)
              await request('releaseStudyDevice', {
                body: { leaseId: lease },
                signal: controller.signal,
              });
            if (!controller.signal.aborted) go('/');
          }
        );
      })
      .catch(e => {
        if (!controller.signal.aborted) {
          fail(e);
          set(false);
        }
      });
    return () => controller.abort();
  }, [stop]);
  if (ready)
    return (
      <>
        {children}
        {navigator.locks && (
          <div className="bar">
            <button
              disabled={stop}
              onClick={() => release(true)}
            >
              Kết thúc phiên học trên máy
            </button>
          </div>
        )}
      </>
    );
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
            release(false);
            fail(undefined);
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
