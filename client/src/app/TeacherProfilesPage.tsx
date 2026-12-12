import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import { PublicGuidedOfferings } from './TeacherGuidancePage';
import type { Page } from './types/TeacherProfiles/Page';
import type { Profile } from './types/TeacherProfiles/Profile';
import type { PublicProfile } from './types/TeacherProfiles/PublicProfile';
import type { Suggestions } from './types/TeacherProfiles/Suggestions';

const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
const ownPath = '/teacher/public-profile';
const reviewPath = '/admin/teacher-profiles';
const publicPath = '/catalog/teachers';
const statusLabels: Record<string, string> = {
  Draft: 'Bản nháp',
  Pending: 'Chờ duyệt',
  Approved: 'Đã duyệt',
  Rejected: 'Từ chối',
  Returned: 'Yêu cầu sửa',
};

function ProfileCard({
  profile,
  avatarUrl,
}: {
  profile: PublicProfile;
  avatarUrl?: string;
}) {
  return (
    <div className="stack">
      {profile.hasAvatar && (
        <img
          className="academic-avatar-preview"
          alt={`Ảnh đại diện ${profile.displayName}`}
          src={avatarUrl ?? `/api/v1${publicPath}/${profile.id}/avatar`}
        />
      )}
      <h3 className="breakable">{profile.displayName}</h3>
      <p>{profile.levels.join(' · ')}</p>
      <p className="breakable">{profile.introduction}</p>
      <p className="breakable">
        <strong>Chuyên môn:</strong> {profile.specialties}
      </p>
      <p className="breakable">
        <strong>Kinh nghiệm tự khai:</strong> {profile.experience}
      </p>
      {profile.qualifications && (
        <p className="breakable">
          <strong>Bằng cấp:</strong> {profile.qualifications}
        </p>
      )}
    </div>
  );
}

function failure(error: unknown, academic = false) {
  if (error instanceof ApiError && error.status === 403)
    return academic
      ? 'Tài khoản hiện không có quyền thao tác hồ sơ.'
      : 'Cần quyền phù hợp và xác thực Admin nếu thao tác yêu cầu.';
  if (error instanceof ApiError && error.status === 409)
    return 'Dữ liệu đã thay đổi. Tải lại trước khi thử lại.';
  if (error instanceof ApiError && error.code === 'teacher_profile.invalid')
    return 'Điền đầy đủ các trường và chọn ít nhất một trình độ CEFR.';
  return error instanceof Error
    ? error.message
    : 'Không thực hiện được yêu cầu.';
}

