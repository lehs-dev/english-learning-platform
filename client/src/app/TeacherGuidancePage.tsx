import { ReportForm } from './CourseFeedbackPanel';
import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { Actor } from '../shared/api';
import type { Assignment } from './types/TeacherGuidance/Assignment';
import type { JoinReceipt } from './types/TeacherGuidance/JoinReceipt';
import type { Offering } from './types/TeacherGuidance/Offering';
import type { Page } from './types/TeacherGuidance/Page';
import type { PublicOffering } from './types/TeacherGuidance/PublicOffering';
import type { Relationship } from './types/TeacherGuidance/Relationship';
import type { ScopedProgress } from './types/TeacherGuidance/ScopedProgress';
import type { TransferChoice } from './types/TeacherGuidance/TransferChoice';

function errorText(e: unknown) {
  if (e instanceof ApiError && e.status === 409)
    return 'Trạng thái đã thay đổi hoặc hết chỗ. Tải lại dữ liệu.';
  if (e instanceof ApiError && [401, 403, 404].includes(e.status))
    return 'Tài nguyên hoặc quyền hiện hành không còn khả dụng.';
  return e instanceof Error ? e.message : 'Yêu cầu thất bại.';
}
function capacity(data: FormData) {
  const raw = String(data.get('capacity') ?? '');
  return raw === '' ? null : Number(raw);
}

export function TeacherOfferings({ accountId }: { accountId: string }) {
  const [courses, setCourses] = useState<{ courseId: string; title: string }[]>(
    []
  );
  const [data, setData] = useState<Page<Offering> | null>(null);
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true;
    setData(null);
    setCourses([]);
    setError('');
    Promise.all([
      api<Page<Offering>>('/teacher/guidance/offerings?page=' + page),
      api<{ courseId: string; title: string }[]>('/teacher/guidance/courses'),
    ])
      .then(([rows, owned]) => {
        if (active) {
          setData(rows);
          setCourses(owned);
        }
      })
      .catch(e => {
        if (active) setError(errorText(e));
      });
    return () => {
      active = false;
    };
  }, [accountId, page, refresh]);
  async function save(event: FormEvent<HTMLFormElement>, offering?: Offering) {
    event.preventDefault();
    const d = new FormData(event.currentTarget);
    setBusy(true);
    setError('');
    try {
      await api(
        '/teacher/guidance/offerings' + (offering ? '/' + offering.id : ''),
        {
          expectedAccountId: accountId,
          courseId: offering?.courseId ?? d.get('courseId'),
          expectedRevision: offering?.revision ?? null,
          capacity: capacity(d),
          open: d.get('open') === 'on',
        }
      );
      setRefresh(x => x + 1);
    } catch (e) {
      setData(null);
      setCourses([]);
      setError(errorText(e));
    } finally {
      setBusy(false);
    }
  }
  const logical = Array.from(
    new Map(courses.map(c => [c.courseId, c])).values()
  );
  return (
    <section className="panel">
      <h2>Khóa học hướng dẫn</h2>
      <p>
        Mở đăng ký trên khóa học do bạn sở hữu hoặc được phân công hướng dẫn,
        với hồ sơ công khai đã duyệt. Đóng đăng ký không kết thúc quan hệ hiện
        hữu.
      </p>
      <button
        className="secondary"
        disabled={busy}
        onClick={() => setRefresh(x => x + 1)}
      >
        Tải lại offering
      </button>
      {error && <p role="alert">{error}</p>}
      {!data && !error && <p role="status">Đang tải...</p>}
      {data && (
        <>
          {logical.length === 0 ? (
            <p>Chưa có khóa học được phép hướng dẫn.</p>
          ) : (
            <form onSubmit={e => void save(e)}>
              <label htmlFor="teacher-offering-course">Khóa học</label>
              <select
                id="teacher-offering-course"
                name="courseId"
                required
              >
                {logical.map(c => (
                  <option
                    value={c.courseId}
                    key={c.courseId}
                  >
                    {c.title}
                  </option>
                ))}
              </select>
              <label>
                Số chỗ (để trống = không giới hạn)
                <input
                  name="capacity"
                  type="number"
                  min={1}
                  step={1}
                />
              </label>
              <label>
                <input
                  name="open"
                  type="checkbox"
                />{' '}
                Mở đăng ký
              </label>
              <button disabled={busy}>Tạo offering</button>
            </form>
          )}
          {data.items.length === 0 && <p>Chưa có offering.</p>}
          {data.items.map(item => (
            <article
              className="panel"
              key={item.revision}
            >
              <h3>{item.title}</h3>
              <p>
                {item.open ? 'Đang mở đăng ký' : 'Đã đóng đăng ký'} ·{' '}
                {item.activeRelationships} quan hệ đang hoạt động
              </p>
              <p>
                {item.activeVersionId
                  ? 'Có phiên bản xuất bản'
                  : 'Chưa có phiên bản khả dụng'}
              </p>
              <form onSubmit={e => void save(e, item)}>
                <label>
                  Số chỗ
                  <input
                    name="capacity"
                    type="number"
                    min={1}
                    step={1}
                    defaultValue={item.capacity ?? ''}
                  />
                </label>
                <label>
                  <input
                    name="open"
                    type="checkbox"
                    defaultChecked={item.open}
                  />{' '}
                  Mở đăng ký
                </label>
                <button disabled={busy}>Cập nhật offering</button>
              </form>
            </article>
          ))}
          <button
            disabled={busy || page <= 1}
            onClick={() => setPage(x => x - 1)}
          >
            Trang trước
          </button>
          <button
            disabled={busy || page * data.pageSize >= data.total}
            onClick={() => setPage(x => x + 1)}
          >
            Trang sau
          </button>
        </>
      )}
    </section>
  );
}

