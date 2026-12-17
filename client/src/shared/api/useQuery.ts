import { useState, useEffect, useCallback, useRef } from 'react';
import {
  HttpError,
  request,
  type Operation,
  type Input,
  type Result,
} from './v2';

export function useQuery<O extends Operation>(
  id: O,
  input: Input<NoInfer<O>> | null
) {
  const key = JSON.stringify([id, input]);
  const [version, update] = useState(0);
  const [state, set] = useState<{
    key: string;
    value?: Result<O>;
    error?: Error;
  }>();
  const reload = useCallback(() => update(v => v + 1), []);
  useEffect(() => {
    if (!input) return;
    const controller = new AbortController();
    const load = () => {
      request<O>(id, { ...input, signal: controller.signal }).then(
        value => {
          if (!controller.signal.aborted) set({ key, value });
        },
        error => {
          if (!controller.signal.aborted) set({ key, error });
        }
      );
    };
    load();
    return () => controller.abort();
  }, [key, version]);
  const current = state?.key === key && input ? state : undefined;
  return {
    value: current?.value,
    error: current?.error,
    loading: !!input && !current,
    reload,
  };
}

// Retain only a fingerprint and UUID after ambiguous failures, never an answer.
export function useCommand() {
  const [busy, setBusy] = useState(false),
    [error, fail] = useState<Error>(),
    [message, notify] = useState('');
  const controller = useRef(new AbortController());
  useEffect(() => () => controller.current.abort(), []);
  const lock = useRef(false),
    retry = useRef<{ hash: string; key: string }>();
  async function run<O extends Operation>(
    id: O,
    input: Input<NoInfer<O>>,
    success?: (value: Result<O>) => void | Promise<void>,
    recover?: (error: HttpError) => boolean
  ) {
    if (lock.current) return;
    lock.current = true;
    setBusy(true);
    fail(undefined);
    notify('');
    try {
      let key: string | undefined;
      if (input.body !== undefined || input.stamp) {
        const hash = String(
          new Uint8Array(
            await crypto.subtle.digest(
              'SHA-256',
              new TextEncoder().encode(JSON.stringify([id, input]))
            )
          )
        );
        key =
          retry.current?.hash === hash
            ? retry.current.key
            : crypto.randomUUID();
        retry.current = { hash, key };
      }
      const signal = input.signal
        ? AbortSignal.any([input.signal, controller.current.signal])
        : controller.current.signal;
      signal.throwIfAborted();
      const result = await request<O>(id, { ...input, key, signal });
      retry.current = undefined;
      if (success) await success(result);
      else notify('Đã lưu thay đổi.');
    } catch (e) {
      if (e instanceof HttpError) {
        if (e.status > 0 && e.status < 500 && e.status !== 429)
          retry.current = undefined;
        if (recover?.(e)) return;
      }
      if (e instanceof Error && e.name !== 'AbortError') fail(e);
    } finally {
      lock.current = false;
      setBusy(false);
    }
  }
  return { busy, error, message, run, notify };
}
