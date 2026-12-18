import { useRef, useState, useEffect } from 'react';
import { urlFor, type Schema } from '../../shared/api/v2';
import { Recorder } from '../../shared/media/Recorder';

import { useQuery } from '../../shared/api/useQuery';
import { Remote } from '../../shared/ui/Remote';

// V05 is an optional pronunciation guide. The sample itself stays pinned to the attempt.
export function SoundGuide({ soundId }: { soundId: string }) {
  const preferences = useQuery(
    import.meta.env.MODE === 'mock' ? 'getPreferences' : 'getStudySettings',
    {}
  );
  const sounds = useQuery(
    'listSounds',
    preferences.loading
      ? null
      : { query: { accent: preferences.value?.preferences?.accent ?? 'US' } }
  );
  return (
    <Remote data={sounds}>
      {s => {
        const sound = s.items.find(v => v.soundId === soundId);
        if (!sound) return null;
        return (
          <div className="sound-guide">
            <strong>{sound.symbol}</strong>
            <div>
              <small>
                {sound.category} · Bảng IPA {sound.accent}
              </small>
              {sound.guideVi && <p>{sound.guideVi}</p>}
            </div>
          </div>
        );
      }}
    </Remote>
  );
}

export function LessonMedia({
  block,
  attemptId,
  speaking = false,
  shortcut = true,
}: {
  block: Schema['BlockView'];
  attemptId: string;
  speaking?: boolean;
  shortcut?: boolean;
}) {
  const audio = useRef<HTMLAudioElement>(null),
    video = useRef<HTMLVideoElement>(null);
  const [slow, setSlow] = useState(false),
    [error, fail] = useState(false);
  const start = (block.startMs ?? 0) / 1000;
  const end = block.endMs === null ? null : block.endMs / 1000;
  function replay() {
    const p = audio.current ?? video.current;
    if (!p) return;
    fail(false);
    if (p.error) p.load();
    p.currentTime = start;
    p.play().catch(e => {
      if (e.name !== 'AbortError') fail(true);
    });
  }
  useEffect(() => {
    function handle(e: KeyboardEvent) {
      if (
        e.key !== 'F2' ||
        e.isComposing ||
        e.repeat ||
        e.altKey ||
        e.ctrlKey ||
        e.metaKey ||
        document.querySelector('dialog[open]')
      )
        return;
      e.preventDefault();
      replay();
    }
    if (shortcut && block.assetId) document.addEventListener('keydown', handle);
    return () => document.removeEventListener('keydown', handle);
  }, [block.assetId, start, shortcut]);
  const props = {
    controls: true,
    src: block.assetId
      ? urlFor('getAttemptAsset', { attemptId, assetId: block.assetId })
      : undefined,
    onError: () => fail(true),
    onLoadedMetadata: () => {
      const p = audio.current ?? video.current;
      if (p && start) p.currentTime = start;
    },
    onTimeUpdate: () => {
      const p = audio.current ?? video.current;
      if (p && end !== null && p.currentTime >= end && !p.paused) p.pause();
    },
    onRateChange: () =>
      setSlow((audio.current ?? video.current)?.playbackRate === 0.75),
  };
  return (
    <div className={'lesson-media' + (speaking ? ' speaking' : '')}>
      <div className="sample-player">
        {speaking && <strong>Nghe mẫu</strong>}
        {block.assetId ? (
          <>
            {block.kind === 'Video' ? (
              <video
                ref={video}
                playsInline
                {...props}
              />
            ) : (
              <audio
                ref={audio}
                aria-label="Bản mẫu"
                {...props}
              />
            )}
            <div className="play-tools">
              <button
                type="button"
                aria-label="Phát lại"
                aria-keyshortcuts={shortcut ? 'F2' : undefined}
                onClick={replay}
              >
                ↺ Phát lại {shortcut && <kbd>F2</kbd>}
              </button>
              <button
                type="button"
                aria-pressed={slow}
                onClick={() => {
                  const p = audio.current ?? video.current;
                  if (p) p.playbackRate = slow ? 1 : 0.75;
                }}
              >
                Chậm 0,75×
              </button>
            </div>
            {error && (
              <p role="alert">
                Không phát được mẫu. Kiểm tra kết nối rồi thử phát lại.
              </p>
            )}
          </>
        ) : (
          <small>Bài chưa có âm mẫu.</small>
        )}
      </div>
      {speaking && <Recorder />}
    </div>
  );
}
