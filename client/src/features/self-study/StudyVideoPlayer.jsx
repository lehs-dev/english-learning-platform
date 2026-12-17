import { useEffect, useRef, useState } from 'react';
import { Button } from './StudyControls.jsx';
import {
  useStudyMode,
  ModePicker,
  MaterialRunner,
  practiceModes,
} from './MaterialPractice.jsx';

function subtitleSource(video, language) {
  if (!video.customCaptions)
    return video.media.replace('.mp4', '') + '-' + language + '.vtt';
  const time = seconds => new Date(seconds * 1000).toISOString().slice(11, 23);
  const text = value =>
    value
      .replace(/\s+/g, ' ')
      .replaceAll('&', '&amp;')
      .replaceAll('<', '&lt;')
      .replaceAll('>', '&gt;');
  const cues = video.cues.map(
    cue =>
      time(cue.start) + ' --> ' + time(cue.end) + '\n' + text(cue[language])
  );
  return (
    'data:text/vtt;charset=utf-8,' +
    encodeURIComponent('WEBVTT\n\n' + cues.join('\n\n'))
  );
}

export function StudyVideoPlayer({ material, ctx }) {
  const v = material.video;
  const video = useRef(null);
  const end = useRef(null);
  const played = useRef(null);
  const [selection, setMode] = useStudyMode(ctx, 'watch');
  const [openTestMode, setOpenTestMode] = useState(null);
  const activeTest = ctx.data.sessions?.find(
    row =>
      row.activityId === material.id &&
      row.status === 'InProgress' &&
      row.intent === 'Test'
  );
  const modes = [
    ...(material.isArchived ? [] : [['watch', 'Xem video']]),
    ...practiceModes.Video.filter(([key]) => material.modes.includes(key)),
  ];
  const selected = modes.some(([key]) => key === selection)
    ? selection
    : modes[0]?.[0];
  const mode = activeTest?.mode ?? openTestMode ?? selected;
  const watching = mode === 'watch';
  const [caption, setCaption] = useState('off');
  const [captionStatus, setCaptionStatus] = useState({});
  const [cue, setCue] = useState(0);
  const [error, setError] = useState('');
  const [transcript, setTranscript] = useState(false);

  function play(index, rate = 1, onFinished) {
    const element = video.current;
    const clip = v.cues[index];
    if (!element || !clip) return;
    setCue(index);
    setError('');
    end.current = clip.end;
    played.current = onFinished;
    if (!watching) element.muted = false;
    element.currentTime = clip.start;
    element.playbackRate = rate;
    element.play().catch(() => {
      played.current = null;
      setError('Không thể phát đoạn video. Hãy thử lại.');
    });
  }

  function updateTime() {
    const element = video.current;
    if (end.current !== null && element.currentTime >= end.current) {
      element.pause();
      end.current = null;
      const finished = played.current;
      played.current = null;
      finished?.();
    }
    const index = v.cues.findIndex(
      clip =>
        element.currentTime >= clip.start && element.currentTime < clip.end
    );
    if (index >= 0) setCue(index);
  }

  useEffect(() => {
    for (const track of video.current?.textTracks ?? [])
      track.mode = caption === track.language ? 'showing' : 'disabled';
  }, [caption, watching]);
  useEffect(() => {
    const element = video.current;
    if (!element) return;
    const elements = [...element.querySelectorAll('track')];
    function mark(track, value) {
      setCaptionStatus(previous => ({ ...previous, [track.srclang]: value }));
    }
    const loaded = event => mark(event.currentTarget, 'ready');
    const failed = event => mark(event.currentTarget, 'failed');
    for (const track of elements) {
      track.addEventListener('load', loaded);
      track.addEventListener('error', failed);
      if (track.readyState === HTMLTrackElement.LOADED) mark(track, 'ready');
      if (track.readyState === HTMLTrackElement.ERROR) mark(track, 'failed');
    }
    return () => {
      element.pause();
      for (const track of elements) {
        track.removeEventListener('load', loaded);
        track.removeEventListener('error', failed);
      }
    };
  }, [v.media, watching]);

  return (
    <>
      <section className="study-card">
        <div
          className={
            watching ? 'study-video-layout' : 'study-video-layout is-listening'
          }
        >
          <div>
            <video
              ref={video}
              hidden={!watching}
              controls={watching}
              preload="metadata"
              playsInline
              src={v.media}
              onTimeUpdate={updateTime}
              onError={() =>
                setError(
                  'Video không tải được. Tệp nội bộ nằm trong public/media.'
                )
              }
            >
              {watching &&
                [
                  ['en', 'English'],
                  ['vi', 'Tiếng Việt'],
                ].map(([language, label]) => (
                  <track
                    key={language}
                    kind="subtitles"
                    srcLang={language}
                    label={label}
                    src={subtitleSource(v, language)}
                  />
                ))}
            </video>
            {error && <p role="alert">{error}</p>}
            {watching && (
              <>
                <div className="study-actions">
                  <label>
                    Phụ đề{' '}
                    <select
                      aria-label="Phụ đề"
                      value={caption}
                      onChange={event => setCaption(event.target.value)}
                    >
                      <option value="off">Tắt</option>
                      <option value="en">English</option>
                      <option value="vi">Tiếng Việt</option>
                    </select>
                  </label>
                  <Button
                    onClick={() => {
                      end.current = null;
                      video.current.currentTime = 0;
                      video.current
                        .play()
                        .catch(() => setError('Không phát được video.'));
                    }}
                  >
                    Phát từ đầu
                  </Button>
                  <Button onClick={() => play(cue)}>↺ Lặp đoạn</Button>
                </div>
                {caption !== 'off' && !captionStatus[caption] && (
                  <p role="status">Đang tải phụ đề…</p>
                )}
                {captionStatus[caption] === 'failed' && (
                  <p role="status">
                    Không tải được phụ đề. Bạn có thể xem lời thoại.
                  </p>
                )}
                <small>Video minh họa tự tạo, giọng đọc tổng hợp.</small>
              </>
            )}
            {!watching && (
              <p>
                Bài luyện phát từng đoạn. Với Học hoặc Luyện tập, đáp án hỗ trợ
                chỉ mở cho câu đang làm và câu đó nhận 0 điểm.
              </p>
            )}
          </div>
          <div>
            <h3>
              {mode === 'translate' ? 'Đoạn dịch' : 'Đoạn nghe'}{' '}
              <small>
                {mode === 'translate'
                  ? v.cues.length
                  : cue + 1 + ' / ' + v.cues.length}
              </small>
            </h3>
            {watching && (
              <Button onClick={() => setTranscript(value => !value)}>
                {transcript ? 'Ẩn lời thoại' : 'Xem lời thoại'}
              </Button>
            )}
            {v.cues.map((clip, index) => (
              <div
                key={clip.start}
                aria-current={
                  mode !== 'translate' && cue === index ? 'step' : undefined
                }
                className={
                  'study-cue ' +
                  (mode !== 'translate' && cue === index ? 'active' : '')
                }
              >
                <span className="cue-step">{index + 1}</span>
                {mode === 'translate' ? (
                  <small>
                    {clip.start}s–{clip.end}s
                  </small>
                ) : (
                  <Button onClick={() => play(index)}>
                    ▶ {clip.start}s–{clip.end}s
                  </Button>
                )}
                {watching && transcript && (
                  <>
                    <p>{clip.en}</p>
                    <small>{clip.vi}</small>
                  </>
                )}
              </div>
            ))}
          </div>
        </div>
      </section>
      <ModePicker
        modes={modes}
        mode={mode}
        disabled={Boolean(activeTest || openTestMode)}
        setMode={value => {
          setMode(value);
          setCaption('off');
          setTranscript(false);
          end.current = null;
          played.current = null;
          video.current?.pause();
        }}
      />
      {!watching && (
        <MaterialRunner
          material={material}
          {...{ mode, ctx }}
          onPlay={play}
          onTestState={open => setOpenTestMode(open ? mode : null)}
          back="/video"
        />
      )}
    </>
  );
}
