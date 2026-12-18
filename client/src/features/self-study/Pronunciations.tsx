import { useRef, useState } from 'react';
import { urlFor, type Schema } from '../../shared/api/v2';
export function Pronunciations({ word }: { word: Schema['Word'] }) {
  const player = useRef<HTMLAudioElement>(null);
  const [error, fail] = useState(false);
  async function play(id: string) {
    const audio = player.current;
    if (!audio) return;
    fail(false);
    audio.src = urlFor('getDictionaryAudio', { assetId: id });
    try {
      await audio.play();
    } catch (e) {
      if (!(e instanceof DOMException && e.name === 'AbortError')) fail(true);
    }
  }
  return (
    <>
      <audio ref={player} />
      <div className="split pronunciation-row">
        {(
          [
            ['US', word.ipaUs, word.audioUsId],
            ['UK', word.ipaUk, word.audioUkId],
          ] as const
        ).map(([accent, ipa, audioId]) => (
          <div key={accent}>
            <b>{accent}</b> {ipa}
            {audioId ? (
              <button
                type="button"
                onClick={() => play(audioId)}
                aria-label={'Nghe ' + word.headword + ' giọng ' + accent}
              >
                <svg
                  viewBox="0 0 24 24"
                  width="17"
                  height="17"
                  stroke="currentColor"
                  strokeWidth="1.7"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  fill="none"
                  aria-hidden="true"
                >
                  <path d="M3 9h4l5-5v16l-5-5H3zM16 9a4 4 0 0 1 0 6M19 6a8 8 0 0 1 0 12" />
                </svg>
              </button>
            ) : (
              <small>Chưa có âm mẫu</small>
            )}
          </div>
        ))}
      </div>
      {error && (
        <p role="alert">Không phát được âm mẫu. Nhấn loa để thử lại.</p>
      )}
    </>
  );
}
