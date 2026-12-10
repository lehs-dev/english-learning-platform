import { useEffect, useRef, useState } from 'react';
import { api } from '../shared/api';

type Asset = { id: string; status: string; revision: string };
const slots = [{ label: 'Video WebM', mime: 'video/webm', accept: '.webm' },
  { label: 'Phụ đề WebVTT', mime: 'text/vtt', accept: '.vtt' },
  { label: 'Bản chép lời UTF-8', mime: 'text/plain', accept: '.txt' }] as const;

export function StudioMediaForm({ accountId, versionId, revision, blockId, busy, onAttach, showAvailability = false }: {
  accountId: string; versionId: string; revision: string; blockId: string; busy: boolean;
  onAttach: (path: string, body: object) => void;
  showAvailability?: boolean;
}) {
  const [enabled, setEnabled] = useState<boolean | null>(null);
  const [files, setFiles] = useState<(File | null)[]>([null, null, null]);
  const [working, setWorking] = useState(false);
  const [message, setMessage] = useState('');
  const requestIds = useRef<string[]>([]);
  const active = useRef<AbortController | null>(null);
  useEffect(() => {
    const request = new AbortController();
    void api<{enabled: boolean}>('/studio/media/enabled', undefined, request.signal)
      .then(value => { if (!request.signal.aborted) setEnabled(value.enabled); }).catch(() => {
        if (!request.signal.aborted) { setEnabled(false); setMessage('Không kiểm tra được cấu hình tải video.'); }
      });
    return () => { request.abort(); active.current?.abort(); };
  }, [accountId]);
  async function attach() {
    if (busy || working || files.some(file => !file)) return;
    const request = new AbortController();
    active.current = request;
    setWorking(true); setMessage('');
    try {
      const ids: string[] = [];
      for (let i = 0; i < slots.length; i++) {
        const csrf = await fetch('/api/v1/auth/csrf', { credentials: 'same-origin', cache: 'no-store', signal: request.signal });
        if (!csrf.ok) throw new Error('Phiên đăng nhập không còn hợp lệ.');
        const { token } = await csrf.json() as {token: string};
        const query = new URLSearchParams({ expectedAccountId: accountId, requestId: requestIds.current[i] });
        const response = await fetch('/api/v1/studio/media?' + query, { method: 'POST', credentials: 'same-origin',
          cache: 'no-store', signal: request.signal, headers: {'X-CSRF-TOKEN': token, 'Content-Type': slots[i].mime}, body: files[i] });
        if (!response.ok) throw new Error('Không thể tải lên tệp ' + slots[i].label + ' (' + response.status + '). Kiểm tra quyền và danh sách SHA đã duyệt.');
        let asset = await response.json() as Asset;
        if (asset.status === 'PendingScan') asset = await api<Asset>('/studio/media/' + asset.id + '/scan',
          { expectedAccountId: accountId, revision: asset.revision }, request.signal);
        if (asset.status !== 'Ready') throw new Error('Tệp chưa sẵn sàng: ' + slots[i].label);
        ids.push(asset.id);
      }
      if (request.signal.aborted) return;
      setMessage('Ba tệp đã được kiểm tra. Đang gửi yêu cầu gắn vào bản nháp.');
      onAttach('/studio/courses/' + versionId + '/video/' + blockId, { expectedAccountId: accountId, revision,
        videoAssetId: ids[0], captionsAssetId: ids[1], transcriptAssetId: ids[2] });
    } catch (error) { if (!request.signal.aborted) setMessage(error instanceof Error ? error.message : 'Không thể xử lý video.'); }
    finally { if (!request.signal.aborted) setWorking(false); }
  }
  if (!enabled) return showAvailability ? <p role="status">{message || (enabled === null ? 'Đang kiểm tra cấu hình video…' :
    'Tải video cần bật DevelopmentMedia và cấu hình SHA cho video, phụ đề, bản chép lời.')}</p> : null;
  return <fieldset disabled={busy || working}><legend>Video Development</legend>
    <p>Chỉ sử dụng ba tệp EStudy hoặc fixture có SHA-256 và quyền được cấu hình trước bởi operator.</p>
    {slots.map((slot, i) => <label key={slot.mime}>{slot.label}<input type="file" accept={slot.accept} onChange={event => {
      const file = event.target.files?.[0] ?? null;
      requestIds.current[i] = crypto.randomUUID();
      setFiles(previous => previous.map((value, index) => index === i ? file : value)); setMessage('');
    }} /></label>)}
    <button type="button" disabled={files.some(file => !file)} onClick={() => void attach()}>{working ? 'Đang kiểm tra…' : 'Tải lên, kiểm tra và gắn video'}</button>
    {message && <p role="status">{message}</p>}
  </fieldset>;
}
