import { ApiError } from './ApiError.ts';
import { readCsrfToken } from './readCsrfToken.ts';

export { ApiError } from './ApiError.ts';

export type {
  components as V2Components,
  operations as V2Operations,
  paths as V2Paths,
} from './generated/schema-v2.d.ts';

export async function api<T>(
  path: string,
  body?: object,
  signal?: AbortSignal,
  accountId?: string,
  format: 'json' | 'blob' = 'json'
): Promise<T> {
  const headers: Record<string, string> = {
    Accept:
      format === 'blob'
        ? 'audio/wav, application/problem+json'
        : 'application/json',
  };
  if (accountId) headers['X-EStudy-Account'] = accountId;
  if (body !== undefined) {
    const csrf = await fetch('/api/v1/auth/csrf', {
      credentials: 'same-origin',
      cache: 'no-store',
      signal,
    });
    if (!csrf.ok) throw new ApiError(csrf.status, 'Không lấy được CSRF token.');
    const token = readCsrfToken(await csrf.json());
    headers['X-CSRF-TOKEN'] = token;
    headers['Content-Type'] = 'application/json';
  }
  const response = await fetch('/api/v1' + path, {
    method: body === undefined ? 'GET' : 'POST',
    headers,
    credentials: 'same-origin',
    cache: 'no-store',
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  });
  if (!response.ok) {
    const error = (await response.json().catch(() => ({}))) as {
      title?: string;
      message?: string;
      code?: string;
      existingMode?: string;
    };
    throw new ApiError(
      response.status,
      error.title ?? error.message ?? `Yêu cầu thất bại (${response.status}).`,
      error.code ?? null,
      error.existingMode ?? null
    );
  }
  if (response.status === 204) return undefined as T;
  return (
    format === 'blob' ? await response.blob() : await response.json()
  ) as T;
}