export function PublicGuidedOfferings({
  profileId,
  accountId,
  onJoined,
}: {
  profileId: string;
  accountId?: string;
  onJoined?: () => void;
}) {
  const [data, setData] = useState<Page<PublicOffering> | null>(null);
  const [page, setPage] = useState(1);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [refresh, setRefresh] = useState(0);
  const request = useRef<{ fingerprint: string; id: string } | null>(null);
  const mounted = useRef(true);
  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
    };
  }, []);
  useEffect(() => {
    let active = true;
    setData(null);
    setError('');
    api<Page<PublicOffering>>(
      '/catalog/teachers/' + profileId + '/offerings?page=' + page
    )
      .then(value => {
        if (active) setData(value);
      })
      .catch(e => {
        if (active) setError(errorText(e));
      });
    return () => {
      active = false;
    };
  }, [profileId, accountId, page, refresh]);
  async function join(event: FormEvent<HTMLFormElement>, item: PublicOffering) {
    event.preventDefault();
    if (!accountId) return;
    const d = new FormData(event.currentTarget);
    const input = {
      expectedAccountId: accountId,
      expectedCourseVersionId: item.courseVersionId,
      expectedOfferingRevision: item.revision,
      consent: d.get('consent') === 'on',
      sharingPolicyVersion: 'guided/1',
      alias: String(d.get('alias') ?? '').trim(),
    };
    const fingerprint = JSON.stringify([item.id, input]);
    if (request.current?.fingerprint !== fingerprint)
      request.current = { fingerprint, id: crypto.randomUUID() };
    setBusy(true);
    setError('');
    try {
      await api<JoinReceipt>('/guided/offerings/' + item.id + '/join', {
        ...input,
        requestId: request.current.id,
      });
      request.current = null;
      if (mounted.current) onJoined?.();
    } catch (e) {
      setData(null);
      setError(errorText(e));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section>
      <h3>Khóa học có gia sư</h3>
      <button
        className="secondary"
        disabled={busy}
        onClick={() => setRefresh(x => x + 1)}
      >
        Tải lại khóa học
      </button>
      {error && <p role="alert">{error}</p>}
      {!data && !error && <p role="status">Đang tải...</p>}
      {data && (
        <>
          {data.items.length === 0 && <p>Chưa có offering khả dụng.</p>}
          {data.items.map(item => (
            <article
              className="panel"
              key={item.id}
            >
              <h4>
                {item.title} · {item.level}
              </h4>
              <p>{item.hasSeat ? 'Có thể đăng ký' : 'Hết chỗ'}</p>
              {accountId && item.hasSeat ? (
                <form onSubmit={e => void join(e, item)}>
                  <label>
                    Tên chia sẻ với gia sư
                    <input
                      name="alias"
                      required
                      maxLength={80}
                    />
                  </label>
                  <p>
                    Gia sư chỉ được xem alias, khóa học này và tiến độ được phép
                    từ các phiên bắt đầu sau khi đăng ký. Không chia sẻ lịch sử
                    tự học trước đó, email, câu trả lời chi tiết hay dữ liệu
                    khác. Bạn có thể kết thúc quan hệ mà vẫn giữ lịch sử học.
                  </p>
                  <label>
                    <input
                      name="consent"
                      type="checkbox"
                      required
                    />{' '}
                    Tôi đồng ý đăng ký và chia sẻ phạm vi trên.
                  </label>
                  <button disabled={busy}>Đăng ký học với gia sư</button>
                </form>
              ) : (
                !accountId && <p>Đăng nhập Learner để đăng ký.</p>
              )}
            </article>
          ))}
          <button
            disabled={busy || page <= 1}
            onClick={() => setPage(x => x - 1)}
          >
            Trang trước
          </button>
          <button
            disabled={busy || page * data.pageSize >= data.total}
            onClick={() => setPage(x => x + 1)}
          >
            Trang sau
          </button>
        </>
      )}
    </section>
  );
}

