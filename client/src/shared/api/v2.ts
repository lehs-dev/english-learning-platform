import type {
  V2Components,
  V2Operations as Frozen,
  V2Paths as Paths,
} from './client.ts';
import type { operations, paths } from './generated/schema-v3.d.ts';
type V2Operations = Frozen & operations;
type V2Paths = Paths & paths;
export type Schema = V2Components['schemas'];
export type Operation = keyof V2Operations;
declare const __ROUTES__: Record<
  Operation,
  { path: keyof V2Paths; method: string; key: boolean }
>;
type Param<O extends Operation, K extends 'path' | 'query'> = Pick<
  V2Operations[O]['parameters'],
  K
>;
type Body<O extends Operation> = V2Operations[O] extends {
  requestBody: { content: infer C };
}
  ? C extends { 'application/json': infer B }
    ? { body: B }
    : C extends { 'multipart/form-data': infer F }
      ? { body: Omit<F, 'file'> & { file: File } }
      : never
  : { body?: never };
type Match<O extends Operation> = O extends 'createPathVersion'
  ? { stamp?: string }
  : V2Operations[O]['parameters'] extends {
        header: { 'If-Match': string };
      }
    ? { stamp: string }
    : { stamp?: never };
export type Input<O extends Operation> = Param<O, 'path'> &
  Param<O, 'query'> &
  Body<O> &
  Match<O> & { signal?: AbortSignal; key?: string };
type Success<O extends Operation> =
  V2Operations[O]['responses'][keyof V2Operations[O]['responses'] &
    (200 | 201 | 202 | 204)];
type Decode<T> = T extends { content: { 'application/json': infer R } }
  ? R
  : T extends { content: object }
    ? Blob
    : void;
