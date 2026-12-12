import { useEffect, useRef, useState } from 'react';
import { api } from '../../../../shared/api/client.ts';
import type { StudioMediaAvailability } from '../../../../shared/api/mediaContracts.ts';
import {
  audioFiles,
  uploadStudioMedia,
  videoFiles,
} from '../../../../shared/media/uploadStudioMedia.ts';

const captions = {
  label: 'Phụ đề VTT (tùy chọn)',
  formats: { vtt: 'text/vtt' },
};
const transcript = {
  label: 'Bản chép lời TXT (tùy chọn)',
  formats: { txt: 'text/plain' },
};

export function StudioMediaForm({
  accountId,
  versionId,
  revision,
  blockId,
  lessonId,
  busy,
  onAttach,
  showAvailability = false,
  kind = 'video',
  replace = false,
}: {
  accountId: string;
  versionId: string;
  revision: string;
  blockId?: string;
  lessonId?: string;
  busy: boolean;
  onAttach: (path: string, body: object) => unknown;
  showAvailability?: boolean;
  kind?: 'video' | 'audio';
  replace?: boolean;
}) {
  const [enabled, setEnabled] = useState<boolean | null>(null);
  const [files, setFiles] = useState<(File | null)[]>([null, null, null]);
  const [title, setTitle] = useState('');
  const [attribution, setAttribution] = useState('');
  const [ownsRights, setOwnsRights] = useState(false);
  const [working, setWorking] = useState(false);
  const [message, setMessage] = useState('');
  const requestIds = useRef<string[]>([]);
  const blockRequest = useRef<string | null>(null);
  const active = useRef<AbortController | null>(null);
  const primary: { label: string; formats: Record<string, string> } =
    kind === 'audio'
      ? { label: 'Âm thanh MP3, WAV hoặc WebM', formats: audioFiles }
      : { label: 'Video MP4 (H.264) hoặc WebM', formats: videoFiles };
  const uploadSlots: { label: string; formats: Record<string, string> }[] = [
    primary,
    captions,
    transcript,
  ];
  useEffect(() => {
    const request = new AbortController();
    void api<StudioMediaAvailability>(
      '/studio/media/enabled',
      undefined,
      request.signal
    )
      .then(value => {
        if (!request.signal.aborted) setEnabled(value.enabled);
      })
      .catch(() => {
        if (!request.signal.aborted) {
          setEnabled(false);
          setMessage('Không kiểm tra được cấu hình tải học liệu.');
        }
      });
    return () => {
      request.abort();
      active.current?.abort();
    };
  }, [accountId]);
  async function attach() {
    if (
      busy ||
      active.current ||
      !files[0] ||
      !ownsRights ||
      !attribution.trim() ||
      (lessonId && !title.trim())
    )
      return;
    const request = new AbortController();
    active.current = request;
    setWorking(true);
    setMessage('');
    try {
      const ids: (string | null)[] = [];
      for (let i = 0; i < uploadSlots.length; i++) {
        const file = files[i];
        ids.push(
          file
            ? await uploadStudioMedia(
                file,
                uploadSlots[i].formats,
                attribution.trim(),
                accountId,
                requestIds.current[i],
                request.signal
              )
            : null
        );
      }
      if (request.signal.aborted) return;
      setMessage('Đã kiểm tra tệp. Đang gắn vào bản nháp.');
      const coursePath = '/studio/courses/' + versionId;
      const target = lessonId
        ? coursePath +
          '/lessons/' +
          lessonId +
          '/media/' +
          (blockRequest.current ??= crypto.randomUUID())
        : coursePath + '/video/' + blockId;
      await onAttach(target, {
        expectedAccountId: accountId,
        revision,
        videoAssetId: ids[0],
        captionsAssetId: ids[1],
        transcriptAssetId: ids[2],
        kind,
        replace,
        ...(lessonId ? { title: title.trim() } : {}),
      });
      if (!request.signal.aborted) setMessage('');
    } catch (error) {
      if (!request.signal.aborted)
        setMessage(
          error instanceof Error ? error.message : 'Không thể xử lý học liệu.'
        );
    } finally {
      if (active.current === request) active.current = null;
      if (!request.signal.aborted) setWorking(false);
    }
  }
  if (!enabled)
    return showAvailability ? (
      <p role="status">
        {message ||
          (enabled === null
            ? 'Đang kiểm tra cấu hình tải học liệu…'
            : 'Tải học liệu hiện chưa bật cho bản demo này.')}
      </p>
    ) : null;
  return (
    <fieldset
      className="teacher-media-form"
      disabled={busy || working}
    >
      <legend>{primary.label}</legend>
      <p>Tối đa 16 MB cho video hoặc audio, 64 KB cho từng tệp VTT hoặc TXT.</p>
      {uploadSlots.map((slot, i) => (
        <label key={slot.label}>
          {slot.label}
          <input
            type="file"
            accept={Object.keys(slot.formats)
              .map(ext => '.' + ext)
              .join(',')}
            onChange={event => {
              const file = event.target.files?.[0] ?? null;
              requestIds.current[i] = crypto.randomUUID();
              blockRequest.current = null;
              if (i === 0 && lessonId)
                setTitle(
                  file ? file.name.replace(/\.[^.]+$/, '').slice(0, 160) : ''
                );
              setFiles(previous =>
                previous.map((value, index) => (index === i ? file : value))
              );
              setMessage('');
            }}
          />
        </label>
      ))}
      {lessonId && (
        <label>
          Tên học liệu
          <input
            required
            maxLength={160}
            value={title}
            onChange={event => {
              setTitle(event.target.value);
              blockRequest.current = null;
            }}
          />
        </label>
      )}
      <label>
        Nguồn học liệu
        <input
          maxLength={160}
          value={attribution}
          onChange={event => {
            setAttribution(event.target.value);
            requestIds.current = files.map(() => crypto.randomUUID());
            blockRequest.current = null;
          }}
        />
      </label>
      <label>
        <input
          type="checkbox"
          checked={ownsRights}
          onChange={event => setOwnsRights(event.target.checked)}
        />
        Tôi có quyền sử dụng các tệp này trong bản demo.
      </label>
      <button
        type="button"
        className="btn dark"
        disabled={
          !files[0] ||
          !ownsRights ||
          !attribution.trim() ||
          Boolean(lessonId && !title.trim())
        }
        onClick={() => void attach()}
      >
        {working
          ? 'Đang kiểm tra…'
          : replace
            ? 'Tải lên và thay thế'
            : 'Tải lên và gắn'}
      </button>
      {message && <p role="status">{message}</p>}
    </fieldset>
  );
}
