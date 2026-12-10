import { useEffect, useState } from 'react';
import { api } from '../shared/api';
import { VideoPlayback, type VideoPlaybackDto } from '../shared/VideoPlayback';

export function SessionVideo({ sessionId, blockId }: { sessionId: string; blockId: string }) {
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
      void api<VideoPlaybackDto>('/sessions/' + sessionId + '/video/' + blockId, undefined, request.signal)
        .then(value => {
          if (!request.signal.aborted && value.sessionId === sessionId && value.blockId === blockId) setMedia(value);
        }).catch(() => {}).finally(() => { if (!request.signal.aborted) setLoading(false); });
    };
    load();
    window.addEventListener('focus', load);
    return () => { controller?.abort(); window.removeEventListener('focus', load); };
  }, [sessionId, blockId, attempt]);
  if (loading) return <p role="status">Đang tải video…</p>;
  return <>{media ? <VideoPlayback media={media} /> : <p role="status">Video hiện không khả dụng.</p>}
    <button type="button" onClick={() => setAttempt(value => value + 1)}>Kiểm tra lại video</button></>;
}
