import { readCsrfToken } from '../api/readCsrfToken.ts';
import type { CsrfTokenResponse } from '../api/accountContracts.ts';
import { api } from '../api/client.ts';
import type { MediaAsset } from '../api/mediaContracts.ts';

export const videoFiles = { webm: 'video/webm', mp4: 'video/mp4' };
export const audioFiles = {
  webm: 'audio/webm',
  mp3: 'audio/mpeg',
  wav: 'audio/wav',
};

export async function uploadStudioMedia(
  file: File,
  formats: Record<string, string>,
  attribution: string,
  accountId: string,
  requestId: string,
  signal?: AbortSignal
): Promise<string> {
  const extension = file.name.split('.').at(-1)?.toLowerCase() ?? '';
  const mime = Object.hasOwn(formats, extension)
    ? formats[extension]
    : undefined;
  if (!mime) throw new Error('Định dạng tệp không được hỗ trợ.');
  const sizeLimit = mime.startsWith('text/') ? 64 * 1024 : 16 * 1024 * 1024;
  if (file.size > sizeLimit)
    throw new Error('Tệp vượt quá dung lượng cho phép.');
  const token = readCsrfToken(
    await api<CsrfTokenResponse>('/auth/csrf', undefined, signal)
  );
  const query = new URLSearchParams({
    expectedAccountId: accountId,
    requestId,
    ownsRights: 'true',
    attribution,
  });
  const response = await fetch('/api/v1/studio/media?' + query, {
    method: 'POST',
    credentials: 'same-origin',
    cache: 'no-store',
    signal,
    headers: { 'X-CSRF-TOKEN': token, 'Content-Type': mime },
    body: file,
  });
  if (!response.ok) {
    const problem = await response.json().catch(() => ({}));
    throw new Error(
      problem.title ?? `Không thể tải học liệu (${response.status}).`
    );
  }
  let asset = (await response.json()) as MediaAsset;
  if (asset.status === 'PendingScan')
    asset = await api<MediaAsset>(
      '/studio/media/' + asset.id + '/scan',
      { expectedAccountId: accountId, revision: asset.revision },
      signal
    );
  if (asset.status !== 'Ready')
    throw new Error('Tệp không qua kiểm tra định dạng và không thể sử dụng.');
  return asset.id;
}
