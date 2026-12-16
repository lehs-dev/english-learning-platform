import { useEffect, useRef, useState } from 'react';
import '../../styles/videoPlayback.css';
import type { VideoPlaybackDto } from '../api/mediaContracts.ts';

export type { VideoPlaybackDto } from '../api/mediaContracts.ts';

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

// Defense in depth; backend authorization is mandatory for every media GET.
export function VideoPlayback({ media }: { media: VideoPlaybackDto }) {
  const path =
    '/api/v1/sessions/' + media.sessionId + '/video/' + media.blockId;
  const isAudio = media.kind === 'audio';
  const hasCaptions =
    media.captionsUrl === path + '/captions' &&
    Boolean(media.captionAttribution?.trim());
  const hasTranscript = Boolean(
    media.transcript?.trim() && media.transcriptAttribution?.trim()
  );
  if (
    media.state !== 'Ready' ||
    !guid.test(media.sessionId) ||
    !guid.test(media.blockId) ||
    media.videoUrl !== path + '/content' ||
    !media.languageCode?.trim() ||
    !media.licenseCode?.trim() ||
    !media.attribution?.trim() ||
    (media.captionsUrl !== null && !hasCaptions) ||
    (media.transcript !== null && !hasTranscript) ||
    (!media.allowMissingCompanions && (!hasCaptions || !hasTranscript))
  ) {
    return (
      <p role="status">
        {isAudio
          ? 'Âm thanh hiện không khả dụng.'
          : 'Video hiện không khả dụng.'}
      </p>
    );
  }
  if (isAudio) return <ReadyAudio media={media} />;
  return (
    <ReadyVideo
      key={path + ':' + media.languageCode}
      media={media}
    />
  );
}

function ReadyAudio({ media }: { media: VideoPlaybackDto }) {
  const [failed, setFailed] = useState(false);
  return (
    <section
      className="video-playback"
      aria-label="Âm thanh học tập"
    >
      {failed ? (
        <p role="status">
          Không thể phát âm thanh.
          {media.transcript && ' Bạn có thể đọc bản chép lời.'}
        </p>
      ) : (
        <audio
          controls
          preload="metadata"
          aria-label="Âm thanh học tập"
          src={media.videoUrl!}
          onError={() => setFailed(true)}
        />
      )}
      <p>
        {media.licenseCode} · {media.attribution}
      </p>
      {media.transcript && (
        <details>
          <summary>Bản chép lời</summary>
          <p lang={media.languageCode!}>{media.transcript}</p>
          <p>{media.transcriptAttribution}</p>
        </details>
      )}
    </section>
  );
}

function ReadyVideo({ media }: { media: VideoPlaybackDto }) {
  const video = useRef<HTMLVideoElement>(null);
  const track = useRef<HTMLTrackElement>(null);
  const [failed, setFailed] = useState(false);
  const [playing, setPlaying] = useState(false);
  function fail() {
    video.current?.pause();
    setFailed(true);
  }
  // HTMLTrackElement errors do not bubble. Listen on the native element,
  // rather than relying on React's delegated media error handler.
  useEffect(() => {
    const element = track.current;
    const player = video.current;
    if (!player) return;
    function onFailure() {
      player?.pause();
      setFailed(true);
    }
    element?.addEventListener('error', onFailure);
    player.addEventListener('error', onFailure);
    if (element?.readyState === 3 || player.error) onFailure();
    return () => {
      element?.removeEventListener('error', onFailure);
      player.removeEventListener('error', onFailure);
    };
  }, []);
  function toggle() {
    const element = video.current;
    if (!element) return;
    if (!element.paused) element.pause();
    else void element.play().catch(fail);
  }
  return (
    <section
      className="video-playback"
      aria-label="Video học tập"
    >
      <p>
        Ngôn ngữ: {media.languageCode}
        {media.accent ? ' · Accent: ' + media.accent : ''}
      </p>
      {failed ? (
        <p role="status">
          {media.captionsUrl
            ? 'Không thể phát video hoặc tải phụ đề.'
            : 'Không thể phát video.'}
          {media.transcript && ' Bạn có thể đọc bản chép lời bên dưới.'}
        </p>
      ) : (
        <>
          <video
            ref={video}
            controls
            playsInline
            preload="metadata"
            aria-label="Video học tập"
            src={media.videoUrl!}
            onError={fail}
            onPlay={() => setPlaying(true)}
            onPause={() => setPlaying(false)}
            onEnded={() => setPlaying(false)}
          >
            {media.captionsUrl && (
              <track
                ref={track}
                kind="captions"
                src={media.captionsUrl}
                srcLang={media.languageCode!}
                label={'Phụ đề (' + media.languageCode + ')'}
                default
              />
            )}
          </video>
          <button
            type="button"
            onClick={toggle}
          >
            {playing ? 'Tạm dừng video' : 'Phát video'}
          </button>
        </>
      )}
      <p>
        Giấy phép video: {media.licenseCode} · Nguồn: {media.attribution}
      </p>
      {media.captionAttribution && (
        <p>Nguồn phụ đề: {media.captionAttribution}</p>
      )}
      {media.transcript && (
        <details open>
          <summary>Bản chép lời</summary>
          <p
            lang={media.languageCode!}
            className="video-transcript"
          >
            {media.transcript}
          </p>
          <p>Nguồn bản chép lời: {media.transcriptAttribution}</p>
        </details>
      )}
    </section>
  );
}