export function TeacherProfileEditor({
  accountId,
  academic = false,
  displayName,
}: {
  accountId: string;
  academic?: boolean;
  displayName?: string;
}) {
  const [profile, setProfile] = useState<Profile | null>(null);
  const [ready, setReady] = useState(false);
  const [suggestions, setSuggestions] = useState<Suggestions | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [avatarFile, setAvatarFile] = useState<File | null>(null);
  const [refresh, setRefresh] = useState(0);
  useEffect(() => {
    let active = true;
    setProfile(null);
    setReady(false);
    setError('');
    setAvatarFile(null);
    setSuggestions(null);
    Promise.all([
      api<Profile | null>(ownPath),
      api<Suggestions | null>(ownPath + '/suggestions'),
    ])
      .then(([value, suggested]) => {
        if (active) {
          setProfile(value);
          setSuggestions(suggested);
          setReady(true);
        }
      })
      .catch(e => {
        if (active) setError(failure(e, academic));
      });
    return () => {
      active = false;
    };
  }, [accountId, refresh, academic]);
  async function mutate(path: string, body: object) {
    setBusy(true);
    setError('');
    try {
      setProfile(await api<Profile>(path, body));
      setAvatarFile(null);
    } catch (e) {
      setError(failure(e, academic));
      if (e instanceof ApiError && [401, 403].includes(e.status)) {
        setProfile(null);
        setReady(false);
      }
    } finally {
      setBusy(false);
    }
  }
  function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    void mutate(ownPath, {
      expectedAccountId: accountId,
      expectedRevision: profile?.revision ?? null,
      displayName: data.get('displayName'),
      introduction: data.get('introduction'),
      specialties: data.get('specialties'),
      experience: data.get('experience'),
      levels: data.getAll('levels'),
      qualifications: data.get('qualifications'),
    });
  }
  async function uploadAvatar(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!avatarFile || !profile || busy) return;
    setBusy(true);
    setError('');
    try {
      const { token } = await api<{ token: string }>('/auth/csrf');
      const query = new URLSearchParams({
        expectedAccountId: accountId,
        expectedRevision: profile.revision,
      });
      const response = await fetch(`/api/v1${ownPath}/avatar?${query}`, {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': avatarFile.type, 'X-CSRF-TOKEN': token },
        body: avatarFile,
      });
      const result = await response.json().catch(() => ({}));
      if (!response.ok)
        throw new ApiError(
          response.status,
          result.title || 'Không lưu được ảnh đại diện.',
          result.code
        );
      setProfile(result as Profile);
      setAvatarFile(null);
    } catch (e) {
      setError(failure(e, academic));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section
      className={academic ? 'study-card' : 'panel'}
      aria-label="Hồ sơ nghề nghiệp"
    >
      <h2>Hồ sơ nghề nghiệp</h2>
      <p>
        Bản đã duyệt sẽ xuất hiện công khai. Giữ email, số điện thoại và thông
        tin cá nhân trong hồ sơ riêng.
      </p>
      {error && (
        <button
          type="button"
          className="btn secondary"
          disabled={busy}
          onClick={() => setRefresh(x => x + 1)}
        >
          Tải lại hồ sơ
        </button>
      )}
      {error && <p role="alert">{error}</p>}
      {!ready && !error && <p role="status">Đang tải...</p>}
      {ready && (
        <>
          {profile && (
            <p role="status">
              {statusLabels[profile.status] ?? profile.status} ·{' '}
              {profile.visible ? 'Đang công khai' : 'Riêng tư'}
            </p>
          )}
          {profile?.reviewReason && (
            <p>Phản hồi kiểm duyệt · {profile.reviewReason}</p>
          )}
          {profile?.approved && (
            <section>
              <h3>Bản đã duyệt</h3>
              <ProfileCard
                profile={profile.approved}
                avatarUrl={`/api/v1${ownPath}/avatar?approved=true&revision=${profile.revision}`}
              />
            </section>
          )}
          {profile?.status !== 'Pending' && (
            <form
              className={academic ? 'academic-form' : undefined}
              key={profile?.revision ?? 'new'}
              onSubmit={save}
            >
              <label>
                Tên hiển thị
                <input
                  name="displayName"
                  maxLength={160}
                  required
                  defaultValue={profile?.displayName ?? displayName}
                />
              </label>
              <label>
                Giới thiệu
                <textarea
                  name="introduction"
                  maxLength={2000}
                  required
                  defaultValue={
                    profile?.introduction ?? suggestions?.introduction
                  }
                />
              </label>
              <label>
                Chuyên môn
                <textarea
                  name="specialties"
                  maxLength={500}
                  required
                  defaultValue={profile?.specialties}
                />
              </label>
              <label>
                Kinh nghiệm
                <textarea
                  name="experience"
                  maxLength={2000}
                  required
                  defaultValue={profile?.experience ?? suggestions?.experience}
                />
              </label>
              <label>
                Bằng cấp
                <textarea
                  name="qualifications"
                  maxLength={1000}
                  defaultValue={
                    profile?.qualifications ?? suggestions?.qualifications ?? ''
                  }
                />
              </label>
              <fieldset>
                <legend>Trình độ hỗ trợ (CEFR)</legend>
                <div className="v6-actions">
                  {levels.map(l => (
                    <label
                      className="academic-checkbox"
                      key={l}
                    >
                      <input
                        type="checkbox"
                        name="levels"
                        value={l}
                        defaultChecked={profile?.levels.includes(l)}
                      />{' '}
                      {l}
                    </label>
                  ))}
                </div>
              </fieldset>
              <button
                className="btn dark"
                disabled={busy}
              >
                Lưu bản nháp
              </button>
            </form>
          )}
          {profile && (
            <div className="stack">
              {profile.hasAvatar && (
                <img
                  className="academic-avatar-preview"
                  alt="Ảnh đại diện trong bản hiện tại"
                  src={`/api/v1${ownPath}/avatar?revision=${profile.revision}`}
                />
              )}
              {profile.status !== 'Pending' && (
                <form
                  key={profile.revision}
                  className={academic ? 'academic-form' : undefined}
                  onSubmit={uploadAvatar}
                >
                  <label>
                    Ảnh đại diện
                    <input
                      type="file"
                      accept="image/png,image/jpeg,image/webp"
                      onChange={event =>
                        setAvatarFile(event.target.files?.[0] ?? null)
                      }
                    />
                  </label>
                  <div className="v6-actions">
                    <button
                      className="btn"
                      disabled={busy || !avatarFile}
                    >
                      Tải ảnh đại diện
                    </button>
                    {profile.hasAvatar && (
                      <button
                        type="button"
                        className="btn"
                        disabled={busy}
                        onClick={() => {
                          setAvatarFile(null);
                          void mutate(ownPath + '/avatar/remove', {
                            expectedAccountId: accountId,
                            expectedRevision: profile.revision,
                          });
                        }}
                      >
                        Gỡ ảnh khỏi bản nháp
                      </button>
                    )}
                  </div>
                </form>
              )}
            </div>
          )}
          <div className="v6-actions">
            {profile?.status === 'Draft' && (
              <button
                className="btn"
                disabled={busy}
                onClick={() =>
                  void mutate(ownPath + '/submit', {
                    expectedAccountId: accountId,
                    expectedRevision: profile.revision,
                  })
                }
              >
                Gửi duyệt hồ sơ
              </button>
            )}
            {profile && (profile.visible || profile.status === 'Pending') && (
              <button
                className="btn secondary"
                disabled={busy}
                onClick={() =>
                  void mutate(ownPath + '/hide', {
                    expectedAccountId: accountId,
                    expectedRevision: profile.revision,
                  })
                }
              >
                {profile.status === 'Pending'
                  ? 'Rút bản gửi duyệt'
                  : 'Ẩn hồ sơ công khai'}
              </button>
            )}
          </div>
        </>
      )}
    </section>
  );
}