export type Result<O extends Operation> = Decode<Success<O>>;
const errors: Record<string, string> = {
  'auth.invalid_credentials': 'Email hoặc mật khẩu chưa đúng.',
  'auth.invalid_token': 'Liên kết không hợp lệ hoặc đã hết hạn.',
  'auth.handle_taken': 'Tên tìm bạn đã được sử dụng.',
  'account.already_exists': 'Tài khoản đã tồn tại.',
  'account.suspended': 'Tài khoản bị khóa vì vi phạm chính sách.',
  'day.changed': 'Đã sang ngày mới. Hãy kiểm tra lịch rồi điểm danh lại.',
  'resource.changed':
    'Dữ liệu đã thay đổi. Hãy đối chiếu phiên bản mới trước khi lưu.',
  'class.invalid_join_code': 'Mã vào lớp không đúng.',
  'planning.no_matching_path':
    'Chưa có lộ trình phù hợp. Hãy chọn lại mục tiêu.',
  'platform.forbidden': 'Bạn không có quyền thực hiện thao tác này.',
  'session.expired': 'Phiên đã hết hạn. Hãy đăng nhập lại.',
  'content.not_found': 'Nội dung không còn khả dụng.',
  'csrf.invalid': 'Phiên đã thay đổi. Hãy thử lại.',
  'learning.invalid_mode': 'Bài không hỗ trợ chế độ này.',
  'request.key_conflict': 'Yêu cầu đã thay đổi. Hãy kiểm tra lại.',
  'resource.invalid_state': 'Không thể thực hiện trong trạng thái hiện tại.',
  'learning.incomplete': 'Bạn vẫn còn phần chưa hoàn thành.',
  'auth.link_expired': 'Liên kết đã hết hạn. Hãy đăng nhập lại.',
  'learning.active_attempt': 'Đã có lượt học đang mở cho bài này.',
  'planning.invalid_minutes': 'Hãy chọn số phút từ danh sách.',
  'planning.task_replaced': 'Bài này đã được thay. Hãy mở lại lịch học.',
  'planning.invalid_task': 'Nhiệm vụ không còn phù hợp với bài học.',
  'media.too_large': 'Tệp vượt quá dung lượng cho phép.',
  'media.unsupported': 'Định dạng tệp không được hỗ trợ.',
  'studio.invalid_asset': 'Tệp chưa sẵn sàng hoặc không phù hợp với nội dung.',
  'class.enrollment_changed': 'Ghi danh đã thay đổi. Hãy mở lại lớp.',
  'learning.device_in_use': 'Thiết bị khác đang học.',
  'rate.limited': 'Thao tác quá nhanh. Vui lòng đợi.',
  'admin.last_manager':
    'Cần giữ ít nhất một quản trị viên có quyền quản lý tài khoản và phân quyền.',
  'server.unavailable': 'Máy chủ chưa sẵn sàng.',
  'validation.failed': 'Vui lòng kiểm tra thông tin đã nhập.',
};
type Problem = Schema[Extract<keyof Schema, `Problem${number}`>];
export class HttpError extends Error {
  status: number;
  code: string;
  retryAt: number;
  transferToken?: string;
  constructor(problem: Partial<Problem>, status: number, retryAt = 0) {
    const code = problem.code ?? '';
    super(
      [
        errors[code] ?? problem.title ?? 'Không thể kết nối. Hãy thử lại.',
        ...(code === 'account.suspended'
          ? []
          : Object.values(problem.errors ?? {}).flat()),
      ].join(' ')
    );
    this.status = status;
    this.code = code;
    this.retryAt = retryAt;
    if ('transferToken' in problem) this.transferToken = problem.transferToken;
  }
}
let scope = new AbortController();
let token: Promise<string> | undefined;
let cooldown = 0;
export const sessionEvents = new EventTarget();
export function clearSession() {
  scope.abort();
  scope = new AbortController();
  token = undefined;
  cooldown = 0;
}
export function urlFor<O extends Operation>(
  id: O,
  path?: V2Operations[O]['parameters']['path']
) {
  return __ROUTES__[id].path.replace(/\{(\w+)\}/g, (_, name) => {
    const value = (path as Record<string, string>)?.[name];
    if (!value || value === '.' || value === '..')
      throw new Error('Thiếu mã tài nguyên.');
    return encodeURIComponent(value);
  });
}
export function csrf() {
  if (!token) {
    const current = request('getCsrfToken', {})
      .then(r => r.token)
      .catch(e => {
        if (token === current) token = undefined;
        throw e;
      });
    token = current;
  }
  return token;
}
export async function request<O extends Operation>(
  id: O,
  input: Input<NoInfer<O>>
): Promise<Result<O>> {
  const route = __ROUTES__[id];
  const signal = input.signal
    ? AbortSignal.any([scope.signal, input.signal])
    : scope.signal;
  signal.throwIfAborted();
  if (Date.now() < cooldown)
    throw new HttpError({ code: 'rate.limited' }, 429, cooldown);
  const url = new URL(urlFor(id, input.path), location.origin);
  for (const [name, value] of Object.entries(input.query ?? {})) {
    if (value != null && String(value).trim())
      url.searchParams.set(name, String(value).trim());
  }
  let body: BodyInit | undefined;
  const headers = new Headers({
    Accept:
      'application/json, application/problem+json, video/*, audio/*, image/*',
  });
  if (route.method !== 'GET') {
    headers.set('X-CSRF-TOKEN', await csrf());
    if (route.key)
      headers.set('Idempotency-Key', input.key ?? crypto.randomUUID());
    if (input.stamp) headers.set('If-Match', '"' + input.stamp + '"');
    if (input.body && 'file' in input.body) {
      body = new FormData();
      for (const [k, v] of Object.entries(input.body))
        body.append(k, v as string | File);
    } else if (input.body !== undefined) {
      headers.set('Content-Type', 'application/json');
      body = JSON.stringify(input.body);
    }
  }
  const response = await fetch(url, {
    signal,
    method: route.method,
    credentials: 'same-origin',
    cache: 'no-store',
    headers,
    body,
    redirect: 'error',
  }).catch(() => {
    signal.throwIfAborted();
    throw new HttpError({}, 0);
  });
  signal.throwIfAborted();
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    signal.throwIfAborted();
    const retry = response.headers.get('Retry-After');
    if (response.status === 429)
      cooldown =
        retry && /^\d+$/.test(retry)
          ? Date.now() + 1000 * Number(retry)
          : Date.parse(retry ?? '') || Date.now() + 5000;
    const error = new HttpError(problem, response.status, cooldown);
    if (error.code === 'csrf.invalid') token = undefined;
    else if (
      id !== 'getSession' &&
      id !== 'login' &&
      (error.code === 'session.expired' || error.status === 401)
    )
      sessionEvents.dispatchEvent(new Event('invalidate'));
    throw error;
  }
  const result =
    response.status === 204 ||
    id === 'resendConfirmation' ||
    id === 'forgotPassword' ||
    (response.status === 202 && !response.headers.get('content-type'))
      ? undefined
      : response.headers.get('content-type')?.includes('json')
        ? await response.json()
        : await response.blob();
  signal.throwIfAborted();
  return result as Result<O>;
}
