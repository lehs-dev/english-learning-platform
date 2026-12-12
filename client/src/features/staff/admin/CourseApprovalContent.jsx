import { useState } from 'react';
import { QuestionAudio } from '../../courses/session/ActivityRenderer.tsx';
import { staffStatusLabel } from '../staffStatusLabels.js';

export function CourseApprovalContent({ item, content }) {
  const sections = content.sections?.length
    ? content.sections
    : [{ id: content.id, isDefault: true, lessons: content.lessons }];
  return (
    <div className="academic-review-content">
      <p className="muted">
        Trình độ {item.level} · Phiên bản {item.versionNumber} ·{' '}
        {staffStatusLabel(item.status)}
      </p>
      {content.summary && <p>{content.summary}</p>}
      {content.objective && (
        <p className="academic-comment-text">{content.objective}</p>
      )}
      {sections.map(section => (
        <div
          className="academic-list"
          key={section.id}
        >
          {!section.isDefault && <h3>{section.title}</h3>}
          {section.objective && (
            <p className="academic-comment-text">{section.objective}</p>
          )}
          {section.lessons.map(lesson => {
            const questions = lesson.blocks.reduce(
              (count, block) => count + (block.payload.questions?.length || 0),
              0
            );
            return (
              <details key={lesson.id}>
                <summary>
                  {lesson.title}
                  {questions > 0 && (
                    <small> · {questions} câu trắc nghiệm</small>
                  )}
                </summary>
                {lesson.blocks.map(block => (
                  <ReviewBlock
                    key={block.id}
                    block={block}
                    versionId={item.courseVersionId}
                  />
                ))}
              </details>
            );
          })}
        </div>
      ))}
    </div>
  );
}

function ReviewBlock({ block, versionId }) {
  const answer = block.exercise?.answer;
  const [error, setError] = useState(false);
  const media = `/api/v1/admin/courses/${versionId}/video/${block.id}`;
  const isAudio = block.payload.mediaKind === 'audio';
  const questions = block.payload.questions;
  return (
    <div className="academic-comment">
      <h4>
        {questions
          ? 'Trắc nghiệm'
          : block.exercise
            ? 'Bài tập'
            : isAudio
              ? 'Âm thanh'
              : block.payload.hasVideo
                ? 'Video'
                : 'Bài giảng'}
      </h4>
      {(block.payload.text || block.payload.prompt) && (
        <p className="academic-comment-text">
          {block.payload.text || block.payload.prompt}
        </p>
      )}
      {block.payload.hasVideo && (
        <>
          {isAudio ? (
            <audio
              controls
              preload="metadata"
              aria-label="Âm thanh chờ duyệt"
              src={`${media}/content`}
              onError={() => setError(true)}
            />
          ) : (
            <video
              controls
              preload="metadata"
              playsInline
              src={`${media}/content`}
              onError={() => setError(true)}
            >
              {block.payload.hasCaptions !== false && (
                <track
                  src={`${media}/captions`}
                  kind="subtitles"
                  srcLang="en"
                  label="English"
                />
              )}
            </video>
          )}
          {block.payload.hasTranscript !== false && (
            <a
              href={`${media}/transcript`}
              target="_blank"
              rel="noreferrer"
            >
              Đọc bản chép lời
            </a>
          )}
          {error && <p role="alert">Học liệu hiện không sẵn sàng.</p>}
        </>
      )}
      {questions && (
        <ol className="academic-review-questions">
          {questions.map(question => {
            const key = answer?.answers?.find(
              row => row.questionId === question.id
            );
            return (
              <li key={question.id}>
                <b>{question.prompt}</b>
                {question.passage && (
                  <p className="breakable">{question.passage}</p>
                )}
                {question.audioAssetId && (
                  <QuestionAudio
                    src={`/api/v1/admin/courses/${versionId}/quiz/${block.id}/${encodeURIComponent(question.id)}/audio`}
                  />
                )}
                <ol type="A">
                  {question.options.map(option => (
                    <li
                      key={option.id}
                      className={
                        option.id === key?.optionId
                          ? 'academic-review-correct'
                          : undefined
                      }
                    >
                      {option.text}
                      {option.id === key?.optionId && (
                        <small>Đáp án đúng</small>
                      )}
                    </li>
                  ))}
                </ol>
                {key?.explanation && (
                  <p className="breakable">{key.explanation}</p>
                )}
              </li>
            );
          })}
        </ol>
      )}
      {answer?.expected && <p>Đáp án tham chiếu · {answer.expected}</p>}
      {block.exercise?.feedback && (
        <p className="breakable">{block.exercise.feedback}</p>
      )}
    </div>
  );
}