export function TeacherProfileReview({
  accountId,
  academic = false,
}: {
  accountId: string;
  academic?: boolean;
}) {
  const [data, setData] = useState<Page<Profile> | null>(null);
  const [detail, setDetail] = useState<Profile | null>(null);
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true;
    setData(null);
    setDetail(null);
    setError('');
    api<Page<Profile>>(reviewPath + '?page=' + page)
      .then(value => {
        if (active) setData(value);
      })
      .catch(e => {
        if (active) setError(failure(e, academic));
      });
    return () => {
      active = false;
    };
  }, [accountId, page, refresh, academic]);
  async function open(id: string) {
    setDetail(null);
    setBusy(true);
    setError('');
    try {
      setDetail(await api<Profile>(reviewPath + '/' + id));
    } catch (e) {
      setError(failure(e, academic));
      setData(null);
    } finally {
      setBusy(false);
    }
  }
  async function decide(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!detail) return;
    const data = new FormData(event.currentTarget);
    setBusy(true);
    setError('');
    try {
      await api<Profile>(reviewPath + '/' + detail.id + '/decision', {
        expectedAccountId: accountId,
        expectedRevision: detail.revision,
        outcome: data.get('outcome'),
        reason: data.get('reason'),
      });
      setDetail(null);
      setRefresh(x => x + 1);
    } catch (e) {
      setDetail(null);
      setData(null);
      setError(failure(e, academic));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section
      className={academic ? 'study-card' : 'panel'}
      aria-label="Duyệt hồ sơ công khai"
    >
      <h2>Duyệt hồ sơ công khai</h2>
      <button
        className="btn secondary"
        disabled={busy}
        onClick={() => setRefresh(x => x + 1)}
      >
        Tải lại danh sách
      </button>
      {error && <p role="alert">{error}</p>}
      {!data && !error && <p role="status">Đang tải...</p>}
      {data && (
        <>
          {data.items.length === 0 && (
            <p>Không có hồ sơ chờ duyệt trong phạm vi.</p>
          )}
          {data.items.map(item => (
            <article
              className={academic ? 'academic-comment' : 'panel'}
              key={item.id}
            >
              <ProfileCard
                profile={item}
                avatarUrl={`/api/v1${reviewPath}/${item.id}/avatar?revision=${item.revision}`}
              />
              <button
                className="btn"
                disabled={busy}
                onClick={() => void open(item.id)}
              >
                Xem hồ sơ {item.displayName}
              </button>
            </article>
          ))}
          {data.total > data.pageSize && (
            <div className="v6-actions">
              <button
                className="btn"
                disabled={busy || page <= 1}
                onClick={() => setPage(x => x - 1)}
              >
                Trang trước
              </button>
              <span>Trang {data.page}</span>
              <button
                className="btn"
                disabled={busy || page * data.pageSize >= data.total}
                onClick={() => setPage(x => x + 1)}
              >
                Trang sau
              </button>
            </div>
          )}
        </>
      )}
      {detail && (
        <article className={academic ? 'academic-comment' : 'panel'}>
          <h3>Chi tiết bản gửi duyệt</h3>
          <ProfileCard
            profile={detail}
            avatarUrl={`/api/v1${reviewPath}/${detail.id}/avatar?revision=${detail.revision}`}
          />
          {detail.approved && (
            <>
              <h3>Bản công khai trước đó</h3>
              <ProfileCard
                profile={detail.approved}
                avatarUrl={`/api/v1${reviewPath}/${detail.id}/avatar?approved=true&revision=${detail.revision}`}
              />
            </>
          )}
          {detail.status === 'Pending' && (
            <form
              className={academic ? 'academic-form' : undefined}
              onSubmit={decide}
            >
              <label>
                Quyết định
                <select name="outcome">
                  <option value="Approve">Duyệt</option>
                  <option value="Reject">Từ chối</option>
                  <option value="Return">Yêu cầu sửa</option>
                </select>
              </label>
              <label>
                Lý do
                <textarea
                  name="reason"
                  required
                  maxLength={1000}
                />
              </label>
              <button
                className="btn dark"
                disabled={busy}
              >
                Ghi quyết định
              </button>
            </form>
          )}
        </article>
      )}
    </section>
  );
}

