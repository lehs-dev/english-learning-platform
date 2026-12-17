import { useEffect, useState } from 'react';
import { videoLessons } from './catalog.js';
import { slug } from './activities.js';
import { Button, Link } from './StudyControls.jsx';
import { SkillArt } from '../../shared/ui/SkillArt.jsx';
import {
  MaterialHeader,
  MaterialHistory,
  MaterialStats,
  EmptyMaterial,
  MaterialFilter,
  MaterialLink,
  matchesQuery,
  visible,
} from './MaterialCatalog.jsx';
import { ModePicker } from './MaterialPractice.jsx';
import { StudyVideoPlayer } from './StudyVideoPlayer.jsx';
import { contentDefault as authored } from './data/authoredCatalog.js';

const videoReferences = authored.videos.filter(
  row => !videoLessons.some(video => video.title === row[0])
);

export function VideoPage(ctx) {
  const { parts, data, patch, notify, params } = ctx;
  const [query, setQuery] = useState('');
  const [level, setLevel] = useState('');
  const [url, setUrl] = useState('');
  const [tab, setTab] = useState(
    params.get('tab') === 'cua-toi' ? 'mine' : 'explore'
  );
  useEffect(
    () => setTab(params.get('tab') === 'cua-toi' ? 'mine' : 'explore'),
    [params.get('tab')]
  );
  const lesson = data.materials.find(item => item.id === parts.join('/'));
  if (parts[1]) {
    if (lesson)
      return (
        <>
          <MaterialHeader
            title={lesson.title}
            kind="Video"
            back="/video"
            sub={[
              lesson.level,
              lesson.video.duration + ' giây',
              lesson.itemCount + ' đoạn',
            ]
              .filter(Boolean)
              .join(' · ')}
          />
          <StudyVideoPlayer
            material={lesson}
            ctx={ctx}
          />
        </>
      );
    const personal = parts[1].startsWith('ca-nhan-')
      ? data.videos[Number(parts[1].slice(8))]
      : null;
    const reference = videoReferences.find(row => slug(row[0]) === parts[1]);
    if (!personal && !reference) return <EmptyMaterial back="/video" />;
    return (
      <>
        <MaterialHeader
          title={reference?.[0] || 'Video cá nhân'}
          kind="Video"
          back="/video"
        />
        <section className="study-card">
          <p>Chưa có transcript và media được cấp quyền cho bài này.</p>
          {personal &&
            /^https:\/\/(www\.)?(youtube\.com|youtu\.be)\//i.test(personal) && (
              <a
                href={personal}
                target="_blank"
                rel="noreferrer"
              >
                Mở video ngoài ↗
              </a>
            )}
        </section>
      </>
    );
  }

  const ready = visible(data.materials).filter(
    item =>
      matchesQuery(item.title + ' ' + (item.topic || ''), query) &&
      (!level || item.level === level)
  );
  const references = videoReferences.filter(
    row => matchesQuery(row[0], query) && !level
  );
  function saveLink(event) {
    event.preventDefault();
    try {
      const link = new URL(url);
      if (
        link.protocol !== 'https:' ||
        !['www.youtube.com', 'youtube.com', 'youtu.be'].includes(link.hostname)
      )
        throw Error();
      patch(current => ({
        videos: [...new Set([...current.videos, link.href])],
      }));
      setUrl('');
    } catch {
      notify('Chỉ hỗ trợ liên kết HTTPS YouTube hợp lệ.');
    }
  }

  return (
    <>
      <MaterialHeader
        title="Video luyện tập"
        kind="Video"
      />
      <MaterialStats
        ctx={ctx}
        kind="Video"
      />
      <ModePicker
        modes={[
          ['explore', 'Khám phá'],
          ['mine', 'Video của tôi'],
        ]}
        mode={tab}
        setMode={setTab}
      />
      {tab === 'mine' ? (
        <section className="study-card">
          <h2>Video đã lưu</h2>
          <form
            className="study-actions"
            onSubmit={saveLink}
          >
            <input
              value={url}
              onChange={event => setUrl(event.target.value)}
              aria-label="Liên kết YouTube"
              placeholder="https://youtu.be/…"
              required
            />
            <button
              type="submit"
              className="btn study-primary"
            >
              Lưu liên kết
            </button>
          </form>
          {data.videos.map((link, index) => (
            <div
              className="study-between"
              key={link}
            >
              <Link to={'/video/ca-nhan-' + index}>{link}</Link>
              <Button
                onClick={() =>
                  patch(current => ({
                    videos: current.videos.filter(item => item !== link),
                  }))
                }
              >
                Bỏ lưu
              </Button>
            </div>
          ))}
        </section>
      ) : (
        <section className="study-card">
          <h2>Video có bài luyện</h2>
          <MaterialFilter
            {...{ query, setQuery, level, setLevel }}
            count={ready.length + references.length}
          />
          <div className="study-video-grid">
            {ready.map(item => (
              <a
                className="study-tile study-video-tile"
                href={'#/' + item.id}
                key={item.id}
              >
                <div className="study-video-cover">
                  <SkillArt kind="Video" />
                  <span>{item.video.duration} giây</span>
                </div>
                <div className="study-video-caption">
                  <span className="study-tag">{item.level || 'Tổng hợp'}</span>
                  <b>{item.title}</b>
                  <small>
                    {item.itemCount} đoạn · {item.modes.length} chế độ luyện
                  </small>
                </div>
              </a>
            ))}
          </div>
          {!ready.length && !references.length && (
            <p className="study-empty">Không có video phù hợp.</p>
          )}
          {references.length > 0 && (
            <>
              <h3>Danh mục tham khảo · chưa có media</h3>
              <div className="study-grid">
                {references.map(row => (
                  <MaterialLink
                    key={row[0]}
                    title={row[0]}
                    sub={row[1] + ' · Chưa có bài luyện'}
                    to={'/video/' + slug(row[0])}
                    kind="Video"
                  />
                ))}
              </div>
            </>
          )}
        </section>
      )}
      <MaterialHistory
        ctx={ctx}
        kind="Video"
      />
    </>
  );
}
