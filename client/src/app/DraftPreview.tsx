import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import { ActivityRenderer } from '../shared/ActivityRenderer';
import type { ActivityAnswer } from '../shared/ActivityRenderer';
import type { DraftLesson } from './types/DraftPreview/DraftLesson';
import type { PreviewTarget } from './types/DraftPreview/PreviewTarget';
import type { Simulation } from './types/DraftPreview/Simulation';

export type { PreviewTarget } from './types/DraftPreview/PreviewTarget';

export function DraftPreview({
  target,
  onClose,
  onUnauthorized,
}: {
  target: PreviewTarget;
  onClose: () => void;
  onUnauthorized: () => void;
}) {
  const [lesson, setLesson] = useState<DraftLesson | null>(null);
  const [error, setError] = useState('');
  const [blocked, setBlocked] = useState(false);
  const requestScope = useRef<AbortController | null>(null);
  const path = `/studio/courses/${target.courseId}/lessons/${target.lessonId}/preview`;
  useEffect(() => {
    const controller = new AbortController();
    requestScope.current = controller;
    setLesson(null);
    setError('');
    setBlocked(false);
    void api<DraftLesson>(
      path + '?revision=' + encodeURIComponent(target.revision),
      undefined,
      controller.signal
    )
      .then(value => {
        if (!controller.signal.aborted) setLesson(value);
      })
      .catch(e => {
        if (controller.signal.aborted) return;
        if (e instanceof ApiError && e.status === 401) onUnauthorized();
        else
          setError(e instanceof Error ? e.message : 'Không tải được preview.');
      });
    return () => controller.abort();
  }, [path, target.revision, onUnauthorized]);
  const submit = async (exerciseId: string, answer: ActivityAnswer) => {
    const signal = requestScope.current?.signal;
    if (!signal || signal.aborted) throw new Error('Preview đã đóng.');
    try {
      const result = await api<Simulation>(
        path + '/exercises/' + exerciseId + '/submit',
        { revision: target.revision, answer },
        signal
      );
      if (signal.aborted) throw new Error('Preview đã đóng.');
      if (!result.simulated || result.exerciseId !== exerciseId)
        throw new Error('Kết quả preview không hợp lệ.');
      return result;
    } catch (e) {
      if (signal.aborted) throw e;
      if (e instanceof ApiError && e.status === 401) onUnauthorized();
      if (e instanceof ApiError && [403, 404, 409].includes(e.status)) {
        setBlocked(true);
        setError(
          'Preview không còn khả dụng. Quay lại Studio và làm mới dữ liệu.'
        );
      }
      throw e;
    }
  };
  return (
    <section
      className="panel"
      aria-label="Preview bản nháp"
    >
      <button
        type="button"
        className="secondary"
        onClick={onClose}
      >
        ← Quay lại Studio
      </button>
      <h2>Preview bản nháp{lesson ? ': ' + lesson.title : ''}</h2>
      <p className="notice">
        Chế độ mô phỏng · Không lưu tiến độ, lượt trả lời hoặc XP.
      </p>
      {error && <p role="alert">{error}</p>}
      {!lesson && !error && <p role="status">Đang tải preview…</p>}
      {lesson && !blocked && (
        <ol>
          {lesson.activities.map(a => (
            <li key={a.id}>
              <ActivityRenderer
                activity={a}
                onSubmit={submit}
                questionAudioUrl={questionId =>
                  `/api/v1${path}/quiz/${a.id}/${encodeURIComponent(questionId)}/audio?revision=${target.revision}`
                }
              />
              {a.media?.kind === 'audio' && (
                <audio
                  controls
                  preload="metadata"
                  aria-label="Âm thanh bản nháp"
                  src={`/api/v1/studio/media/${a.media.videoAssetId}/content`}
                />
              )}
              {a.media && a.media.kind !== 'audio' && (
                <video
                  controls
                  preload="metadata"
                  playsInline
                  src={`/api/v1/studio/media/${a.media.videoAssetId}/content`}
                >
                  {a.media.captionsAssetId && (
                    <track
                      src={`/api/v1/studio/media/${a.media.captionsAssetId}/content`}
                      kind="subtitles"
                      srcLang="en"
                      label="English"
                    />
                  )}
                </video>
              )}
              {a.media?.transcriptAssetId && (
                <a
                  href={`/api/v1/studio/media/${a.media.transcriptAssetId}/content`}
                  target="_blank"
                  rel="noreferrer"
                >
                  Đọc bản chép lời
                </a>
              )}
            </li>
          ))}
        </ol>
      )}
    </section>
  );
}