function ScopedProgressPanel({
  accountId,
  relationshipId,
  onClose,
}: {
  accountId: string;
  relationshipId: string;
  onClose: () => void;
}) {
  const [page, setPage] = useState(1);
  const [data, setData] = useState<ScopedProgress | null>(null);
  const [error, setError] = useState('');
  const [refresh, setRefresh] = useState(0);
  useEffect(() => {
    const controller = new AbortController();
    setData(null);
    setError('');
    async function load() {
      try {
        const result = await api<ScopedProgress>(
          '/teacher/guidance/relationships/' +
            relationshipId +
            '/progress?page=' +
            page,
          undefined,
          controller.signal
        );
        const actor = await api<Actor>(
          '/auth/me',
          undefined,
          controller.signal
        );
        if (
          !controller.signal.aborted &&
          actor.id === accountId &&
          actor.permissions.includes('teachers.progress.read-scoped') &&
          actor.permissions.includes('teachers.relationships.manage-own') &&
          result.relationshipId === relationshipId
        )
          setData(result);
        else if (!controller.signal.aborted)
          setError('Tài khoản hoặc quyền đã thay đổi.');
      } catch (e) {
        if (!controller.signal.aborted) {
          setData(null);
          setError(errorText(e));
        }
      }
    }
    void load();
    return () => controller.abort();
  }, [accountId, relationshipId, page, refresh]);
  return (
    <section
      className="panel"
      aria-label="Tiến độ trong phạm vi hướng dẫn"
    >
      <h3>Tiến độ trong phạm vi hướng dẫn</h3>
      <button
        className="secondary"
        onClick={onClose}
      >
        Đóng tiến độ
      </button>
      <button
        className="secondary"
        onClick={() => {
          setData(null);
          setRefresh(x => x + 1);
        }}
      >
        Tải lại tiến độ
      </button>
      {error && <p role="alert">{error}</p>}
      {!data && !error && <p role="status">Đang tải...</p>}
      {data && (
        <>
          <p>
            {data.alias} · {data.courseTitle}
          </p>
          <p>
            Chỉ các hoạt động đã ghi nhận của phiên bắt đầu từ lúc đồng ý chia
            sẻ. Thời gian trước khi có ghi nhận theo phiên không được ước tính.
          </p>
          {data.lessons.items.map(lesson => (
            <article
              key={lesson.lessonId}
              className="panel"
            >
              <h4>{lesson.title}</h4>
              <p>
                {lesson.completed ? 'Đã hoàn thành' : 'Chưa hoàn thành'} ·{' '}
                {lesson.passed === null
                  ? 'Chưa có kết quả chấm điểm'
                  : lesson.passed
                    ? 'Đạt'
                    : 'Chưa đạt'}
              </p>
              <p>
                Điểm cao nhất:{' '}
                {lesson.bestScorePercent === null
                  ? '—'
                  : lesson.bestScorePercent.toLocaleString('vi-VN', {
                      maximumFractionDigits: 2,
                    }) + '%'}
              </p>
              <p>Thời gian học ghi nhận: {lesson.activeSeconds} giây</p>
              <p>
                Lần học gần nhất:{' '}
                {lesson.lastStudiedAt
                  ? new Date(lesson.lastStudiedAt).toLocaleString('vi-VN')
                  : '—'}
              </p>
            </article>
          ))}
          <button
            disabled={page <= 1}
            onClick={() => {
              setData(null);
              setPage(x => x - 1);
            }}
          >
            Trang tiến độ trước
          </button>
          <button
            disabled={page * data.lessons.pageSize >= data.lessons.total}
            onClick={() => {
              setData(null);
              setPage(x => x + 1);
            }}
          >
            Trang tiến độ sau
          </button>
        </>
      )}
    </section>
  );
}
const assignmentLabels: Record<Assignment['status'], string> = {
  Pending: 'Chưa hoàn thành',
  Overdue: 'Quá hạn',
  Completed: 'Đã hoàn thành',
  Late: 'Hoàn thành muộn',
  Cancelled: 'Đã hủy',
  Unavailable: 'Không khả dụng',
};

