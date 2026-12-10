import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import { PublicGuidedOfferings } from './TeacherGuidancePage';

type PublicProfile = { id: string; displayName: string; introduction: string; specialties: string; experience: string; levels: string[] };
type Profile = PublicProfile & { revision: string; status: string; reviewReason: string | null; visible: boolean; approved: PublicProfile | null };
type Page<T> = { items: T[]; total: number; page: number; pageSize: number };
const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
const ownPath = '/teacher/public-profile';
const reviewPath = '/admin/teacher-profiles';
const publicPath = '/catalog/teachers';

function ProfileCard({ profile }: { profile: PublicProfile }) {
  return <div className="stack">
    <h3 className="breakable">{profile.displayName}</h3>
    <p>{profile.levels.join(' · ')}</p>
    <p className="breakable">{profile.introduction}</p>
    <p className="breakable"><strong>Chuyên môn:</strong> {profile.specialties}</p>
    <p className="breakable"><strong>Kinh nghiệm tự khai:</strong> {profile.experience}</p>
  </div>;
}

function failure(error: unknown) {
  if (error instanceof ApiError && error.status === 403) return 'Không đủ quyền hiện hành. Admin cần MFA/step-up và đúng phạm vi.';
  if (error instanceof ApiError && error.status === 409) return 'Dữ liệu đã thay đổi. Tải lại trước khi thử lại.';
  return error instanceof Error ? error.message : 'Không thực hiện được yêu cầu.';
}

export function TeacherProfileEditor({ accountId }: { accountId: string }) {
  const [profile, setProfile] = useState<Profile | null>(null);
  const [ready, setReady] = useState(false);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [refresh, setRefresh] = useState(0);
  useEffect(() => {
    let active = true;
    setProfile(null); setReady(false); setError('');
    api<Profile | null>(ownPath).then(value => { if (active) { setProfile(value); setReady(true); } })
      .catch(e => { if (active) setError(failure(e)); });
    return () => { active = false; };
  }, [accountId, refresh]);
  async function mutate(path: string, body: object) {
    setBusy(true); setError('');
    try { setProfile(await api<Profile>(path, body)); }
    catch (e) { setError(failure(e)); if (e instanceof ApiError && [401,403].includes(e.status)) { setProfile(null); setReady(false); } }
    finally { setBusy(false); }
  }
  function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    void mutate(ownPath, { expectedAccountId: accountId, expectedRevision: profile?.revision ?? null,
      displayName: data.get('displayName'), introduction: data.get('introduction'), specialties: data.get('specialties'),
      experience: data.get('experience'), levels: data.getAll('levels') });
  }
  return <section className="panel" aria-label="Hồ sơ gia sư">
    <h2>Hồ sơ gia sư</h2><p>Chỉ thông tin công khai được duyệt mới xuất hiện trong danh sách. Không nhập email, số điện thoại hoặc thông tin riêng tư.</p>
    <button type="button" className="secondary" disabled={busy} onClick={() => setRefresh(x => x + 1)}>Tải lại hồ sơ</button>
    {error && <p role="alert">{error}</p>}
    {!ready && !error && <p role="status">Đang tải...</p>}
    {ready && <>
      {profile && <p role="status">Trạng thái: {profile.status} · {profile.visible ? 'Đang công khai' : 'Không công khai'}</p>}
      {profile?.reviewReason && <p>Lý do duyệt: {profile.reviewReason}</p>}
      {profile?.approved && <section><h3>Bản đã duyệt</h3><ProfileCard profile={profile.approved} /></section>}
      {profile?.status !== 'Pending' && <form key={profile?.revision ?? 'new'} onSubmit={save}>
        <label>Tên hiển thị<input name="displayName" maxLength={160} required defaultValue={profile?.displayName} /></label>
        <label>Giới thiệu<textarea name="introduction" maxLength={2000} required defaultValue={profile?.introduction} /></label>
        <label>Chuyên môn<textarea name="specialties" maxLength={500} required defaultValue={profile?.specialties} /></label>
        <label>Kinh nghiệm<textarea name="experience" maxLength={2000} required defaultValue={profile?.experience} /></label>
        <fieldset><legend>Trình độ hỗ trợ (CEFR)</legend>{levels.map(l => <label key={l}><input type="checkbox" name="levels" value={l} defaultChecked={profile?.levels.includes(l)} /> {l}</label>)}</fieldset>
        <button disabled={busy}>Lưu bản nháp</button>
      </form>}
      {profile?.status === 'Draft' && <button disabled={busy} onClick={() => void mutate(ownPath + '/submit', { expectedAccountId: accountId, expectedRevision: profile.revision })}>Gửi duyệt hồ sơ</button>}
      {profile && (profile.visible || profile.status === 'Pending') && <button className="secondary" disabled={busy} onClick={() => void mutate(ownPath + '/hide', { expectedAccountId: accountId, expectedRevision: profile.revision })}>Ẩn hồ sơ công khai</button>}
    </>}
  </section>;
}

