import { LearningActivities } from './LearningActivities';
import { LearningResult } from './CompletionResult';
import { ProgressPageView } from './ProgressPage';
import { useCallback, useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { AuthModal, AuthPage, authErrorMessage } from './AuthPage';
import { DictionaryPage } from './DictionaryPage';
import { LearningProfilePage } from './LearningProfilePage';
import { AdminReviewQueue } from './AdminReviewQueue';
import { AdminMfaPage } from './AdminMfaPage';
import { CourseFeedbackPanel, OwnReportsPanel } from './CourseFeedbackPanel';
import { ReportModerationPage } from './ReportModerationPage';
import { TeacherCourseScopePage } from './TeacherCourseScopePage';
import {
  TeacherAnalyticsPage,
  TeacherAnalyticsSealPage,
} from './TeacherAnalyticsPage';
import { AdminAnalyticsPage } from './AdminAnalyticsPage';
import {
  ScoringPoliciesPage,
  ScoringOverrideForm,
} from './ScoringPoliciesPage';
import { GovernancePage } from './GovernancePage';
import { EngagementModerationPage } from './EngagementModerationPage';
import { AdminTakedownPage } from './AdminTakedownPage';
import { RoleInventoryPage } from './RoleInventoryPage';
import { TeacherOfferings, GuidedRelationships } from './TeacherGuidancePage';
import {
  TeacherDiscovery,
  TeacherProfileEditor,
  TeacherProfileReview,
} from './TeacherProfilesPage';
import {
  TeacherWorkspacePage,
  TeacherRecoveryConfirmPage,
} from './TeacherPartnershipPage';
import {
  TeacherApplicationSettings,
  TeacherApplicationQueue,
} from './TeacherApplicationPage';
import { VocabularyPage } from './VocabularyPage';
import {
  isVocabularyCollectionsPath,
  VocabularyCollectionPage,
  vocabularyCollectionsPath,
} from './VocabularyCollectionPage';
import {
  GrammarPage,
  grammarPath,
  grammarVersionPath,
  isGrammarPath,
} from './GrammarPage';
import {
  CurriculumPage,
  curriculumPath,
  isCurriculumDetailLocation,
  isCurriculumPath,
} from './CurriculumPage';
import { LearningLink } from './LearningLink';
import { LearnerHomePage, learnerHomePath } from './LearnerHomePage';
import { GuestLanding } from './GuestLanding';
import { LeaderboardPage, leaderboardPath } from './LeaderboardPage';
import { DueReviewPage } from './DueReviewPage';
import type { ProfileView } from './LearningProfilePage';
import type { LoginInput, ModalMode } from './AuthPage';
import { StudioMediaForm } from './StudioMediaForm';
import { api, ApiError } from '../shared/api';
import type { ActivityAnswer } from '../shared/ActivityRenderer';
import { DraftPreview } from './DraftPreview';
import type { PreviewTarget } from './DraftPreview';
import type {
  Actor,
  AnswerResult,
  AssistanceResult,
  Course,
  CourseLesson,
  CourseSection,
  CatalogItem,
  CatalogPage,
  CoursePreview,
  Enrollment,
  Session,
  SessionActivity,
  SessionMode,
} from '../shared/api';
import type { LearningHistory } from './types/App/LearningHistory';
import type { Space } from './types/App/Space';

const progressPath = '/learn/progress';
const vocabularyPath = '/learn/vocabulary';
const dictionaryPath = '/learn/dictionary';
const learningLocation = () => {
  const { pathname, search, hash } = window.location;
  if (isCurriculumPath(pathname)) return pathname + search + hash;
  if (
    isVocabularyCollectionsPath(pathname) ||
    isGrammarPath(pathname) ||
    pathname === leaderboardPath ||
    pathname === learnerHomePath
  )
    return pathname + search;
  return pathname;
};
function isGrammarVersionLocation(
  value: unknown,
  versionId: string
): value is string {
  if (typeof value !== 'string') return false;
  const path = grammarVersionPath(versionId).toLowerCase();
  return (
    value.toLowerCase() === path || value.toLowerCase().startsWith(path + '?')
  );
}
const statuses: Record<string, string> = {
  Draft: 'Bản nháp',
  InReview: 'Chờ duyệt',
  ChangesRequested: 'Cần chỉnh sửa',
  Approved: 'Đã duyệt',
  Published: 'Đã xuất bản',
};
const topics = [
  { slug: 'grammar', name: 'Grammar' },
  { slug: 'vocabulary', name: 'Vocabulary' },
  { slug: 'speaking', name: 'Speaking' },
  { slug: 'listening', name: 'Listening' },
  { slug: 'reading', name: 'Reading' },
  { slug: 'writing', name: 'Writing' },
  { slug: 'pronunciation', name: 'Pronunciation' },
  { slug: 'travel', name: 'Travel' },
];
const message = (e: unknown) =>
  e instanceof Error ? e.message : 'Có lỗi xảy ra.';
export function App() {
  switch (window.location.pathname) {
    case '/confirm-email':
      return <AuthPage mode="confirm-email" />;
    case '/teacher-recovery-email':
      return <TeacherRecoveryConfirmPage />;
    case '/reset-password':
      return <AuthPage mode="reset-password" />;
    default:
      return <Workspace />;
  }
}
const exerciseLabel = (type: string) =>
  type === 'mcq'
    ? 'Trắc nghiệm'
    : type === 'fill-blank'
      ? 'Điền khuyết'
      : type === 'typing'
        ? 'Gõ đáp án'
        : type;
const lessonInstruction = (l: CourseLesson) => {
  const b = (l.blocks ?? []).find(x => x.type === 'Instruction');
  return typeof b?.payload?.text === 'string' ? b.payload.text : '';
};
function AddExerciseForm({
  course,
  lesson,
  busy,
  mutate,
}: {
  course: Course;
  lesson: CourseLesson;
  busy: boolean;
  mutate: (path: string, body: object) => void;
}) {
  const [type, setType] = useState('mcq');
  const [options, setOptions] = useState([
    { id: crypto.randomUUID(), text: '' },
    { id: crypto.randomUUID(), text: '' },
  ]);
  const [correctId, setCorrectId] = useState(options[0].id);
  const submit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const promptText = String(f.get('prompt') ?? '');
    const feedback = String(f.get('feedback') ?? '') || null;
    const hint = String(f.get('hint') ?? '') || null;
    const maxPoints = Number(f.get('maxPoints') ?? 1) || 1;
    const required = f.get('required') === 'on';
    let prompt: object;
    let answer: object;
    if (type === 'mcq') {
      prompt = {
        prompt: promptText,
        options: options.map(o => ({ id: o.id, text: o.text })),
      };
      answer = { correctOptionIds: [correctId] };
    } else if (type === 'fill-blank') {
      prompt = { prompt: promptText };
      answer = {
        acceptedAnswers: String(f.get('answers') ?? '')
          .split('\n')
          .map(line =>
            line
              .split(',')
              .map(s => s.trim())
              .filter(Boolean)
          ),
      };
    } else {
      prompt = { prompt: promptText };
      answer = { expected: String(f.get('expected') ?? '') };
    }
    mutate(`/studio/courses/${course.id}/lessons/${lesson.id}/exercises`, {
      revision: course.revision,
      type,
      prompt,
      answer,
      feedback,
      maxPoints,
      required,
      hint,
    });
  };
  return (
    <form onSubmit={submit}>
      <label>
        Loại exercise
        <select
          value={type}
          onChange={e => setType(e.target.value)}
        >
          <option value="mcq">Trắc nghiệm</option>
          <option value="fill-blank">Điền khuyết</option>
          <option value="typing">Gõ đáp án</option>
        </select>
      </label>
      <label>
        Câu hỏi
        <textarea
          name="prompt"
          required
          maxLength={4000}
          placeholder={
            type === 'fill-blank' ? 'Viết ___ ở chỗ cần điền.' : 'Nhập câu hỏi'
          }
        />
      </label>
      {type === 'mcq' && (
        <fieldset>
          <legend>Lựa chọn (đánh dấu đáp án đúng)</legend>
          {options.map(o => (
            <label key={o.id}>
              <input
                type="radio"
                name="correct"
                checked={correctId === o.id}
                onChange={() => setCorrectId(o.id)}
              />
              <input
                value={o.text}
                required
                maxLength={1000}
                placeholder="Nội dung lựa chọn"
                onChange={e =>
                  setOptions(prev =>
                    prev.map(p =>
                      p.id === o.id ? { ...p, text: e.target.value } : p
                    )
                  )
                }
              />
            </label>
          ))}
          <button
            type="button"
            className="secondary"
            onClick={() =>
              setOptions(prev => [
                ...prev,
                { id: crypto.randomUUID(), text: '' },
              ])
            }
          >
            Thêm lựa chọn
          </button>
        </fieldset>
      )}
      {type === 'fill-blank' && (
        <label>
          Đáp án chấp nhận (mỗi dòng một chỗ trống, nhiều đáp án cách nhau bằng
          dấu phẩy)
          <textarea
            name="answers"
            required
            placeholder={'sat, sits'}
          />
        </label>
      )}
      {type === 'typing' && (
        <label>
          Đáp án mẫu
          <textarea
            name="expected"
            required
            maxLength={4000}
          />
        </label>
      )}
      <label>
        Gợi ý (tùy chọn)
        <textarea
          name="hint"
          maxLength={2000}
        />
      </label>
      <label>
        Phản hồi (tùy chọn)
        <textarea
          name="feedback"
          maxLength={2000}
        />
      </label>
      <label>
        Điểm tối đa
        <input
          name="maxPoints"
          type="number"
          min={1}
          max={100}
          defaultValue={1}
        />
      </label>
      <label>
        <input
          name="required"
          type="checkbox"
          defaultChecked
        />{' '}
        Bắt buộc (tính vào hoàn thành/điểm)
      </label>
      <button disabled={busy}>Thêm exercise</button>
    </form>
  );
}
function LessonBlocks({
  course,
  lesson,
  editable,
  busy,
  mutate,
  onPreview,
  mediaAccountId,
}: {
  course: Course;
  lesson: CourseLesson;
  mediaAccountId?: string;
  editable: boolean;
  busy: boolean;
  mutate: (path: string, body: object) => void;
  onPreview?: (target: PreviewTarget) => void;
}) {
  return (
    <>
      <ol>
        {(lesson.blocks ?? []).map(b => (
          <li
            key={b.id}
            data-block-id={b.id}
            data-block-type={b.type}
          >
            {b.type === 'Instruction' ? (
              <p className="breakable">{String(b.payload?.text ?? '')}</p>
            ) : (
              <div>
                <span className="tag">
                  {exerciseLabel(b.exercise?.type ?? '')} ·{' '}
                  {b.exercise?.maxPoints} điểm
                  {b.exercise?.required ? '' : ' · không bắt buộc'}
                </span>
                <p className="breakable">{String(b.payload?.prompt ?? '')}</p>
                {Array.isArray(b.payload?.options) && (
                  <ol>
                    {b.payload.options.map(
                      (o: { id: string; text: string }) => (
                        <li key={o.id}>
                          {o.text}
                          {b.exercise &&
                          Array.isArray(b.exercise.answer?.correctOptionIds) &&
                          b.exercise.answer.correctOptionIds.includes(o.id)
                            ? ' ✓'
                            : ''}
                        </li>
                      )
                    )}
                  </ol>
                )}
                {b.exercise && (
                  <p className="muted">
                    Đáp án (chỉ creator thấy):{' '}
                    {b.exercise.type === 'mcq'
                      ? Array.isArray(b.payload?.options)
                        ? b.payload.options
                            .filter((o: { id: string }) =>
                              b.exercise!.answer?.correctOptionIds?.includes(
                                o.id
                              )
                            )
                            .map((o: { text: string }) => o.text)
                            .join(', ')
                        : ''
                      : b.exercise.type === 'fill-blank'
                        ? (b.exercise.answer?.acceptedAnswers ?? [])
                            .map((a: string[]) => a.join(' / '))
                            .join(' | ')
                        : (b.exercise.answer?.expected ?? '')}
                  </p>
                )}
                {b.exercise?.feedback && (
                  <p className="muted">Phản hồi: {b.exercise.feedback}</p>
                )}
              </div>
            )}
            {b.type === 'Instruction' && b.payload?.hasVideo && (
              <p role="status">Đã gắn video có phụ đề và bản chép lời.</p>
            )}
            {editable &&
              mediaAccountId &&
              b.type === 'Instruction' &&
              !b.payload?.hasVideo && (
                <StudioMediaForm
                  key={mediaAccountId + ':' + course.revision + ':' + b.id}
                  accountId={mediaAccountId}
                  versionId={course.id}
                  revision={course.revision}
                  blockId={b.id}
                  busy={busy}
                  onAttach={mutate}
                />
              )}
          </li>
        ))}
      </ol>
      {editable && onPreview && (
        <button
          type="button"
          className="secondary"
          disabled={busy}
          onClick={() =>
            onPreview({
              courseId: course.id,
              lessonId: lesson.id,
              revision: course.revision,
            })
          }
        >
          Xem trước như learner
        </button>
      )}
      {editable && (
        <>
          <AddExerciseForm
            course={course}
            lesson={lesson}
            busy={busy}
            mutate={mutate}
          />
          <form
            onSubmit={e => {
              e.preventDefault();
              const form = new FormData(e.currentTarget);
              mutate(
                `/studio/courses/${course.id}/lessons/${lesson.id}/instruction-blocks`,
                {
                  revision: course.revision,
                  text: form.get('text'),
                  requiresAcknowledgment: form.has('requiresAcknowledgment'),
                }
              );
            }}
          >
            <label>
              Đoạn text mới
              <textarea
                name="text"
                required
                maxLength={4000}
              />
            </label>
            <label>
              <input
                type="checkbox"
                name="requiresAcknowledgment"
              />{' '}
              Yêu cầu xác nhận đã đọc
            </label>
            <button disabled={busy}>Thêm đoạn text</button>
          </form>
        </>
      )}
    </>
  );
}
function CourseSections({
  course,
  busy,
  mutate,
  onPreview,
  scoringAccountId,
  mediaAccountId,
}: {
  course: Course;
  busy: boolean;
  mutate: (path: string, body: object) => void;
  onPreview?: (target: PreviewTarget) => void;
  scoringAccountId?: string;
  mediaAccountId?: string;
}) {
  const editable = ['Draft', 'ChangesRequested'].includes(course.status);
  const moveItem = (
    list: { id: string }[],
    index: number,
    delta: number,
    url: string
  ) => {
    const next = [...list];
    const [item] = next.splice(index, 1);
    next.splice(index + delta, 0, item);
    mutate(url, { revision: course.revision, ids: next.map(i => i.id) });
  };
  return (
    <>
      {editable && scoringAccountId && (
        <ScoringOverrideForm
          key={course.revision}
          label="Ngưỡng đạt khóa học (%)"
          value={course.passThresholdOverride}
          busy={busy}
          onSave={value =>
            mutate(`/studio/courses/${course.id}/scoring`, {
              expectedAccountId: scoringAccountId,
              revision: course.revision,
              passThreshold: value,
            })
          }
        />
      )}
      {(course.sections ?? []).map((s: CourseSection, si: number) => (
        <section key={s.id}>
          <h4>
            {s.position}. {s.title}
            {s.isDefault ? ' (mặc định)' : ''}
          </h4>
          {s.objective && <p className="breakable">{s.objective}</p>}
          <ol>
            {s.lessons.map((l, li) => (
              <li key={l.id}>
                <strong>{l.title}</strong>
                <LessonBlocks
                  course={course}
                  lesson={l}
                  editable={editable}
                  busy={busy}
                  mutate={mutate}
                  onPreview={onPreview}
                  mediaAccountId={mediaAccountId}
                />
                {editable && scoringAccountId && (
                  <ScoringOverrideForm
                    key={course.revision + ':' + l.id}
                    label="Ngưỡng đạt bài học (%)"
                    value={l.passThresholdOverride}
                    busy={busy}
                    onSave={value =>
                      mutate(
                        `/studio/courses/${course.id}/lessons/${l.id}/scoring`,
                        {
                          expectedAccountId: scoringAccountId,
                          revision: course.revision,
                          passThreshold: value,
                        }
                      )
                    }
                  />
                )}
                {editable && (
                  <div className="actions">
                    <button
                      type="button"
                      className="secondary"
                      disabled={busy || li === 0}
                      onClick={() =>
                        moveItem(
                          s.lessons,
                          li,
                          -1,
                          `/studio/courses/${course.id}/sections/${s.id}/lessons/reorder`
                        )
                      }
                    >
                      Bài lên ↑
                    </button>
                    <button
                      type="button"
                      className="secondary"
                      disabled={busy || li === s.lessons.length - 1}
                      onClick={() =>
                        moveItem(
                          s.lessons,
                          li,
                          1,
                          `/studio/courses/${course.id}/sections/${s.id}/lessons/reorder`
                        )
                      }
                    >
                      Bài xuống ↓
                    </button>
                    <label>
                      Chuyển sang section
                      <select
                        disabled={busy}
                        defaultValue=""
                        onChange={e => {
                          if (e.target.value)
                            mutate(
                              `/studio/courses/${course.id}/lessons/${l.id}/move`,
                              {
                                revision: course.revision,
                                sectionId: e.target.value,
                              }
                            );
                        }}
                      >
                        <option value="">Chọn section…</option>
                        {course.sections
                          .filter(o => o.id !== s.id)
                          .map(o => (
                            <option
                              key={o.id}
                              value={o.id}
                            >
                              {o.title}
                            </option>
                          ))}
                      </select>
                    </label>
                  </div>
                )}
                {editable && (
                  <form
                    onSubmit={e => {
                      e.preventDefault();
                      const f = new FormData(e.currentTarget);
                      mutate(
                        `/studio/courses/${course.id}/lessons/${l.id}/edit`,
                        {
                          revision: course.revision,
                          title: f.get('title'),
                          instruction: f.get('instruction'),
                        }
                      );
                    }}
                  >
                    <label>
                      Tên bài
                      <input
                        name="title"
                        required
                        maxLength={160}
                        defaultValue={l.title}
                      />
                    </label>
                    <label>
                      Nội dung
                      <textarea
                        name="instruction"
                        required
                        maxLength={4000}
                        defaultValue={lessonInstruction(l)}
                      />
                    </label>
                    <button disabled={busy}>Lưu bài</button>
                  </form>
                )}
              </li>
            ))}
          </ol>
          {editable && (
            <>
              <form
                onSubmit={e => {
                  e.preventDefault();
                  const f = new FormData(e.currentTarget);
                  mutate(`/studio/courses/${course.id}/lessons`, {
                    revision: course.revision,
                    title: f.get('title'),
                    instruction: f.get('instruction'),
                    sectionId: s.id,
                  });
                }}
              >
                <label>
                  Tên bài
                  <input
                    name="title"
                    required
                    maxLength={160}
                  />
                </label>
                <label>
                  Nội dung
                  <textarea
                    name="instruction"
                    required
                    maxLength={4000}
                  />
                </label>
                <button disabled={busy}>Thêm bài vào section này</button>
              </form>
              <form
                onSubmit={e => {
                  e.preventDefault();
                  const f = new FormData(e.currentTarget);
                  mutate(
                    `/studio/courses/${course.id}/sections/${s.id}/rename`,
                    {
                      revision: course.revision,
                      title: f.get('title'),
                      objective: f.get('objective') || null,
                    }
                  );
                }}
              >
                <label>
                  Tên section
                  <input
                    name="title"
                    required
                    maxLength={160}
                    defaultValue={s.title}
                  />
                </label>
                <label>
                  Mục tiêu
                  <textarea
                    name="objective"
                    maxLength={1000}
                    defaultValue={s.objective ?? ''}
                  />
                </label>
                <button disabled={busy}>Đổi tên section</button>
              </form>
              <div className="actions">
                <button
                  type="button"
                  className="secondary"
                  disabled={busy || si === 0}
                  onClick={() =>
                    moveItem(
                      course.sections,
                      si,
                      -1,
                      `/studio/courses/${course.id}/sections/reorder`
                    )
                  }
                >
                  Section lên ↑
                </button>
                <button
                  type="button"
                  className="secondary"
                  disabled={busy || si === course.sections.length - 1}
                  onClick={() =>
                    moveItem(
                      course.sections,
                      si,
                      1,
                      `/studio/courses/${course.id}/sections/reorder`
                    )
                  }
                >
                  Section xuống ↓
                </button>
              </div>
            </>
          )}
        </section>
      ))}
      {editable && (
        <form
          onSubmit={e => {
            e.preventDefault();
            const f = new FormData(e.currentTarget);
            mutate(`/studio/courses/${course.id}/sections`, {
              revision: course.revision,
              title: f.get('title'),
              objective: f.get('objective') || null,
            });
          }}
        >
          <label>
            Tên section mới
            <input
              name="title"
              required
              maxLength={160}
            />
          </label>
          <label>
            Mục tiêu
            <textarea
              name="objective"
              maxLength={1000}
            />
          </label>
          <button disabled={busy}>Thêm section</button>
        </form>
      )}
    </>
  );
}
function Workspace() {
  const [authMode, setAuthMode] = useState<ModalMode | null>(() => {
    const route = window.location.pathname.slice(1);
    return route === 'teacher-login' ||
      route === 'login' ||
      route === 'register' ||
      route === 'forgot-password' ||
      route === 'resend-confirmation'
      ? route
      : null;
  });
  const closeAuth = () => {
    setAuthMode(null);
    if (
      [
        '/teacher-login',
        '/login',
        '/register',
        '/forgot-password',
        '/resend-confirmation',
      ].includes(window.location.pathname)
    )
      window.history.replaceState(null, '', '/');
  };
  // A form can unmount while fetch is still able to apply Set-Cookie. Never
  // abort/release this lock on modal close; the workspace serializes logins.
  const loginInFlight = useRef(false);
  const [loginPending, setLoginPending] = useState(false);
  const [loginError, setLoginError] = useState('');
  const [actor, setActor] = useState<Actor | null>(null);
  const [profile, setProfile] = useState<ProfileView | null>(null);
  const [profileError, setProfileError] = useState('');
  const [settings, setSettings] = useState(false);
  const [browseAccount, setBrowseAccount] = useState<string | null>(null);
  const profileGeneration = useRef(0);
  const [profileEpoch, setProfileEpoch] = useState(0);
  const [space, setSpace] = useState<Space>('learn');
  const [draftPreview, setDraftPreview] = useState<PreviewTarget | null>(null);
  const [catalog, setCatalog] = useState<CatalogItem[]>([]);
  const [catalogTotal, setCatalogTotal] = useState(0);
  const [catalogPages, setCatalogPages] = useState(0);
  const [catalogPage, setCatalogPage] = useState(1);
  const [levelFilter, setLevelFilter] = useState('');
  const [topicFilter, setTopicFilter] = useState('');
  const [catalogError, setCatalogError] = useState('');
  const [searchInput, setSearchInput] = useState('');
  const [search, setSearch] = useState('');
  const [preview, setPreview] = useState<CoursePreview | null>(null);
  const [learnPath, setLearnPath] = useState(learningLocation);
  const [homeRefresh, setHomeRefresh] = useState(0);
  const showHome =
    space === 'learn' && learnPath.split('?')[0] === learnerHomePath;
  const showProgress = space === 'learn' && learnPath === progressPath;
  const showVocabulary =
    space === 'learn' && !!actor && learnPath === vocabularyPath;
  const showVocabularyCollections =
    space === 'learn' && !!actor && isVocabularyCollectionsPath(learnPath);
  const showGrammar = space === 'learn' && isGrammarPath(learnPath);
  const showCurriculum = space === 'learn' && isCurriculumPath(learnPath);
  const showDictionary =
    space === 'learn' && !!actor && learnPath === dictionaryPath;
  const showLeaderboard =
    space === 'learn' && learnPath.split('?')[0] === leaderboardPath;
  const showCatalog =
    !showHome &&
    !showProgress &&
    !showVocabulary &&
    !showVocabularyCollections &&
    !showGrammar &&
    !showCurriculum &&
    !showDictionary &&
    !showLeaderboard;
  const navigateLearning = useCallback(
    (path: string, replace = false, state: LearningHistory | null = null) => {
      if (learningLocation() !== path) {
        if (replace) window.history.replaceState(state, '', path);
        else window.history.pushState(state, '', path);
      }
      setLearnPath(path);
    },
    []
  );
  const [session, setSession] = useState<Session | null>(null);
  const sessionGeneration = useRef(0);
  const sessionOwner = useRef<string | undefined>(undefined);
  const sessionWrite = useRef(false);
  const [sessionBusy, setSessionBusy] = useState(false);
  const [sessionError, setSessionError] = useState('');
  const authChannel = useRef<BroadcastChannel | null>(null);
  const currentActorId = useRef<string | undefined>(undefined);
  const sessionIntent = useRef<{ payload: string; key: string } | null>(null);
  const clearLearning = useCallback(() => {
    sessionGeneration.current++;
    sessionWrite.current = false;
    sessionOwner.current = undefined;
    sessionIntent.current = null;
    setSession(null);
    setSessionBusy(false);
    setSessionError('');
  }, []);
  const closeLearning = useCallback(() => {
    clearLearning();
    if (window.location.pathname.startsWith('/learn/session/'))
      navigateLearning('/', true);
  }, [clearLearning, navigateLearning]);
  useEffect(() => {
    const onPop = () => {
      clearLearning();
      setLearnPath(learningLocation());
      setSpace('learn');
      setSettings(false);
      setDraftPreview(null);
      setModeConflict(null);
    };
    window.addEventListener('popstate', onPop);
    return () => window.removeEventListener('popstate', onPop);
  }, [clearLearning]);
  const [modeConflict, setModeConflict] = useState<{
    enrollmentId: string;
    lessonId: string;
    requestedMode: SessionMode;
    existingMode: SessionMode;
  } | null>(null);
  // Key ổn định theo từng thao tác bắt đầu: thử lại sau lỗi phản hồi
  // dùng lại đúng key cũ để không bỏ phiên vừa commit; thao tác thành
  // công xong thì xóa để lần bắt đầu có chủ ý sau dùng key mới.
  const sessionKeys = useRef(new Map<string, string>());
  const modeLabels: Record<string, string> = {
    Study: 'Học',
    Practice: 'Luyện tập',
    Test: 'Kiểm tra',
  };
  const modeLabel = (mode: string) => modeLabels[mode] ?? mode;
  const [enrollments, setEnrollments] = useState<Enrollment[]>([]);
  const [enrollmentsLoading, setEnrollmentsLoading] = useState(false);
  const [enrollmentsError, setEnrollmentsError] = useState('');
  const [courses, setCourses] = useState<Course[]>([]);
  const [adminRefresh, setAdminRefresh] = useState(0);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(false);
  const [selectedTopics, setSelectedTopics] = useState<string[]>([]);
  const toggleTopic = (slug: string) =>
    setSelectedTopics(prev =>
      prev.includes(slug)
        ? prev.filter(t => t !== slug)
        : prev.length >= 3
          ? prev
          : [...prev, slug]
    );
  // Chỉ request catalog mới nhất được cập nhật state: đổi Level nhanh sẽ
  // hủy request cũ (AbortController) và request cũ về sau cũng bị bỏ qua.
  const latestCatalog = useRef(0);
  const catalogAbort = useRef<AbortController | null>(null);
  const latestRefresh = useRef(0);
  const latestActor = useRef(0);
  const cloneRequest = useRef<AbortController | null>(null);
  const [cloning, setCloning] = useState(false);
  // Chủ đề đã chọn thuộc về tài khoản đang đăng nhập: đổi tài khoản thì
  // reset, để tài khoản mới không gửi nhầm chủ đề của tài khoản cũ.
  const actorId = actor?.id;
  const isTeacher = actor?.accountKind === 'Teacher';
  const currentProfile = profile?.accountId === actorId ? profile : null;
  const profileReady = !!currentProfile?.profile;
  // First login suggests onboarding; explicit catalog navigation remains available.
  const showProfile =
    !isTeacher &&
    space === 'learn' &&
    !!actor &&
    (settings || (!profileReady && browseAccount !== actorId));
  useEffect(() => {
    setSelectedTopics([]);
    setDraftPreview(null);
    setModeConflict(null);
    sessionKeys.current.clear();
  }, [actorId]);
  // Cùng nguyên tắc cho danh sách đã đăng ký: một GET về muộn sau khi
  // POST ghi danh thành công không được ghi đè danh sách mới hơn.
  const latestEnrollments = useRef(0);
  useEffect(() => {
    if (!actor?.permissions.includes('content.create')) setDraftPreview(null);
  }, [actor]);
  const has = (p: string) => actor?.permissions.includes(p) ?? false;
  const clearSession = useCallback(() => {
    // Invalidate outstanding private reads before clearing their results.
    latestActor.current++;
    profileGeneration.current++;
    setProfile(null);
    setProfileError('');
    setSettings(false);
    setBrowseAccount(null);
    setProfileEpoch(v => v + 1);
    latestRefresh.current++;
    latestEnrollments.current++;
    cloneRequest.current?.abort();
    cloneRequest.current = null;
    setCloning(false);
    closeLearning();
    setDraftPreview(null);
    setModeConflict(null);
    sessionKeys.current.clear();
    currentActorId.current = undefined;
    setActor(null);
    setCourses([]);
    setEnrollments([]);
    setSelectedTopics([]);
    setEnrollmentsLoading(false);
    setEnrollmentsError('');
    setLoading(false);
    setError('');
    setNotice('');
    setSpace('learn');
  }, [closeLearning]);
  const refreshActor = useCallback(async () => {
    const id = ++latestActor.current;
    try {
      const current = await api<Actor>('/auth/me');
      if (id === latestActor.current) {
        if (currentActorId.current && currentActorId.current !== current.id)
          clearSession();
        if (
          current.accountKind === 'Teacher' &&
          currentActorId.current !== current.id
        )
          setSpace('teacher');
        currentActorId.current = current.id;
        setActor(current);
      }
    } catch (e) {
      if (id !== latestActor.current) return;
      if (e instanceof ApiError && e.status === 401) {
        clearSession();
      } else setError(message(e));
    }
  }, [clearSession]);
  useEffect(() => {
    void refreshActor();
  }, [refreshActor]);
  useEffect(() => {
    const channel =
      typeof BroadcastChannel !== 'undefined'
        ? new BroadcastChannel('estudy-auth')
        : null;
    authChannel.current = channel;
    if (channel)
      channel.onmessage = () => {
        clearSession();
        void refreshActor();
      };
    const onFocus = () => {
      void refreshActor();
    };
    window.addEventListener('focus', onFocus);
    return () => {
      channel?.close();
      authChannel.current = null;
      window.removeEventListener('focus', onFocus);
    };
  }, [clearSession, refreshActor]);
  const refreshProfile = useCallback(async () => {
    const generation = ++profileGeneration.current;
    setProfile(null);
    setProfileError('');
    if (!actorId || isTeacher) return;
    try {
      const value = await api<ProfileView>('/profile/me');
      if (generation !== profileGeneration.current) return;
      if (value.accountId !== actorId) {
        clearSession();
        return;
      }
      setProfile(value);
    } catch (e) {
      if (generation !== profileGeneration.current) return;
      if (e instanceof ApiError && e.status === 401) clearSession();
      else setProfileError(message(e));
    }
  }, [actorId, clearSession, isTeacher]);
  useEffect(() => {
    void refreshProfile();
    return () => {
      profileGeneration.current++;
    };
  }, [refreshProfile, profileEpoch]);
  const saveGeneration = profileGeneration.current;
  const profileUnauthorized = useCallback(() => {
    if (profileGeneration.current === saveGeneration) clearSession();
  }, [clearSession, saveGeneration]);
  const login = async (input: LoginInput) => {
    // The ref is synchronous: two submits in the same render cannot both start.
    if (loginInFlight.current) return;
    loginInFlight.current = true;
    setLoginPending(true);
    setLoginError('');
    latestActor.current++;
    try {
      await api(
        'username' in input ? '/auth/teacher-login' : '/auth/login',
        input
      );
      clearSession();
      authChannel.current?.postMessage('changed');
      // Keep the lock through /me, so the cookie and displayed actor agree.
      await refreshActor();
      closeAuth();
    } catch (e) {
      setLoginError(authErrorMessage(e));
    } finally {
      loginInFlight.current = false;
      setLoginPending(false);
    }
  };
  const refreshCatalog = useCallback(async () => {
    const id = ++latestCatalog.current;
    catalogAbort.current?.abort();
    const controller = new AbortController();
    catalogAbort.current = controller;
    const params = new URLSearchParams({ page: String(catalogPage) });
    if (levelFilter) params.set('level', levelFilter);
    if (search) params.set('q', search);
    if (topicFilter) params.set('topic', topicFilter);
    setCatalogError('');
    try {
      const result = await api<CatalogPage>(
        `/catalog?${params}`,
        undefined,
        controller.signal
      );
      if (id !== latestCatalog.current) return;
      setCatalog(result.items);
      setCatalogTotal(result.total);
      setCatalogPages(result.totalPages);
      setPreview(null);
    } catch (e) {
      if (controller.signal.aborted || id !== latestCatalog.current) return;
      setCatalog([]);
      setCatalogTotal(0);
      setCatalogPages(0);
      setPreview(null);
      setCatalogError(message(e));
    }
  }, [catalogPage, levelFilter, search, topicFilter]);
  const refresh = useCallback(async () => {
    const id = ++latestRefresh.current;
    setLoading(true);
    try {
      if (space === 'learn' && !isTeacher) await refreshCatalog();
      else if (space === 'admin' || space === 'takedown')
        setAdminRefresh(v => v + 1);
      else if (space === 'studio') {
        const rows = await api<Course[]>('/studio/courses');
        if (id === latestRefresh.current) setCourses(rows);
      }
      if (id === latestRefresh.current) setError('');
    } catch (e) {
      if (id === latestRefresh.current) setError(message(e));
    } finally {
      if (id === latestRefresh.current) setLoading(false);
    }
  }, [space, refreshCatalog]);
  const refreshEnrollments = useCallback(async () => {
    const id = ++latestEnrollments.current;
    if (!actor || !profileReady) {
      setEnrollments([]);
      setEnrollmentsError('');
      setEnrollmentsLoading(false);
      return;
    }
    setEnrollmentsLoading(true);
    setEnrollmentsError('');
    try {
      const rows = await api<Enrollment[]>('/enrollments');
      if (id !== latestEnrollments.current) return;
      setEnrollments(rows);
    } catch (e) {
      if (id !== latestEnrollments.current) return;
      setEnrollmentsError(message(e));
    } finally {
      if (id === latestEnrollments.current) setEnrollmentsLoading(false);
    }
  }, [actor, profileReady]);
  // A permission refresh replaces the actor object even for the same account.
  // Do not restart the Admin queue as a side effect of refreshing enrollments.
  useEffect(() => {
    setCourses([]);
    setCatalog([]);
    setError('');
    void refresh();
  }, [refresh, actorId]);
  useEffect(() => {
    void refreshEnrollments();
  }, [refreshEnrollments]);
  const run = async (fn: () => Promise<void>) => {
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await fn();
    } catch (e) {
      setError(message(e));
    } finally {
      setBusy(false);
    }
  };
  const logout = () =>
    void run(async () => {
      try {
        await api('/auth/logout', {});
      } catch (e) {
        // The server already considers this tab unauthenticated (e.g. after reset).
        // Other errors, including network failures, must not masquerade as logout.
        if (!(e instanceof ApiError && e.status === 401)) throw e;
      }
      clearSession();
      authChannel.current?.postMessage('changed');
      setLoginError('');
    });
  const mutate = (path: string, body: object) =>
    void run(async () => {
      await api(path, body);
      await refresh();
      setNotice('Đã lưu thay đổi.');
    });
  const cloneCourse = async (source: Course) => {
    if (cloneRequest.current || !actorId || !has('content.create')) return;
    const request = new AbortController();
    cloneRequest.current = request;
    setCloning(true);
    setError('');
    setNotice('');
    try {
      const draft = await api<Course>(
        `/studio/courses/${source.id}/clone`,
        { revision: source.revision },
        request.signal
      );
      if (currentActorId.current !== actorId || request.signal.aborted) return;
      setCourses(current => {
        if (current.some(course => course.id === draft.id)) return current;
        const sourceIndex = current.findIndex(
          course => course.id === source.id
        );
        return sourceIndex < 0
          ? [...current, draft]
          : [
              ...current.slice(0, sourceIndex + 1),
              draft,
              ...current.slice(sourceIndex + 1),
            ];
      });
      setNotice(`Đã tạo bản nháp phiên bản ${draft.versionNumber}.`);
    } catch (error) {
      if (request.signal.aborted || currentActorId.current !== actorId) return;
      if (error instanceof ApiError && error.status === 401) {
        clearSession();
        return;
      }
      if (error instanceof ApiError && error.status === 403)
        await refreshActor();
      if (error instanceof ApiError && error.code === 'content.stale_revision')
        await refresh();
      if (currentActorId.current === actorId && !request.signal.aborted)
        setError(message(error));
    } finally {
      if (cloneRequest.current === request) {
        cloneRequest.current = null;
        setCloning(false);
      }
    }
  };
  const openPreview = (id: string) =>
    void run(async () => {
      setPreview(await api<CoursePreview>(`/catalog/${id}`));
    });
  const registerEnrollment = async (
    courseVersionId: string,
    owner: string,
    signal?: AbortSignal
  ) => {
    const enrollment = await api<Enrollment>(
      '/enrollments',
      { courseVersionId, expectedAccountId: owner },
      signal
    );
    if (signal?.aborted)
      throw new DOMException('Enrollment view closed.', 'AbortError');
    if (currentActorId.current !== owner)
      throw new ApiError(
        409,
        'Tài khoản đã thay đổi.',
        'learning.account_changed'
      );
    if (enrollment.courseVersionId !== courseVersionId)
      throw new Error('Phản hồi không đúng phiên bản khóa học.');
    latestEnrollments.current++;
    setEnrollmentsLoading(false);
    setEnrollmentsError('');
    setEnrollments(prev =>
      prev.some(e => e.id === enrollment.id) ? prev : [enrollment, ...prev]
    );
    return enrollment;
  };
  const enroll = (courseVersionId: string, onSaved?: () => void) => {
    if (!profileReady || !actorId) {
      setSettings(true);
      setNotice('');
      return;
    }
    const owner = actorId;
    void run(async () => {
      try {
        await registerEnrollment(courseVersionId, owner);
        if (currentActorId.current !== owner) return;
        setNotice('Đã đăng ký học.');
        onSaved?.();
      } catch (failure) {
        if (currentActorId.current !== owner) return;
        if (
          failure instanceof ApiError &&
          (failure.status === 401 ||
            failure.code === 'learning.account_changed')
        ) {
          clearSession();
          return;
        }
        throw failure;
      }
    });
  };
  // UC-06: bắt đầu bài theo mode. Key giữ nguyên khi thử lại cùng thao
  // tác sau lỗi phản hồi; mode khác phiên đang mở thì server trả 409 và
  // giao diện hỏi Learner tiếp tục phiên cũ hay xác nhận học lại.
  const startSession = (
    enrollmentId: string,
    lessonId: string,
    mode: SessionMode,
    forceNew: boolean
  ) => {
    if (!profileReady) {
      setSettings(true);
      return;
    }
    if (sessionWrite.current || !actorId) return;
    const generation = ++sessionGeneration.current;
    const owner = actorId;
    sessionWrite.current = true;
    setSessionBusy(true);
    setSessionError('');
    void run(async () => {
      const operation = `${enrollmentId}|${lessonId}|${mode}|${forceNew}`;
      let requestKey = sessionKeys.current.get(operation);
      if (!requestKey) {
        requestKey = crypto.randomUUID();
        sessionKeys.current.set(operation, requestKey);
      }
      try {
        const started = await api<Session>('/sessions', {
          enrollmentId,
          lessonId,
          mode,
          requestKey,
          forceNew,
        });
        const verified = await api<Actor>('/auth/me');
        if (
          generation !== sessionGeneration.current ||
          owner !== currentActorId.current
        )
          return;
        if (verified.id !== owner) {
          clearSession();
          void refreshActor();
          return;
        }
        sessionKeys.current.delete(operation);
        setModeConflict(null);
        sessionOwner.current = owner;
        setSession(started);
        const fromSession = learnPath.startsWith('/learn/session/');
        const grammarReturn: unknown = fromSession
          ? window.history.state?.grammarReturn
          : learnPath;
        const curriculumReturn: unknown = fromSession
          ? window.history.state?.curriculumReturn
          : learnPath;
        const origin = isGrammarVersionLocation(
          grammarReturn,
          started.courseVersionId
        )
          ? { grammarReturn }
          : isCurriculumDetailLocation(curriculumReturn)
            ? { curriculumReturn }
            : null;
        navigateLearning('/learn/session/' + started.id, fromSession, origin);
        setNotice(
          started.status === 'Paused'
            ? 'Phiên đã tạm dừng. Chọn tiếp tục để học.'
            : `Đã mở bài học · ${modeLabel(started.mode)}.`
        );
      } catch (e) {
        if (
          generation !== sessionGeneration.current ||
          owner !== currentActorId.current
        )
          return;
        if (e instanceof ApiError && e.status === 401) {
          clearSession();
          return;
        }
        if (
          e instanceof ApiError &&
          e.status === 403 &&
          e.code === 'profile.onboarding_required'
        ) {
          void refreshProfile();
          setSettings(true);
          return;
        }
        if (
          e instanceof ApiError &&
          e.status === 409 &&
          e.code === 'learning.session_mode_conflict' &&
          e.existingMode
        ) {
          setModeConflict({
            enrollmentId,
            lessonId,
            requestedMode: mode,
            existingMode: e.existingMode as SessionMode,
          });
          return;
        }
        setSessionError(message(e));
      } finally {
        if (generation === sessionGeneration.current) {
          sessionWrite.current = false;
          setSessionBusy(false);
        }
      }
    });
  };

  // The server, not a client timer, decides idle expiry. Polls never count
  // as study activity. Ignore responses superseded by a command or logout.
  const readLearning = useCallback(
    async (id: string, owner: string) => {
      if (sessionWrite.current || owner !== currentActorId.current) return;
      const generation = ++sessionGeneration.current;
      try {
        const value = await api<Session>('/sessions/' + id);
        const verified = await api<Actor>('/auth/me');
        if (
          generation !== sessionGeneration.current ||
          owner !== currentActorId.current
        )
          return;
        if (verified.id !== owner) {
          clearSession();
          void refreshActor();
          return;
        }
        sessionOwner.current = owner;
        setSession(value);
        setSessionError('');
      } catch (e) {
        if (
          generation !== sessionGeneration.current ||
          owner !== currentActorId.current
        )
          return;
        if (e instanceof ApiError && e.status === 401) {
          clearSession();
          return;
        }
        if (e instanceof ApiError && (e.status === 403 || e.status === 404))
          closeLearning();
        setSessionError(message(e));
      }
    },
    [clearSession, closeLearning, refreshActor]
  );
  useEffect(() => {
    if (!actorId || !profileReady) return;
    const id = /^\/learn\/session\/([0-9a-f-]{36})$/i.exec(learnPath)?.[1];
    if (!id) return;
    const reload = () => {
      if (document.visibilityState === 'visible')
        void readLearning(id, actorId);
    };
    reload();
    const timer = window.setInterval(reload, 10000);
    document.addEventListener('visibilitychange', reload);
    window.addEventListener('focus', reload);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener('visibilitychange', reload);
      window.removeEventListener('focus', reload);
    };
  }, [actorId, profileReady, learnPath, readLearning]);

  const writeLearning = async <T,>(
    command: (current: Session) => Promise<T>,
    update: (value: T) => void
  ) => {
    if (
      !session ||
      !actorId ||
      sessionOwner.current !== actorId ||
      sessionWrite.current
    )
      throw new Error('Phiên học đang xử lý. Vui lòng thử lại.');
    const owner = actorId;
    const generation = ++sessionGeneration.current;
    const isCurrent = () =>
      generation === sessionGeneration.current &&
      owner === currentActorId.current;
    sessionWrite.current = true;
    setSessionBusy(true);
    setSessionError('');
    try {
      const value = await command(session);
      const verified = await api<Actor>('/auth/me');
      if (!isCurrent()) throw new Error('Phiên học đã thay đổi.');
      if (verified.id !== owner) {
        clearSession();
        void refreshActor();
        throw new Error('Tài khoản đã thay đổi.');
      }
      update(value);
      return value;
    } catch (e) {
      if (isCurrent()) {
        if (e instanceof ApiError && e.status === 401) clearSession();
        else if (
          e instanceof ApiError &&
          e.status === 404 &&
          e.code === 'content.not_found'
        ) {
          closeLearning();
          setSessionError('Bài học này hiện không thể mở.');
        } else if (
          e instanceof ApiError &&
          [
            'learning.session_concurrent_update',
            'learning.session_paused',
            'learning.session_not_open',
            'learning.assistance_already_used',
          ].includes(e.code ?? '')
        ) {
          sessionWrite.current = false;
          setSessionBusy(false);
          await readLearning(session.id, owner);
        }
      }
      throw e;
    } finally {
      if (generation === sessionGeneration.current) {
        sessionWrite.current = false;
        setSessionBusy(false);
      }
    }
  };
  const sendLearning = async <T,>(
    path: string,
    payload: object
  ): Promise<T> => {
    const intent = JSON.stringify([path, payload]);
    if (sessionIntent.current?.payload !== intent)
      sessionIntent.current = { payload: intent, key: crypto.randomUUID() };
    const request = sessionIntent.current;
    try {
      const value = await api<T>(path, { ...payload, requestKey: request.key });
      if (sessionIntent.current === request) sessionIntent.current = null;
      return value;
    } catch (e) {
      if (
        e instanceof ApiError &&
        e.status < 500 &&
        sessionIntent.current === request
      )
        sessionIntent.current = null;
      throw e;
    }
  };
  const submitLearning = (exerciseId: string, answer: ActivityAnswer) =>
    writeLearning(
      current =>
        sendLearning<AnswerResult>(`/sessions/${current.id}/answers`, {
          revision: current.revision,
          exerciseId,
          answer,
        }),
      result =>
        setSession(
          current =>
            current && {
              ...current,
              revision: result.revision,
              lastActivityAt: result.occurredAt,
              latestAttempts: [
                ...(current.latestAttempts ?? []).filter(
                  a => a.exerciseId !== exerciseId
                ),
                result,
              ],
            }
        )
    );
  const useLearningAssistance = (
    action: 'hint' | 'reveal',
    exerciseId: string
  ) =>
    writeLearning(
      current =>
        sendLearning<AssistanceResult>(
          `/sessions/${current.id}/exercises/${exerciseId}/${action}`,
          {
            revision: current.revision,
          }
        ),
      result => {
        const updateActivity = (activity: SessionActivity): SessionActivity => {
          if (activity.exerciseId !== result.exerciseId) return activity;
          return result.kind === 'Hint'
            ? { ...activity, hint: result.content, canRequestHint: false }
            : { ...activity, revealedAnswer: result.content, canReveal: false };
        };
        setSession(
          current =>
            current && {
              ...current,
              revision: result.revision,
              lastActivityAt: result.occurredAt,
              currentActivity:
                current.currentActivity &&
                updateActivity(current.currentActivity),
              activities: current.activities?.map(updateActivity),
              latestAttempts: current.latestAttempts?.map(attempt =>
                result.kind === 'Reveal' &&
                attempt.exerciseId === result.exerciseId
                  ? { ...attempt, earnedPoints: 0 }
                  : attempt
              ),
            }
        );
      }
    );
  const commandLearning = async (
    action: 'pause' | 'resume' | 'complete' | 'acknowledge' | 'hint' | 'reveal',
    targetId?: string
  ) => {
    const owner = currentActorId.current;
    const id = session?.id;
    try {
      if ((action === 'hint' || action === 'reveal') && targetId) {
        await useLearningAssistance(action, targetId);
        return;
      }
      await writeLearning(async current => {
        const revision = { revision: current.revision };
        const path = `/sessions/${current.id}`;
        if (action === 'acknowledge')
          return sendLearning<Session>(
            `${path}/instructions/${targetId}/acknowledge`,
            revision
          );
        if (action === 'complete') {
          await sendLearning(`${path}/complete`, revision);
          return api<Session>(path);
        }
        return api<Session>(`${path}/${action}`, revision);
      }, setSession);
    } catch (e) {
      if (
        owner &&
        currentActorId.current === owner &&
        window.location.pathname === `/learn/session/${id}`
      ) {
        setSessionError(
          e instanceof ApiError &&
            e.code === 'learning.required_activity_incomplete'
            ? 'Xác nhận hướng dẫn và trả lời các câu bắt buộc trước khi hoàn thành.'
            : message(e)
        );
      }
    }
  };
  const applySearch = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setCatalogPage(1);
    setSearch(searchInput.trim());
  };
  const create = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    mutate('/studio/courses', {
      title: form.get('title'),
      level: form.get('level'),
      summary: form.get('summary') || null,
      objective: form.get('objective') || null,
      topics: selectedTopics,
    });
  };
  const select = (s: Space) => {
    if (
      isTeacher &&
      s !== 'teacher' &&
      s !== 'studio' &&
      s !== 'teacher-profile' &&
      s !== 'teacher-offerings' &&
      s !== 'teacher-roster' &&
      s !== 'teacher-analytics'
    )
      return;
    if (!showCatalog && s === 'learn') navigateLearning('/');
    setDraftPreview(null);
    setSpace(s);
    setSettings(false);
    setNotice('');
    if (s === 'learn') setBrowseAccount(actorId ?? null);
  };
  const openLearningPage = (path: string) => {
    clearLearning();
    setModeConflict(null);
    setSettings(false);
    setNotice('');
    setSpace('learn');
    if (isGrammarPath(path)) setBrowseAccount(actorId ?? null);
    navigateLearning(path);
  };
  const showGuestLanding =
    !actor && space === 'learn' && showCatalog && learnPath === '/' && !preview;
  const returnToGrammar =
    session &&
    isGrammarVersionLocation(
      window.history.state?.grammarReturn,
      session.courseVersionId
    );
  const returnToCurriculum =
    session &&
    isCurriculumDetailLocation(window.history.state?.curriculumReturn);
  return (
    <>
      <div className="layout">
        <aside className="sidebar">
          <div className="brand">
            <span className="logo">E</span>
            <div>
              EStudy<small>Learning platform</small>
            </div>
          </div>
          <nav aria-label="Không gian làm việc">
            {isTeacher && (
              <button
                className={space === 'teacher' ? 'active' : ''}
                onClick={() => select('teacher')}
              >
                Workspace Teacher
              </button>
            )}
            {isTeacher && has('teachers.profiles.manage-own') && (
              <button onClick={() => select('teacher-profile')}>
                Hồ sơ gia sư
              </button>
            )}
            {isTeacher && has('teachers.offerings.manage-own') && (
              <button onClick={() => select('teacher-offerings')}>
                Khóa học hướng dẫn
              </button>
            )}
            {isTeacher && has('teachers.analytics.read') && (
              <button onClick={() => select('teacher-analytics')}>
                Thống kê khóa học
              </button>
            )}
            {isTeacher && has('teachers.relationships.manage-own') && (
              <button onClick={() => select('teacher-roster')}>
                Học viên hướng dẫn
              </button>
            )}
            {!isTeacher && (
              <>
                {actorId && profileReady && !has('admin.access') && (
                  <button onClick={() => select('learner-guided')}>
                    Khóa học với gia sư
                  </button>
                )}
                <button onClick={() => select('teacher-discovery')}>
                  Giáo viên trực tuyến
                </button>
                {profileReady && (
                  <LearningLink
                    current={showHome && !showProfile}
                    href={learnerHomePath}
                    onNavigate={openLearningPage}
                  >
                    Trang chủ
                  </LearningLink>
                )}
                <button
                  className={
                    space === 'learn' && !showProfile && showCatalog
                      ? 'active'
                      : ''
                  }
                  onClick={() => select('learn')}
                >
                  Khám phá học liệu
                </button>
                {profileReady && (
                  <button
                    className={showProgress && !showProfile ? 'active' : ''}
                    onClick={() => openLearningPage(progressPath)}
                  >
                    Tiến độ
                  </button>
                )}
                {profileReady && (
                  <button
                    className={showVocabulary && !showProfile ? 'active' : ''}
                    onClick={() => openLearningPage(vocabularyPath)}
                  >
                    Từ vựng
                  </button>
                )}
                {profileReady && (
                  <LearningLink
                    current={showVocabularyCollections && !showProfile}
                    href={vocabularyCollectionsPath}
                    onNavigate={openLearningPage}
                  >
                    Bộ từ vựng
                  </LearningLink>
                )}
                <LearningLink
                  current={showGrammar && !showProfile}
                  href={grammarPath}
                  onNavigate={openLearningPage}
                >
                  Ngữ pháp
                </LearningLink>
                {profileReady && (
                  <LearningLink
                    current={showCurriculum && !showProfile}
                    href={curriculumPath}
                    onNavigate={openLearningPage}
                  >
                    Lộ trình
                  </LearningLink>
                )}
                {profileReady && (
                  <button
                    className={showDictionary && !showProfile ? 'active' : ''}
                    onClick={() => openLearningPage(dictionaryPath)}
                  >
                    Từ điển
                  </button>
                )}
                {actor && (
                  <button
                    onClick={() => {
                      select('learn');
                      setSettings(true);
                    }}
                  >
                    Cài đặt
                  </button>
                )}
                {profileReady && (
                  <LearningLink
                    current={showLeaderboard && !showProfile}
                    href={leaderboardPath}
                    onNavigate={openLearningPage}
                  >
                    Bảng xếp hạng
                  </LearningLink>
                )}
              </>
            )}
            {has('content.create') && (
              <button
                className={space === 'studio' ? 'active' : ''}
                onClick={() => select('studio')}
              >
                {isTeacher ? 'Teacher Studio' : 'Creator Studio'}
              </button>
            )}
            {has('admin.access') &&
              (has('engagement.xp.reverse') ||
                has('engagement.leaderboard.exclude') ||
                has('engagement.leaderboard.reinstate')) && (
                <button
                  className={space === 'moderation' ? 'active' : ''}
                  onClick={() => select('moderation')}
                >
                  Admin · Kiểm duyệt XP
                </button>
              )}
            {has('admin.access') &&
              (has('roles.manage') ||
                has('users.suspend') ||
                has('users.reinstate') ||
                has('roles.assign') ||
                has('audit.read')) && (
                <button
                  className={space === 'governance' ? 'active' : ''}
                  onClick={() => select('governance')}
                >
                  Admin · Quản trị hệ thống
                </button>
              )}
            {has('admin.access') && (
              <button
                className={space === 'mfa' ? 'active' : ''}
                onClick={() => select('mfa')}
              >
                Admin · Bảo mật MFA
              </button>
            )}
            {has('admin.access') && has('content.review') && (
              <button
                className={space === 'admin' ? 'active' : ''}
                onClick={() => select('admin')}
              >
                Admin · Kiểm duyệt
              </button>
            )}
            {has('admin.access') && has('content.unpublish') && (
              <button
                className={space === 'takedown' ? 'active' : ''}
                onClick={() => select('takedown')}
              >
                Admin · Gỡ phiên bản
              </button>
            )}
            {has('admin.access') && has('teachers.profiles.review') && (
              <button onClick={() => select('teacher-profile-review')}>
                Admin · Duyệt hồ sơ công khai
              </button>
            )}
            {has('admin.access') && has('teachers.applications.review') && (
              <button
                className={space === 'teacher-applications' ? 'active' : ''}
                onClick={() => select('teacher-applications')}
              >
                Admin · Hồ sơ Teacher
              </button>
            )}
            {actorId && !has('admin.access') && (
              <button onClick={() => select('own-reports')}>
                Báo cáo của tôi
              </button>
            )}
            {has('admin.access') && has('analytics.read') && (
              <button onClick={() => select('admin-analytics')}>
                Admin · Thống kê hệ thống
              </button>
            )}
            {has('admin.access') && has('system.configure') && (
              <button onClick={() => select('scoring-policies')}>
                Admin · Chính sách điểm đạt
              </button>
            )}
            {has('admin.access') &&
              has('teachers.analytics.read') &&
              has('system.configure') && (
                <button onClick={() => select('teacher-analytics-seal')}>
                  Admin · Chốt kỳ Teacher analytics
                </button>
              )}
            {has('admin.access') && has('teachers.assign') && (
              <button onClick={() => select('teacher-course-scope')}>
                Admin · Phân công Teacher
              </button>
            )}
            {has('admin.access') && has('reports.read') && (
              <button onClick={() => select('report-moderation')}>
                Admin · Báo cáo
              </button>
            )}
            {has('admin.access') && has('roles.manage') && (
              <button
                className={space === 'roles' ? 'active' : ''}
                onClick={() => select('roles')}
              >
                Admin · Role và quyền
              </button>
            )}
          </nav>
          <div className="sidefoot">
            Foundation / v0.1
            <br />
            Môi trường phát triển
          </div>
        </aside>
        <main>
          <header>
            <span className="eyebrow">
              {space === 'learn'
                ? 'LEARNING SPACE'
                : space === 'studio'
                  ? 'CREATOR STUDIO'
                  : space === 'teacher'
                    ? 'TEACHER SPACE'
                    : 'ADMIN PORTAL'}
            </span>
            <button
              className="secondary"
              disabled={busy || loading || loginPending}
              onClick={() =>
                void run(async () => {
                  await refreshActor();
                  if (showHome) setHomeRefresh(value => value + 1);
                  else await refresh();
                })
              }
            >
              Làm mới
            </button>
          </header>
          {showGuestLanding && (
            <GuestLanding
              onRegister={() => setAuthMode('register')}
              onNavigate={openLearningPage}
              onTeacher={() => select('teacher-discovery')}
            />
          )}
          {!showGuestLanding &&
            !showHome &&
            !showLeaderboard &&
            space !== 'takedown' &&
            space !== 'teacher' && (
              <section className="hero">
                <span className="eyebrow">EStudy / {space}</span>
                <h1>
                  {space === 'learn'
                    ? 'Học một chút mỗi ngày.'
                    : space === 'studio'
                      ? 'Tạo học liệu của riêng bạn.'
                      : space === 'roles'
                        ? 'Quản lý role và quyền.'
                        : 'Đảm bảo chất lượng học liệu.'}
                </h1>
                <p>
                  {space === 'learn'
                    ? 'Khám phá các khóa học đã được duyệt và xuất bản.'
                    : space === 'studio'
                      ? 'Tạo bản nháp, thêm bài và gửi kiểm duyệt.'
                      : space === 'roles'
                        ? 'Xem các role và quyền được hỗ trợ.'
                        : 'Kiểm tra nội dung trước khi đưa lên catalog.'}
                </p>
              </section>
            )}
          {error && (
            <p
              role="alert"
              className="error"
            >
              {error}
            </p>
          )}
          {notice && (
            <p
              role="status"
              className="notice"
            >
              {notice}
            </p>
          )}
          {!authMode && loginPending && (
            <p
              role="status"
              className="notice"
            >
              Đang đăng nhập…
            </p>
          )}
          {!authMode && loginError && (
            <p
              role="alert"
              className="error"
            >
              {loginError}
            </p>
          )}
          {!actor ? (
            <section className="panel">
              <h2>Tài khoản</h2>
              <p>Đăng ký để bắt đầu học và lưu tiến độ.</p>
              <div className="actions">
                <button
                  type="button"
                  onClick={() => setAuthMode('register')}
                >
                  Đăng ký
                </button>
                <button
                  type="button"
                  className="secondary"
                  onClick={() => setAuthMode('login')}
                >
                  Đăng nhập
                </button>
                <button
                  type="button"
                  className="secondary"
                  onClick={() => setAuthMode('teacher-login')}
                >
                  Đăng nhập Teacher
                </button>
              </div>
            </section>
          ) : (
            <div className="session">
              <span>
                Đã đăng nhập ·{' '}
                {isTeacher
                  ? 'Teacher'
                  : actor.permissions.length
                    ? 'Có quyền bổ sung'
                    : 'Learner'}
              </span>
              <button
                className="secondary"
                disabled={busy || loginPending}
                onClick={logout}
              >
                Đăng xuất
              </button>
            </div>
          )}
          {loading && <p role="status">Đang tải dữ liệu…</p>}
          {showProfile && !currentProfile && (
            <section className="panel">
              {profileError ? (
                <>
                  <p role="alert">{profileError}</p>
                  <button onClick={() => void refreshProfile()}>
                    Tải lại hồ sơ
                  </button>
                </>
              ) : (
                <p role="status">Đang tải hồ sơ học tập…</p>
              )}
            </section>
          )}
          {showProfile && currentProfile && (
            <LearningProfilePage
              key={
                currentProfile.accountId +
                ':' +
                (currentProfile.profile?.revision ?? 'new')
              }
              view={currentProfile}
              onSaved={value => {
                if (
                  profileGeneration.current !== saveGeneration ||
                  value.accountId !== actorId
                )
                  return;
                if (!currentProfile.profile && learnPath === '/')
                  openLearningPage(learnerHomePath);
                setProfile(value);
                setSettings(false);
                setNotice('Đã lưu hồ sơ học tập.');
              }}
              onUnauthorized={profileUnauthorized}
              onReload={() => void refreshProfile()}
            />
          )}
          {space === 'teacher-discovery' && !isTeacher && (
            <TeacherDiscovery
              key={actorId ?? 'guest'}
              accountId={
                actorId && profileReady && !has('admin.access')
                  ? actorId
                  : undefined
              }
              onJoined={() => {
                void refreshEnrollments();
                select('learner-guided');
              }}
            />
          )}
          {space === 'teacher-offerings' &&
            isTeacher &&
            actorId &&
            has('teachers.offerings.manage-own') && (
              <TeacherOfferings
                key={actorId}
                accountId={actorId}
              />
            )}
          {space === 'teacher-roster' &&
            isTeacher &&
            actorId &&
            has('teachers.relationships.manage-own') && (
              <GuidedRelationships
                key={actorId}
                accountId={actorId}
                teacher
                showProgress={has('teachers.progress.read-scoped')}
                showAssignments={has('teachers.assignments.manage-scoped')}
              />
            )}
          {space === 'learner-guided' &&
            actorId &&
            !isTeacher &&
            profileReady &&
            !has('admin.access') && (
              <GuidedRelationships
                key={actorId}
                accountId={actorId}
                teacher={false}
                timeZone={currentProfile?.profile?.timeZoneId}
                onStart={(enrollment, lesson) => {
                  setSpace('learn');
                  setSettings(false);
                  startSession(enrollment, lesson, 'Study', false);
                }}
              />
            )}
          {space === 'teacher-profile' &&
            isTeacher &&
            actorId &&
            has('teachers.profiles.manage-own') && (
              <TeacherProfileEditor
                key={actorId}
                accountId={actorId}
              />
            )}
          {space === 'teacher-profile-review' &&
            actorId &&
            has('admin.access') &&
            has('teachers.profiles.review') && (
              <TeacherProfileReview
                key={actorId}
                accountId={actorId}
              />
            )}
          {space === 'teacher' && isTeacher && actorId && (
            <TeacherWorkspacePage
              key={actorId}
              accountId={actorId}
            />
          )}
          {space === 'learn' &&
            settings &&
            actorId &&
            !isTeacher &&
            !has('admin.access') && (
              <TeacherApplicationSettings
                key={actorId}
                accountId={actorId}
                onDenied={refreshActor}
              />
            )}
          {space === 'learn' &&
            actor &&
            profileReady &&
            !showProfile &&
            sessionError && (
              <p
                role="alert"
                className="error"
              >
                {sessionError}
              </p>
            )}
          {showHome && actorId && currentProfile?.profile && !showProfile && (
            <LearnerHomePage
              key={actorId}
              accountId={actorId}
              profile={currentProfile.profile}
              refreshKey={homeRefresh}
              route={learnPath}
              onStartLesson={(enrollmentId, lessonId) =>
                startSession(enrollmentId, lessonId, 'Study', false)
              }
              onEnrollCourse={(versionId, signal) =>
                registerEnrollment(versionId, actorId, signal)
              }
              onNavigate={openLearningPage}
              onUnauthorized={profileUnauthorized}
            />
          )}
          {showProgress && profileReady && actorId && !showProfile && (
            <ProgressPageView
              accountId={actorId}
              onStartLesson={(enrollmentId, lessonId, mode) =>
                startSession(enrollmentId, lessonId, mode, false)
              }
            />
          )}
          {showVocabulary && profileReady && actorId && !showProfile && (
            <VocabularyPage
              key={'bank:' + actorId}
              accountId={actorId}
              onUnauthorized={profileUnauthorized}
            />
          )}
          {showVocabularyCollections &&
            profileReady &&
            actorId &&
            !showProfile && (
              <VocabularyCollectionPage
                key={actorId + ':' + learnPath}
                accountId={actorId}
                route={learnPath}
                topics={topics}
                onNavigate={openLearningPage}
                onUnauthorized={profileUnauthorized}
              />
            )}
          {showGrammar && !showProfile && (
            <GrammarPage
              key={actorId + ':' + profileReady + ':' + learnPath}
              route={learnPath}
              accountId={profileReady ? actorId : undefined}
              signedIn={!!actor}
              busy={busy || sessionBusy}
              onNavigate={openLearningPage}
              onEnroll={enroll}
              onOnboard={() => setSettings(true)}
              onStartLesson={(enrollmentId, lessonId, mode) =>
                startSession(enrollmentId, lessonId, mode, false)
              }
              onUnauthorized={profileUnauthorized}
            />
          )}
          {showCurriculum && !actor && (
            <section className="panel">
              <h2>Lộ trình học tập</h2>
              <p>Đăng nhập để chọn lộ trình và xem tiến độ của bạn.</p>
            </section>
          )}
          {showCurriculum && profileReady && actorId && !showProfile && (
            <CurriculumPage
              key={actorId + ':' + learnPath}
              route={learnPath}
              accountId={actorId}
              busy={busy || sessionBusy}
              onNavigate={openLearningPage}
              onEnrollCourse={(versionId, signal) =>
                registerEnrollment(versionId, actorId, signal)
              }
              onStartLesson={(enrollmentId, lessonId, mode) =>
                startSession(enrollmentId, lessonId, mode, false)
              }
              onUnauthorized={profileUnauthorized}
            />
          )}
          {showLeaderboard && !actor && (
            <section className="panel">
              <h1>Bảng xếp hạng</h1>
              <p>Đăng nhập để xem thứ hạng Learner.</p>
            </section>
          )}
          {showLeaderboard && profileReady && actorId && !showProfile && (
            <LeaderboardPage
              key={`${actorId}:${learnPath}`}
              accountId={actorId}
              route={learnPath}
              refreshKey={homeRefresh}
              onNavigate={openLearningPage}
              onUnauthorized={profileUnauthorized}
            />
          )}
          {showDictionary && profileReady && actorId && !showProfile && (
            <DictionaryPage
              key={actorId}
              accountId={actorId}
              onUnauthorized={profileUnauthorized}
            />
          )}
          {space === 'learn' &&
            profileReady &&
            actorId &&
            !showProfile &&
            !showHome &&
            !showProgress &&
            !showVocabularyCollections &&
            !showGrammar &&
            !showCurriculum &&
            !showDictionary &&
            !showLeaderboard &&
            !learnPath.startsWith('/learn/session/') && (
              <DueReviewPage
                key={'due:' + actorId}
                accountId={actorId}
                onUnauthorized={profileUnauthorized}
              />
            )}
          {space === 'learn' &&
            actor &&
            profileReady &&
            !showProfile &&
            session &&
            sessionOwner.current === actorId && (
              <section>
                <h2>
                  {session.status === 'Completed'
                    ? 'Kết quả bài học'
                    : 'Bài học đang học'}
                </h2>
                <article className="panel">
                  <span className="tag">{modeLabel(session.mode)}</span>
                  <h3>{session.lessonTitle}</h3>
                  <p className="muted">
                    Ngưỡng đạt: {session.effectivePassThreshold}% · Trạng thái:{' '}
                    {session.status}
                  </p>
                  <p>Vị trí: {session.cursor}</p>
                  {session.status === 'Active' && (
                    <LearningActivities
                      key={session.id}
                      session={session}
                      busy={sessionBusy}
                      onSubmit={submitLearning}
                      onAcknowledge={blockId =>
                        void commandLearning('acknowledge', blockId)
                      }
                      onAssistance={(action, exerciseId) =>
                        void commandLearning(action, exerciseId)
                      }
                    />
                  )}
                  {session.status === 'Paused' && (
                    <p role="status">
                      Phiên đã tạm dừng. Tiến độ được giữ nguyên.
                    </p>
                  )}
                  {session.status === 'Completed' && (
                    <LearningResult
                      key={actor.id + session.id}
                      id={session.id}
                      owner={actor.id}
                      onUnauthorized={clearSession}
                    />
                  )}
                  {session.status === 'Abandoned' && <p>Phiên đã kết thúc.</p>}
                  <div className="actions">
                    {session.status === 'Active' && (
                      <>
                        {(session.snapshotVersion === 1 ||
                          session.snapshotVersion === 2) && (
                          <button
                            disabled={busy || sessionBusy}
                            onClick={() => void commandLearning('complete')}
                          >
                            Hoàn thành bài
                          </button>
                        )}
                        <button
                          className="secondary"
                          disabled={busy || sessionBusy}
                          onClick={() => void commandLearning('pause')}
                        >
                          Tạm dừng
                        </button>
                      </>
                    )}
                    {session.status === 'Paused' && (
                      <button
                        disabled={busy || sessionBusy}
                        onClick={() => void commandLearning('resume')}
                      >
                        Tiếp tục học
                      </button>
                    )}
                    {session.status === 'Completed' && (
                      <button onClick={() => openLearningPage(progressPath)}>
                        Xem tiến độ
                      </button>
                    )}
                    <button
                      className="secondary"
                      disabled={busy || sessionBusy}
                      onClick={() => {
                        if (
                          window.confirm(
                            'Học lại từ đầu? Lịch sử học được giữ.'
                          )
                        )
                          startSession(
                            session.enrollmentId,
                            session.lessonId,
                            session.mode as SessionMode,
                            true
                          );
                      }}
                    >
                      Học lại từ đầu
                    </button>
                    <button
                      className="secondary"
                      disabled={sessionBusy}
                      onClick={
                        returnToGrammar || returnToCurriculum
                          ? () => window.history.back()
                          : closeLearning
                      }
                    >
                      {returnToCurriculum
                        ? 'Về lộ trình'
                        : returnToGrammar
                          ? 'Về bài ngữ pháp'
                          : 'Đóng'}
                    </button>
                  </div>
                </article>
              </section>
            )}
          {space === 'learn' &&
            actor &&
            profileReady &&
            !showProfile &&
            modeConflict && (
              <section>
                <article
                  className="panel"
                  role="alert"
                >
                  <h3>Đã có phiên đang mở</h3>
                  <p>
                    Bài này đã có phiên {modeLabel(modeConflict.existingMode)}{' '}
                    đang mở. Tiếp tục phiên cũ hay học lại từ đầu với{' '}
                    {modeLabel(modeConflict.requestedMode)}?
                  </p>
                  <div className="actions">
                    <button
                      disabled={busy}
                      onClick={() =>
                        startSession(
                          modeConflict.enrollmentId,
                          modeConflict.lessonId,
                          modeConflict.existingMode,
                          false
                        )
                      }
                    >
                      Tiếp tục phiên {modeLabel(modeConflict.existingMode)}
                    </button>
                    <button
                      className="secondary"
                      disabled={busy}
                      onClick={() => {
                        if (
                          window.confirm(
                            'Học lại từ đầu và giữ lịch sử phiên cũ?'
                          )
                        )
                          startSession(
                            modeConflict.enrollmentId,
                            modeConflict.lessonId,
                            modeConflict.requestedMode,
                            true
                          );
                      }}
                    >
                      Học lại từ đầu
                    </button>
                    <button
                      className="secondary"
                      disabled={busy}
                      onClick={() => setModeConflict(null)}
                    >
                      Đóng
                    </button>
                  </div>
                </article>
              </section>
            )}
          {space === 'learn' && !showProfile && showCatalog && (
            <section
              id="catalog"
              tabIndex={-1}
            >
              <h2>Catalog</h2>
              {actor && !profileReady && (
                <p className="notice">
                  Bạn có thể khám phá và xem trước khóa học. Hoàn thành hồ sơ
                  học tập trước khi đăng ký học.
                </p>
              )}
              <form
                className="panel"
                onSubmit={applySearch}
              >
                <label>
                  Tìm khóa học
                  <input
                    type="search"
                    value={searchInput}
                    onChange={e => setSearchInput(e.target.value)}
                    maxLength={160}
                    placeholder="Tìm theo tên khóa học"
                    aria-label="Tìm khóa học theo tên"
                  />
                </label>
                <label>
                  Trình độ
                  <select
                    value={levelFilter}
                    onChange={e => {
                      setLevelFilter(e.target.value);
                      setCatalogPage(1);
                    }}
                    aria-label="Lọc theo trình độ"
                  >
                    <option value="">Tất cả trình độ</option>
                    {['A1', 'A2', 'B1', 'B2', 'C1', 'C2'].map(l => (
                      <option
                        key={l}
                        value={l}
                      >
                        {l}
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  Chủ đề
                  <select
                    value={topicFilter}
                    onChange={e => {
                      setTopicFilter(e.target.value);
                      setCatalogPage(1);
                    }}
                    aria-label="Lọc theo chủ đề"
                  >
                    <option value="">Tất cả chủ đề</option>
                    {topics.map(t => (
                      <option
                        key={t.slug}
                        value={t.slug}
                      >
                        {t.name}
                      </option>
                    ))}
                  </select>
                </label>
                <div className="actions">
                  <button disabled={busy || loading}>Tìm</button>
                  {(levelFilter || topicFilter || search || searchInput) && (
                    <button
                      type="button"
                      className="secondary"
                      disabled={busy || loading}
                      onClick={() => {
                        setLevelFilter('');
                        setTopicFilter('');
                        setSearchInput('');
                        setSearch('');
                        setCatalogPage(1);
                      }}
                    >
                      Xóa bộ lọc
                    </button>
                  )}
                </div>
              </form>
              {preview ? (
                <article className="panel">
                  <button
                    className="secondary"
                    disabled={busy}
                    onClick={() => setPreview(null)}
                  >
                    ← Quay lại catalog
                  </button>
                  <span className="tag">{preview.level}</span>
                  <h3>{preview.title}</h3>
                  <p className="muted">
                    {preview.lessons.length} bài học · Đã xuất bản
                  </p>
                  <ol>
                    {preview.lessons.map(l => {
                      const enrolledId = profileReady
                        ? enrollments.find(
                            e => e.courseVersionId === preview.id
                          )?.id
                        : undefined;
                      return (
                        <li key={l.id}>
                          {l.title}
                          {enrolledId && (
                            <div className="actions">
                              {(
                                ['Study', 'Practice', 'Test'] as SessionMode[]
                              ).map(m => (
                                <button
                                  key={m}
                                  className="secondary"
                                  disabled={busy}
                                  onClick={() =>
                                    startSession(enrolledId, l.id, m, false)
                                  }
                                >
                                  {modeLabel(m)}
                                </button>
                              ))}
                            </div>
                          )}
                        </li>
                      );
                    })}
                  </ol>
                  {actor ? (
                    enrollments.some(e => e.courseVersionId === preview.id) ? (
                      <p className="muted">
                        Đã đăng ký khóa học này. Chọn mode ở từng bài để bắt đầu
                        học.
                      </p>
                    ) : (
                      <div className="actions">
                        <button
                          disabled={busy}
                          onClick={() => enroll(preview.id)}
                        >
                          Đăng ký học
                        </button>
                      </div>
                    )
                  ) : (
                    <p className="muted">Đăng nhập để đăng ký học.</p>
                  )}
                  <CourseFeedbackPanel
                    key={preview.id + ':' + (actorId ?? 'guest')}
                    versionId={preview.id}
                    accountId={
                      actorId && !isTeacher && !has('admin.access')
                        ? actorId
                        : undefined
                    }
                  />
                </article>
              ) : (
                <>
                  <div className="grid">
                    {catalog.map(c => (
                      <article
                        className="panel course"
                        key={c.id}
                      >
                        <span className="tag">{c.level}</span>
                        <h3>{c.title}</h3>
                        <small>Đã xuất bản</small>
                        <div className="actions">
                          <button
                            className="secondary"
                            disabled={busy}
                            onClick={() => openPreview(c.id)}
                          >
                            Xem trước
                          </button>
                        </div>
                      </article>
                    ))}
                  </div>
                  {!loading && catalogError && (
                    <div className="panel">
                      <p
                        className="error"
                        role="alert"
                      >
                        Không tải được catalog: {catalogError}
                      </p>
                      <button
                        type="button"
                        className="secondary"
                        disabled={busy}
                        onClick={() => void refresh()}
                      >
                        Thử lại catalog
                      </button>
                    </div>
                  )}
                  {!loading && !catalogError && catalog.length === 0 && (
                    <p className="empty">
                      {levelFilter || topicFilter || search
                        ? 'Không tìm thấy khóa học phù hợp với bộ lọc.'
                        : 'Chưa có khóa học công khai.'}
                    </p>
                  )}
                  {!loading && !catalogError && catalogPages > 0 && (
                    <div className="actions">
                      <button
                        className="secondary"
                        disabled={busy || loading || catalogPage <= 1}
                        onClick={() => setCatalogPage(p => Math.max(1, p - 1))}
                      >
                        ← Trang trước
                      </button>
                      <span>
                        Trang {catalogPage} / {catalogPages} · Tổng{' '}
                        {catalogTotal} khóa
                      </span>
                      <button
                        className="secondary"
                        disabled={
                          busy || loading || catalogPage >= catalogPages
                        }
                        onClick={() =>
                          setCatalogPage(p => Math.min(catalogPages, p + 1))
                        }
                      >
                        Trang sau →
                      </button>
                    </div>
                  )}
                </>
              )}
            </section>
          )}
          {space === 'learn' &&
            actor &&
            profileReady &&
            !showProfile &&
            showCatalog && (
              <section>
                <h2>Khóa học của tôi</h2>
                {enrollmentsLoading ? (
                  <p className="muted">Đang tải danh sách...</p>
                ) : enrollmentsError ? (
                  <p
                    className="error"
                    role="alert"
                  >
                    Không tải được danh sách khóa học đã đăng ký:{' '}
                    {enrollmentsError}
                  </p>
                ) : enrollments.length === 0 ? (
                  <p className="empty">Chưa đăng ký khóa học nào.</p>
                ) : (
                  <div className="grid">
                    {enrollments.map(e => (
                      <article
                        className="panel course"
                        key={e.id}
                      >
                        <span className="tag">{e.level}</span>
                        <h3>{e.title}</h3>
                        <small>
                          Đã đăng ký ·{' '}
                          {new Date(e.enrolledAt).toLocaleDateString('vi-VN')}
                        </small>
                      </article>
                    ))}
                  </div>
                )}
              </section>
            )}
          {space === 'studio' &&
            actor &&
            has('content.create') &&
            draftPreview && (
              <DraftPreview
                key={
                  actor.id +
                  ':' +
                  draftPreview.lessonId +
                  ':' +
                  draftPreview.revision
                }
                target={draftPreview}
                onClose={() => setDraftPreview(null)}
                onUnauthorized={clearSession}
              />
            )}
          {space === 'studio' && actor && !draftPreview && (
            <section>
              <h2>Khóa học của tôi</h2>
              <form
                className="panel"
                onSubmit={create}
              >
                <label>
                  Tiêu đề
                  <input
                    name="title"
                    required
                    maxLength={160}
                  />
                </label>
                <label>
                  Trình độ
                  <select name="level">
                    {['A1', 'A2', 'B1', 'B2', 'C1', 'C2'].map(l => (
                      <option key={l}>{l}</option>
                    ))}
                  </select>
                </label>
                <label>
                  Mô tả ngắn
                  <textarea
                    name="summary"
                    maxLength={2000}
                  />
                </label>
                <label>
                  Mục tiêu
                  <textarea
                    name="objective"
                    maxLength={1000}
                  />
                </label>
                <fieldset>
                  <legend>Chủ đề (tối đa 3)</legend>
                  {topics.map(t => (
                    <label key={t.slug}>
                      <input
                        type="checkbox"
                        checked={selectedTopics.includes(t.slug)}
                        disabled={
                          !selectedTopics.includes(t.slug) &&
                          selectedTopics.length >= 3
                        }
                        onChange={() => toggleTopic(t.slug)}
                      />{' '}
                      {t.name}
                    </label>
                  ))}
                </fieldset>
                <button disabled={busy}>Tạo bản nháp</button>
              </form>
            </section>
          )}
          {space === 'moderation' && actor && has('admin.access') && (
            <EngagementModerationPage
              key={actor.id}
              actor={actor}
              onDenied={refreshActor}
            />
          )}
          {space === 'governance' && actor && has('admin.access') && (
            <GovernancePage
              key={actor.id}
              actor={actor}
              onDenied={refreshActor}
            />
          )}
          {space === 'own-reports' && actorId && !has('admin.access') && (
            <OwnReportsPanel
              key={actorId}
              accountId={actorId}
              teacher={isTeacher}
            />
          )}
          {space === 'teacher-analytics' &&
            isTeacher &&
            actorId &&
            has('teachers.analytics.read') && (
              <TeacherAnalyticsPage
                key={actorId}
                accountId={actorId}
              />
            )}
          {space === 'admin-analytics' &&
            actor &&
            has('admin.access') &&
            has('analytics.read') && (
              <AdminAnalyticsPage
                key={actor.id}
                actor={actor}
                onDenied={refreshActor}
              />
            )}
          {space === 'scoring-policies' &&
            actor &&
            has('admin.access') &&
            has('system.configure') && (
              <ScoringPoliciesPage
                key={actor.id}
                actor={actor}
                onDenied={refreshActor}
              />
            )}
          {space === 'teacher-analytics-seal' &&
            actorId &&
            has('admin.access') &&
            has('teachers.analytics.read') &&
            has('system.configure') && (
              <TeacherAnalyticsSealPage
                key={actorId}
                accountId={actorId}
              />
            )}
          {space === 'teacher-course-scope' &&
            actor &&
            has('admin.access') &&
            has('teachers.assign') && (
              <TeacherCourseScopePage
                key={actor.id}
                actor={actor}
              />
            )}
          {space === 'report-moderation' &&
            actor &&
            has('admin.access') &&
            has('reports.read') && (
              <ReportModerationPage
                key={actor.id}
                actor={actor}
              />
            )}
          {space === 'mfa' && actor && has('admin.access') && (
            <AdminMfaPage
              key={actor.id}
              accountId={actor.id}
            />
          )}
          {space === 'teacher-applications' &&
            actor &&
            has('admin.access') &&
            has('teachers.applications.review') && (
              <TeacherApplicationQueue
                key={actor.id}
                accountId={actor.id}
                permissions={actor.permissions}
                onDenied={refreshActor}
              />
            )}
          {space === 'teacher-applications' &&
            (!has('admin.access') || !has('teachers.applications.review')) && (
              <p role="alert">Bạn không có quyền xem hồ sơ Teacher.</p>
            )}
          {space === 'roles' &&
            actor &&
            has('admin.access') &&
            has('roles.manage') && (
              <RoleInventoryPage
                key={actor.id}
                accountId={actor.id}
                onUnauthorized={clearSession}
              />
            )}
          {space === 'roles' &&
            (!has('admin.access') || !has('roles.manage')) && (
              <p role="alert">Bạn không có quyền quản lý role.</p>
            )}
          {space === 'takedown' &&
            actor &&
            has('admin.access') &&
            has('content.unpublish') && (
              <AdminTakedownPage
                key={actor.id}
                accountId={actor.id}
                refreshKey={adminRefresh}
                onDenied={refreshActor}
              />
            )}
          {space === 'takedown' &&
            (!has('admin.access') || !has('content.unpublish')) && (
              <p role="alert">Bạn không có quyền gỡ phiên bản.</p>
            )}
          {space === 'admin' &&
            actor &&
            has('admin.access') &&
            has('content.review') && (
              <AdminReviewQueue
                key={actor.id}
                accountId={actor.id}
                permissions={actor.permissions}
                refreshKey={adminRefresh}
                refreshing={busy || loading}
                onDenied={refreshActor}
              />
            )}
          {space === 'admin' &&
            (!has('admin.access') || !has('content.review')) && (
              <p role="alert">Bạn không có quyền kiểm duyệt.</p>
            )}
          {actor &&
            space === 'studio' &&
            has('content.create') &&
            !draftPreview &&
            courses.map(c => (
              <article
                className="panel"
                key={c.id}
              >
                <span className="tag">
                  {c.level} · {statuses[c.status] ?? c.status}
                  {c.versionNumber ? ` · Phiên bản ${c.versionNumber}` : ''}
                </span>
                <h3>{c.title}</h3>
                {c.summary && <p className="breakable">{c.summary}</p>}
                {c.objective && (
                  <p className="breakable">Mục tiêu: {c.objective}</p>
                )}
                {c.topics?.length > 0 && (
                  <p>{c.topics.map(t => t.name).join(' · ')}</p>
                )}
                {c.reviewNote && <p>Lý do trả lại: {c.reviewNote}</p>}
                <CourseSections
                  course={c}
                  busy={busy || cloning}
                  mutate={mutate}
                  onPreview={setDraftPreview}
                  scoringAccountId={
                    isTeacher && has('content.scoring.configure')
                      ? actor.id
                      : undefined
                  }
                  mediaAccountId={isTeacher ? actor.id : undefined}
                />
                {c.status === 'Published' && (
                  <button
                    type="button"
                    className="secondary"
                    disabled={busy || cloning || loading}
                    onClick={() => void cloneCourse(c)}
                  >
                    Tạo bản nháp từ phiên bản này
                  </button>
                )}
                {space === 'studio' &&
                  ['Draft', 'ChangesRequested'].includes(c.status) && (
                    <button
                      className="secondary"
                      disabled={busy || !c.lessons.length}
                      onClick={() =>
                        mutate(`/studio/courses/${c.id}/submit`, {
                          revision: c.revision,
                        })
                      }
                    >
                      Gửi duyệt
                    </button>
                  )}
              </article>
            ))}
        </main>
      </div>
      {authMode && (
        <AuthModal
          mode={authMode}
          onNavigate={setAuthMode}
          onClose={closeAuth}
          loginState={{
            pending: loginPending,
            error: loginError,
            submit: login,
          }}
        />
      )}
    </>
  );
}