function AssignmentPanel({
  accountId,
  relationship,
  teacher,
  timeZone,
  onStart,
}: {
  accountId: string;
  relationship: Relationship;
  teacher: boolean;
  timeZone?: string;
  onStart?: (enrollment: string, lesson: string) => void;
}) {
  const path =
    (teacher ? '/teacher/guidance/relationships/' : '/guided/relationships/') +
    relationship.id +
    '/assignments';
  const [page, setPage] = useState(1);
  const [data, setData] = useState<Page<Assignment> | null>(null);
  const [refresh, setRefresh] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const request = useRef<{ fingerprint: string; id: string } | null>(null);
  const lifetime = useRef(false);
  const lock = useRef(false);
  const zone = timeZone ?? Intl.DateTimeFormat().resolvedOptions().timeZone;
  function date(value: string | null) {
    return value
      ? new Date(value).toLocaleString('vi-VN', { timeZone: zone })
      : 'Không đặt hạn';
  }
  useEffect(() => {
    lifetime.current = true;
    return () => {
      lifetime.current = false;
    };
  }, []);
  useEffect(() => {
    const controller = new AbortController();
    setData(null);
    setError('');
    async function load() {
      try {
        const result = await api<Page<Assignment>>(
          path + '?page=' + page,
          undefined,
          controller.signal
        );
        const actor = await api<Actor>(
          '/auth/me',
          undefined,
          controller.signal
        );
        if (controller.signal.aborted) return;
        if (
          actor.id !== accountId ||
          (teacher &&
            (!actor.permissions.includes(
              'teachers.assignments.manage-scoped'
            ) ||
              !actor.permissions.includes(
                'teachers.relationships.manage-own'
              ))) ||
          result.items.some(a => a.relationshipId !== relationship.id)
        ) {
          setError('Tài khoản hoặc quyền đã thay đổi.');
          return;
        }
        setData(result);
      } catch (e) {
        if (!controller.signal.aborted) setError(errorText(e));
      }
    }
    void load();
    return () => controller.abort();
  }, [path, accountId, relationship.id, teacher, page, refresh]);

  async function perform(action: () => Promise<unknown>) {
    if (lock.current) return;
    lock.current = true;
    setBusy(true);
    setError('');
    try {
      await action();
      if (lifetime.current) {
        request.current = null;
        setData(null);
        setRefresh(n => n + 1);
      }
    } catch (e) {
      if (lifetime.current) {
        setData(null);
        setError(errorText(e));
      }
    } finally {
      lock.current = false;
      if (lifetime.current) setBusy(false);
    }
  }
  function create(event: FormEvent<HTMLFormElement>, previous?: Assignment) {
    event.preventDefault();
    const d = new FormData(event.currentTarget);
    const raw = String(d.get('dueAt') ?? '');
    const due = raw ? new Date(raw) : null;
    if (due && !Number.isFinite(due.getTime())) {
      setError('Hạn không hợp lệ.');
      return;
    }
    const input = {
      expectedAccountId: accountId,
      expectedRelationshipRevision: relationship.revision,
      lessonId: previous?.lessonId ?? String(d.get('lessonId') ?? ''),
      instructions: String(d.get('instructions') ?? '').trim(),
      dueAt: due?.toISOString() ?? null,
      requirePass: d.get('requirePass') === 'on',
      previousAssignmentId: previous?.id ?? null,
      expectedPreviousRevision: previous?.revision ?? null,
    };
    const fingerprint = JSON.stringify(input);
    if (request.current?.fingerprint !== fingerprint)
      request.current = { fingerprint, id: crypto.randomUUID() };
    const requestId = request.current.id;
    void perform(() => api(path, { ...input, requestId }));
  }
  function change(
    event: FormEvent<HTMLFormElement>,
    item: Assignment,
    feedback: boolean
  ) {
    event.preventDefault();
    const d = new FormData(event.currentTarget);
    void perform(() =>
      api(path + '/' + item.id + (feedback ? '/feedback' : '/cancel'), {
        expectedAccountId: accountId,
        expectedRevision: item.revision,
        text: String(d.get('text') ?? ''),
      })
    );
  }
  function createForm(previous?: Assignment) {
    return (
      <form onSubmit={e => create(e, previous)}>
        {!previous && (
          <label>
            Bài học giao
            <select
              name="lessonId"
              required
            >
              {relationship.lessons.map(l => (
                <option
                  key={l.id}
                  value={l.id}
                >
                  {l.title}
                </option>
              ))}
            </select>
          </label>
        )}
        <label>
          Hướng dẫn bài giao
          <textarea
            name="instructions"
            required
            maxLength={2000}
          />
        </label>
        <label>
          Hạn bài giao ({zone})
          <input
            name="dueAt"
            type="datetime-local"
          />
        </label>
        <label>
          <input
            name="requirePass"
            type="checkbox"
          />{' '}
          Yêu cầu đạt điểm (chỉ bài có chấm điểm)
        </label>
        <button disabled={busy}>
          {previous ? 'Giao lại bài' : 'Giao bài'}
        </button>
      </form>
    );
  }
  return (
    <section
      className="panel"
      aria-label={teacher ? 'Quản lý bài giao' : 'Thông báo bài được giao'}
    >
      <h4>{teacher ? 'Quản lý bài giao' : 'Thông báo bài được giao'}</h4>
      <button
        className="secondary"
        disabled={busy}
        onClick={() => {
          setData(null);
          setRefresh(x => x + 1);
        }}
      >
        Tải lại bài giao
      </button>
      {error && <p role="alert">{error}</p>}
      {!data && !error && <p role="status">Đang tải bài giao...</p>}
      {data && (
        <>
          {teacher &&
            relationship.status === 'Active' &&
            relationship.lessons.length > 0 &&
            page === 1 &&
            createForm()}
          {data.total === 0 && <p>Chưa có bài được giao.</p>}
          {data.items.map(item => (
            <div
              className="panel"
              key={item.revision}
            >
              <h5>
                {item.lessonTitle} · {assignmentLabels[item.status]}
              </h5>
              <p className="breakable">{item.instructions}</p>
              <p>
                Đã giao: {date(item.assignedAt)} · Hạn: {date(item.dueAt)} ·{' '}
                {item.requirePass ? 'Cần đạt điểm' : 'Cần hoàn thành'}
              </p>
              {item.completedAt && <p>Hoàn thành: {date(item.completedAt)}</p>}
              {item.cancelReason && <p>Lý do hủy: {item.cancelReason}</p>}
              {item.feedback && <p>Nhận xét gia sư: {item.feedback}</p>}
              {!teacher &&
                item.available &&
                (item.status === 'Pending' || item.status === 'Overdue') && (
                  <>
                    <p>
                      Chỉ phiên bắt đầu sau lúc giao mới được tính. Nếu có phiên
                      cũ, hoàn thành hoặc chủ động bắt đầu lại bằng công cụ học
                      chung.
                    </p>
                    <button
                      disabled={busy}
                      onClick={() =>
                        onStart?.(relationship.enrollmentId, item.lessonId)
                      }
                    >
                      Học bài được giao
                    </button>
                  </>
                )}
              {teacher &&
                item.available &&
                (item.status === 'Pending' || item.status === 'Overdue') && (
                  <form onSubmit={e => change(e, item, false)}>
                    <label>
                      Lý do hủy bài giao
                      <textarea
                        name="text"
                        maxLength={500}
                      />
                    </label>
                    <button disabled={busy}>Hủy bài giao (giữ lịch sử)</button>
                  </form>
                )}
              {teacher &&
                item.available &&
                (item.status === 'Completed' || item.status === 'Late') && (
                  <form onSubmit={e => change(e, item, true)}>
                    <label>
                      Nhận xét bài giao
                      <textarea
                        name="text"
                        required
                        maxLength={1000}
                        defaultValue={item.feedback ?? ''}
                      />
                    </label>
                    <button disabled={busy}>Lưu nhận xét</button>
                  </form>
                )}
              {teacher &&
                item.status === 'Cancelled' &&
                !data.items.some(x => x.previousAssignmentId === item.id) &&
                createForm(item)}
            </div>
          ))}
          <button
            disabled={busy || page <= 1}
            onClick={() => setPage(x => x - 1)}
          >
            Trang bài giao trước
          </button>
          <button
            disabled={busy || page * data.pageSize >= data.total}
            onClick={() => setPage(x => x + 1)}
          >
            Trang bài giao sau
          </button>
        </>
      )}
    </section>
  );
}
function TransferPanel({
  accountId,
  previous,
  onDone,
}: {
  accountId: string;
  previous: Relationship;
  onDone: () => void;
}) {
  const [data, setData] = useState<Page<TransferChoice> | null>(null),
    [page, setPage] = useState(1);
  const [error, setError] = useState(''),
    [busy, setBusy] = useState(false);
  const request = useRef<{ fingerprint: string; id: string } | null>(null),
    alive = useRef(true),
    locked = useRef(false);
  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);
  useEffect(() => {
    const controller = new AbortController();
    setData(null);
    setError('');
    api<Page<TransferChoice>>(
      '/guided/relationships/' + previous.id + '/transfer-options?page=' + page,
      undefined,
      controller.signal
    )
      .then(value => {
        if (!controller.signal.aborted) setData(value);
      })
      .catch(e => {
        if (!controller.signal.aborted) setError(errorText(e));
      });
    return () => controller.abort();
  }, [accountId, previous.id, previous.revision, page]);
  async function submit(e: FormEvent<HTMLFormElement>, item: TransferChoice) {
    e.preventDefault();
    if (locked.current) return;
    const form = new FormData(e.currentTarget);
    const body = {
      expectedAccountId: accountId,
      expectedCourseVersionId: item.courseVersionId,
      expectedOfferingRevision: item.revision,
      previousRelationshipId: previous.id,
      expectedPreviousRevision: previous.revision,
      consent: form.get('consent') === 'on',
      sharingPolicyVersion: 'guided/1',
      alias: String(form.get('alias') ?? '').trim(),
    };
    const fingerprint = JSON.stringify([item.id, body]);
    if (request.current?.fingerprint !== fingerprint)
      request.current = { fingerprint, id: crypto.randomUUID() };
    locked.current = true;
    setBusy(true);
    setError('');
    try {
      const receipt = await api<JoinReceipt>(
        '/guided/offerings/' + item.id + '/join',
        {
          ...body,
          requestId: request.current.id,
        }
      );
      const actor = await api<Actor>('/auth/me');
      if (
        actor.id !== accountId ||
        receipt.enrollmentId !== previous.enrollmentId ||
        receipt.courseVersionId !== previous.courseVersionId
      )
        throw new Error('Thông tin tài khoản hoặc ghi danh đã thay đổi.');
      if (alive.current) onDone();
    } catch (e) {
      if (alive.current) setError(errorText(e));
    } finally {
      locked.current = false;
      if (alive.current) setBusy(false);
    }
  }
  return (
    <section aria-label="Chuyển gia sư">
      <h4>Chọn gia sư mới</h4>
      <p>
        Giữ khóa học, phiên bản và lịch sử của bạn. Gia sư mới chỉ được xem hoạt
        động đủ điều kiện từ lúc bạn đồng ý lại; không nhận lịch sử, nhận xét
        hay alias cũ.
      </p>
      {error && <p role="alert">{error}</p>}
      {data && (
        <>
          {data.items.length === 0 && <p>Chưa có gia sư khác khả dụng.</p>}
          {data.items.map(item => (
            <form
              key={item.id}
              onSubmit={e => void submit(e, item)}
            >
              <h4>
                {item.teacherName} · {item.courseTitle}
              </h4>
              {item.hasSeat ? (
                <>
                  <label>
                    Tên chia sẻ mới
                    <input
                      name="alias"
                      required
                      maxLength={80}
                    />
                  </label>
                  <label>
                    <input
                      name="consent"
                      type="checkbox"
                      required
                    />{' '}
                    Tôi đồng ý chia sẻ phạm vi hướng dẫn từ lần đăng ký mới.
                  </label>
                  <button disabled={busy}>Xác nhận chuyển gia sư</button>
                </>
              ) : (
                <p>Hết chỗ</p>
              )}
            </form>
          ))}
          <button
            disabled={busy || page <= 1}
            onClick={() => setPage(p => p - 1)}
          >
            Trang trước
          </button>
          <button
            disabled={busy || page * data.pageSize >= data.total}
            onClick={() => setPage(p => p + 1)}
          >
            Trang sau
          </button>
        </>
      )}
    </section>
  );
}