export function TeacherProfileReview({ accountId }: { accountId: string }) {
  const [data, setData] = useState<Page<Profile> | null>(null);
  const [detail, setDetail] = useState<Profile | null>(null);
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true; setData(null); setDetail(null); setError('');
    api<Page<Profile>>(reviewPath + '?page=' + page).then(value => { if (active) setData(value); })
      .catch(e => { if (active) setError(failure(e)); });
    return () => { active = false; };
  }, [accountId, page, refresh]);
  async function open(id: string) {
    setDetail(null); setBusy(true); setError('');
    try { setDetail(await api<Profile>(reviewPath + '/' + id)); }
    catch (e) { setError(failure(e)); setData(null); }
    finally { setBusy(false); }
  }
  async function decide(event: FormEvent<HTMLFormElement>) {
    event.preventDefault(); if (!detail) return;
    const data = new FormData(event.currentTarget);
    setBusy(true); setError('');
    try {
      await api<Profile>(reviewPath + '/' + detail.id + '/decision', { expectedAccountId: accountId,
        expectedRevision: detail.revision, outcome: data.get('outcome'), reason: data.get('reason') });
      setDetail(null); setRefresh(x => x + 1);
    } catch (e) { setDetail(null); setData(null); setError(failure(e)); }
    finally { setBusy(false); }
  }
  return <section className="panel" aria-label="Duyệt hồ sơ công khai">
    <h2>Duyệt hồ sơ công khai</h2><button className="secondary" disabled={busy} onClick={() => setRefresh(x => x + 1)}>Tải lại danh sách</button>
    {error && <p role="alert">{error}</p>}
    {!data && !error && <p role="status">Đang tải...</p>}
    {data && <>
      {data.items.length === 0 && <p>Không có hồ sơ chờ duyệt trong phạm vi.</p>}
      {data.items.map(item => <article className="panel" key={item.id}><ProfileCard profile={item} /><button disabled={busy} onClick={() => void open(item.id)}>Xem hồ sơ {item.displayName}</button></article>)}
      <p>Trang {data.page} · {data.total} hồ sơ</p><button disabled={busy || page <= 1} onClick={() => setPage(x => x - 1)}>Trang trước</button><button disabled={busy || page * data.pageSize >= data.total} onClick={() => setPage(x => x + 1)}>Trang sau</button>
    </>}
    {detail && <article className="panel"><h3>Chi tiết bản gửi duyệt</h3><ProfileCard profile={detail} />
      {detail.approved && <><h3>Bản công khai trước đó</h3><ProfileCard profile={detail.approved} /></>}
      {detail.status === 'Pending' && <form onSubmit={decide}>
        <label>Quyết định<select name="outcome"><option value="Approve">Duyệt</option><option value="Reject">Từ chối</option><option value="Return">Yêu cầu sửa</option></select></label>
        <label>Lý do<textarea name="reason" required maxLength={1000} /></label>
        <button disabled={busy}>Ghi quyết định</button>
      </form>}
    </article>}
  </section>;
}

export function TeacherDiscovery({ accountId, onJoined }: { accountId?: string; onJoined?: () => void }) {
  const [data, setData] = useState<Page<PublicProfile> | null>(null);
  const [detail, setDetail] = useState<PublicProfile | null>(null);
  const [query, setQuery] = useState({ search: '', level: '', page: 1, version: 0 });
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true; setData(null); setDetail(null); setError('');
    const params = new URLSearchParams({ search: query.search, level: query.level, page: String(query.page) });
    api<Page<PublicProfile>>(publicPath + '?' + params).then(value => { if (active) setData(value); })
      .catch(e => { if (active) setError(failure(e)); });
    return () => { active = false; };
  }, [query]);
  async function open(id: string) {
    setDetail(null); setBusy(true); setError('');
    try { setDetail(await api<PublicProfile>(publicPath + '/' + id)); }
    catch (e) { setData(null); setError(failure(e)); }
    finally { setBusy(false); }
  }
  return <section className="panel" aria-label="Giáo viên trực tuyến">
    <h2>Giáo viên trực tuyến</h2>
    <form onSubmit={e => { e.preventDefault(); const d = new FormData(e.currentTarget); setQuery(q => ({ search: String(d.get('search')), level: String(d.get('level')), page: 1, version: q.version + 1 })); }}>
      <label>Tìm tên hoặc chuyên môn<input name="search" maxLength={100} /></label>
      <label>CEFR<select name="level"><option value="">Tất cả</option>{levels.map(l => <option key={l}>{l}</option>)}</select></label>
      <button disabled={busy}>Tìm giáo viên</button>
    </form>
    {error && <p role="alert">{error}</p>}{!data && !error && <p role="status">Đang tải...</p>}
    {data && <>{data.items.length === 0 && <p>Chưa có hồ sơ phù hợp.</p>}
      <div className="grid">{data.items.map(profile => <article className="panel" key={profile.id}><span className="logo" aria-hidden="true">{profile.displayName.slice(0,1)}</span><ProfileCard profile={profile} /><button disabled={busy} onClick={() => void open(profile.id)}>Xem chi tiết {profile.displayName}</button></article>)}</div>
      <p>Trang {data.page} · {data.total} giáo viên</p><button disabled={busy || query.page <= 1} onClick={() => setQuery(q => ({ ...q, page: q.page - 1 }))}>Trang trước</button><button disabled={busy || query.page * data.pageSize >= data.total} onClick={() => setQuery(q => ({ ...q, page: q.page + 1 }))}>Trang sau</button>
    </>}
    {detail && <article className="panel" aria-label="Chi tiết giáo viên"><ProfileCard profile={detail} /><PublicGuidedOfferings key={detail.id + (accountId ?? '')} profileId={detail.id} accountId={accountId} onJoined={onJoined} /><button onClick={() => setDetail(null)}>Đóng chi tiết</button></article>}
  </section>;
}