export function TeacherDiscovery({
  accountId,
  onJoined,
}: {
  accountId?: string;
  onJoined?: () => void;
}) {
  const [data, setData] = useState<Page<PublicProfile> | null>(null);
  const [detail, setDetail] = useState<PublicProfile | null>(null);
  const [query, setQuery] = useState({
    search: '',
    level: '',
    page: 1,
    version: 0,
  });
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true;
    setData(null);
    setDetail(null);
    setError('');
    const params = new URLSearchParams({
      search: query.search,
      level: query.level,
      page: String(query.page),
    });
    api<Page<PublicProfile>>(publicPath + '?' + params)
      .then(value => {
        if (active) setData(value);
      })
      .catch(e => {
        if (active) setError(failure(e));
      });
    return () => {
      active = false;
    };
  }, [query]);
  async function open(id: string) {
    setDetail(null);
    setBusy(true);
    setError('');
    try {
      setDetail(await api<PublicProfile>(publicPath + '/' + id));
    } catch (e) {
      setData(null);
      setError(failure(e));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section
      className="panel"
      aria-label="Giáo viên trực tuyến"
    >
      <h2>Giáo viên trực tuyến</h2>
      <form
        onSubmit={e => {
          e.preventDefault();
          const d = new FormData(e.currentTarget);
          setQuery(q => ({
            search: String(d.get('search')),
            level: String(d.get('level')),
            page: 1,
            version: q.version + 1,
          }));
        }}
      >
        <label>
          Tìm tên hoặc chuyên môn
          <input
            name="search"
            maxLength={100}
          />
        </label>
        <label>
          CEFR
          <select name="level">
            <option value="">Tất cả</option>
            {levels.map(l => (
              <option key={l}>{l}</option>
            ))}
          </select>
        </label>
        <button disabled={busy}>Tìm giáo viên</button>
      </form>
      {error && <p role="alert">{error}</p>}
      {!data && !error && <p role="status">Đang tải...</p>}
      {data && (
        <>
          {data.items.length === 0 && <p>Chưa có hồ sơ phù hợp.</p>}
          <div className="grid">
            {data.items.map(profile => (
              <article
                className="panel"
                key={profile.id}
              >
                <span
                  className="logo"
                  aria-hidden="true"
                >
                  {profile.displayName.slice(0, 1)}
                </span>
                <ProfileCard profile={profile} />
                <button
                  disabled={busy}
                  onClick={() => void open(profile.id)}
                >
                  Xem chi tiết {profile.displayName}
                </button>
              </article>
            ))}
          </div>
          <p>
            Trang {data.page} · {data.total} giáo viên
          </p>
          <button
            disabled={busy || query.page <= 1}
            onClick={() => setQuery(q => ({ ...q, page: q.page - 1 }))}
          >
            Trang trước
          </button>
          <button
            disabled={busy || query.page * data.pageSize >= data.total}
            onClick={() => setQuery(q => ({ ...q, page: q.page + 1 }))}
          >
            Trang sau
          </button>
        </>
      )}
      {detail && (
        <article
          className="panel"
          aria-label="Chi tiết giáo viên"
        >
          <ProfileCard profile={detail} />
          <PublicGuidedOfferings
            key={detail.id + (accountId ?? '')}
            profileId={detail.id}
            accountId={accountId}
            onJoined={onJoined}
          />
          <button onClick={() => setDetail(null)}>Đóng chi tiết</button>
        </article>
      )}
    </section>
  );
}