export function GuidedRelationships({
  accountId,
  teacher,
  showProgress = false,
  showAssignments = false,
  timeZone,
  onStart,
}: {
  accountId: string;
  teacher: boolean;
  showProgress?: boolean;
  showAssignments?: boolean;
  timeZone?: string;
  onStart?: (enrollment: string, lesson: string) => void;
}) {
  const path = teacher
    ? '/teacher/guidance/relationships'
    : '/guided/relationships';
  const [selectedProgress, setSelectedProgress] = useState<string | null>(null);
  const [selectedTransfer, setSelectedTransfer] = useState<string | null>(null);
  const [selectedAssignments, setSelectedAssignments] = useState<string | null>(
    null
  );
  const [data, setData] = useState<Page<Relationship> | null>(null);
  const [page, setPage] = useState(1);
  const [error, setError] = useState('');
  const [refresh, setRefresh] = useState(0);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true;
    setData(null);
    setError('');
    api<Page<Relationship>>(path + '?page=' + page)
      .then(value => {
        if (active) setData(value);
      })
      .catch(e => {
        if (active) setError(errorText(e));
      });
    return () => {
      active = false;
    };
  }, [path, accountId, page, refresh]);
  useEffect(() => {
    const revalidate = () => {
      setSelectedProgress(null);
      setSelectedAssignments(null);
      setSelectedTransfer(null);
      setData(null);
      setRefresh(x => x + 1);
    };
    window.addEventListener('focus', revalidate);
    return () => window.removeEventListener('focus', revalidate);
  }, [accountId]);
  useEffect(() => {
    setSelectedProgress(null);
    setSelectedAssignments(null);
    setSelectedTransfer(null);
  }, [accountId, showProgress, showAssignments, page, refresh]);
  async function end(event: FormEvent<HTMLFormElement>, item: Relationship) {
    event.preventDefault();
    const d = new FormData(event.currentTarget);
    setSelectedProgress(null);
    setBusy(true);
    setError('');
    try {
      await api(path + '/' + item.id + '/end', {
        expectedAccountId: accountId,
        expectedRevision: item.revision,
        reason: d.get('reason'),
      });
      setRefresh(x => x + 1);
    } catch (e) {
      setData(null);
      setError(errorText(e));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section className="panel">
      <h2>{teacher ? 'Học viên hướng dẫn' : 'Khóa học với gia sư'}</h2>
      <button
        className="secondary"
        disabled={busy}
        onClick={() => {
          setSelectedProgress(null);
          setData(null);
          setRefresh(x => x + 1);
        }}
      >
        Tải lại quan hệ
      </button>
      {error && <p role="alert">{error}</p>}
      {!data && !error && <p role="status">Đang tải...</p>}
      {data && (
        <>
          {data.items.length === 0 && <p>Chưa có quan hệ trong phạm vi.</p>}
          {data.items.map(item => (
            <article
              className="panel"
              key={item.id}
            >
              <h3>{item.courseTitle}</h3>
              <p>
                {teacher ? item.alias : item.teacherName} · {item.status}
              </p>
              <p>
                Đăng ký: {new Date(item.activatedAt).toLocaleString('vi-VN')}
              </p>
              {item.endedAt && (
                <p>
                  Kết thúc: {new Date(item.endedAt).toLocaleString('vi-VN')} ·{' '}
                  {item.endReason}
                </p>
              )}
              {!teacher && (
                <ul>
                  {item.lessons.map(l => (
                    <li key={l.id}>
                      {l.title}{' '}
                      <button
                        className="secondary"
                        onClick={() => onStart?.(item.enrollmentId, l.id)}
                      >
                        Học bài
                      </button>
                    </li>
                  ))}
                </ul>
              )}
              {teacher && showProgress && item.status === 'Active' && (
                <button
                  className="secondary"
                  onClick={() => setSelectedProgress(item.id)}
                >
                  Xem tiến độ
                </button>
              )}
              {teacher &&
                showProgress &&
                selectedProgress === item.id &&
                item.status === 'Active' && (
                  <ScopedProgressPanel
                    key={accountId + ':' + item.id}
                    accountId={accountId}
                    relationshipId={item.id}
                    onClose={() => setSelectedProgress(null)}
                  />
                )}
              {teacher && showAssignments && item.status === 'Active' && (
                <button
                  className="secondary"
                  onClick={() =>
                    setSelectedAssignments(x =>
                      x === item.id ? null : item.id
                    )
                  }
                >
                  Quản lý bài giao
                </button>
              )}
              {((teacher &&
                showAssignments &&
                selectedAssignments === item.id &&
                item.status === 'Active') ||
                !teacher) && (
                <AssignmentPanel
                  key={accountId + ':' + item.id}
                  accountId={accountId}
                  relationship={item}
                  teacher={teacher}
                  timeZone={timeZone}
                  onStart={onStart}
                />
              )}
              {(!teacher || item.status === 'Active') && (
                <ReportForm
                  key={'dispute:' + accountId + ':' + item.id}
                  accountId={accountId}
                  dispute
                  path={
                    (teacher
                      ? '/teacher/feedback/relationships/'
                      : '/feedback/relationships/') +
                    item.id +
                    '/dispute'
                  }
                />
              )}
              {!teacher && item.endedAt && (
                <button
                  className="secondary"
                  onClick={() =>
                    setSelectedTransfer(x => (x === item.id ? null : item.id))
                  }
                >
                  Chuyển gia sư
                </button>
              )}
              {!teacher && selectedTransfer === item.id && item.endedAt && (
                <TransferPanel
                  key={accountId + item.id}
                  accountId={accountId}
                  previous={item}
                  onDone={() => {
                    setSelectedTransfer(null);
                    setData(null);
                    setRefresh(x => x + 1);
                  }}
                />
              )}
              {item.status === 'Active' && (
                <form onSubmit={e => void end(e, item)}>
                  {teacher && (
                    <label>
                      Lý do kết thúc
                      <textarea
                        name="reason"
                        required
                        maxLength={1000}
                      />
                    </label>
                  )}
                  <button disabled={busy}>Kết thúc hướng dẫn</button>
                </form>
              )}
            </article>
          ))}
          <button
            disabled={busy || page <= 1}
            onClick={() => setPage(x => x - 1)}
          >
            Trang trước
          </button>
          <button
            disabled={busy || page * data.pageSize >= data.total}
            onClick={() => setPage(x => x + 1)}
          >
            Trang sau
          </button>
        </>
      )}
    </section>
  );
}
