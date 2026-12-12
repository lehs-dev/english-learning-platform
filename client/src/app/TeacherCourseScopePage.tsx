import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { Actor } from '../shared/api';
import type { Scope } from './types/TeacherCourseScope/Scope';

const root = '/admin/teacher-course-scopes';
export function TeacherCourseScopePage({ actor }: { actor: Actor }) {
  const [teacherId, setTeacherId] = useState(''),
    [versionId, setVersionId] = useState('');
  const [loaded, setLoaded] = useState(false),
    [scope, setScope] = useState<Scope | null>(null);
  const [error, setError] = useState(''),
    [busy, setBusy] = useState(false);
  const generation = useRef(0);
  function reset() {
    generation.current++;
    setScope(null);
    setLoaded(false);
    setError('');
  }
  useEffect(() => {
    const refresh = () => {
      generation.current++;
      setScope(null);
      setLoaded(false);
    };
    window.addEventListener('focus', refresh);
    return () => {
      generation.current++;
      window.removeEventListener('focus', refresh);
    };
  }, [actor.id]);
  async function execute(action: () => Promise<Scope | Record<string, never>>) {
    const g = ++generation.current;
    setBusy(true);
    setScope(null);
    setLoaded(false);
    setError('');
    try {
      const value = await action();
      const current = await api<Actor>('/auth/me');
      if (
        current.id !== actor.id ||
        !current.permissions.includes('admin.access') ||
        !current.permissions.includes('teachers.assign')
      )
        throw new Error('Quyền đã thay đổi.');
      if (g === generation.current) {
        setScope('revision' in value ? (value as Scope) : null);
        setLoaded(true);
      }
    } catch (e) {
      if (g === generation.current)
        setError(
          e instanceof ApiError && e.status === 403
            ? 'Cần quyền phân công và xác minh MFA hiện hành.'
            : e instanceof Error
              ? e.message
              : 'Yêu cầu thất bại.'
        );
    } finally {
      setBusy(false);
    }
  }
  function load(e: FormEvent) {
    e.preventDefault();
    void execute(() =>
      api<Scope>(
        root +
          '?teacherId=' +
          encodeURIComponent(teacherId) +
          '&versionId=' +
          encodeURIComponent(versionId)
      )
    );
  }
  function save(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const d = new FormData(e.currentTarget);
    if (
      !window.confirm(
        'Thay đổi scope sẽ thu hồi consent cũ và yêu cầu duyệt lại hồ sơ Teacher. Tiếp tục?'
      )
    )
      return;
    const body = {
      expectedAccountId: actor.id,
      teacherId,
      anchorVersionId: versionId,
      expectedRevision: scope?.revision ?? null,
      authoring: d.get('authoring') === 'on',
      guidance: d.get('guidance') === 'on',
      analytics: d.get('analytics') === 'on',
      reason: d.get('reason'),
    };
    void execute(() => api<Scope>(root, body));
  }
  return (
    <section
      className="panel"
      aria-label="Phân công Teacher theo khóa học"
    >
      <h2>Phân công Teacher theo khóa học</h2>
      <p>
        Nhập ID Teacher và ID phiên bản khóa học đã xác minh. Phân công không
        chuyển ownership, không cấp quyền xem lịch sử riêng.
      </p>
      <form onSubmit={load}>
        <label>
          Teacher ID
          <input
            required
            value={teacherId}
            onChange={e => {
              reset();
              setTeacherId(e.target.value.trim());
            }}
            disabled={busy}
          />
        </label>
        <label>
          Course version ID
          <input
            required
            value={versionId}
            onChange={e => {
              reset();
              setVersionId(e.target.value.trim());
            }}
            disabled={busy}
          />
        </label>
        <button disabled={busy}>Tải phân công</button>
      </form>
      {error && <p role="alert">{error}</p>}
      {loaded && (
        <form
          key={scope?.revision ?? 'new'}
          onSubmit={save}
        >
          <label>
            <input
              type="checkbox"
              name="authoring"
              defaultChecked={scope?.authoring}
            />{' '}
            Authoring
          </label>
          <label>
            <input
              type="checkbox"
              name="guidance"
              defaultChecked={scope?.guidance}
            />{' '}
            Guidance
          </label>
          <label>
            <input
              type="checkbox"
              name="analytics"
              defaultChecked={scope?.analytics}
            />{' '}
            Analytics (chỉ scope, vẫn cần grant riêng)
          </label>
          <label>
            Lý do phân công
            <textarea
              name="reason"
              required
              maxLength={500}
            />
          </label>
          <button disabled={busy}>Lưu phân công</button>
        </form>
      )}
    </section>
  );
}
