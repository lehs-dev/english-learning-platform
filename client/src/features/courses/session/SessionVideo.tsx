import { useEffect, useState } from 'react';
import { api } from '../../../shared/api/client.ts';
import {
  VideoPlayback,
  type VideoPlaybackDto,
} from '../../../shared/media/VideoPlayback.tsx';

export function SessionVideo({
  sessionId,
  blockId,
}: {
  sessionId: string;
  blockId: string;
}) {
  const [media, setMedia] = useState<VideoPlaybackDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    let controller: AbortController | undefined;
    const load = () => {
      controller?.abort();
      const request = new AbortController();
      controller = request;
      setMedia(null);
      setLoading(true);
      void api<VideoPlaybackDto>(
        '/sessions/' + sessionId + '/video/' + blockId,
        undefined,
        request.signal
      )
        .then(value => {
          if (
            !request.signal.aborted &&
            value.sessionId === sessionId &&
            value.blockId === blockId &&
            value.state === 'Ready'
          ) {
            setMedia(value);
          }
        })
        .catch(() => {})
        .finally(() => {
          if (!request.signal.aborted) setLoading(false);
        });
    };
    load();
    window.addEventListener('focus', load);
    return () => {
      controller?.abort();
      window.removeEventListener('focus', load);
    };
  }, [sessionId, blockId, attempt]);
  if (loading) return <p role="status">Đang tải nội dung nghe nhìn…</p>;
  const retryLabel =
    media?.kind === 'audio'
      ? 'Tải lại âm thanh'
      : media?.kind === 'video'
        ? 'Tải lại video'
        : 'Thử tải lại';
  return (
    <>
      {media ? (
        <VideoPlayback media={media} />
      ) : (
        <p role="status">Nội dung nghe nhìn hiện không khả dụng.</p>
      )}
      <button
        type="button"
        onClick={() => setAttempt(value => value + 1)}
      >
        {retryLabel}
      </button>
    </>
  );
}
