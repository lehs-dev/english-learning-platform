import type { FormEvent } from 'react';
import { useEffect, useState } from 'react';
import { api } from '../../shared/api/client.ts';
import {
  profileApprovalPath,
  teacherProfileError,
} from './teacherProfileApi.ts';
import { TeacherProfileCard } from './TeacherProfileCard.tsx';
import type {
  TeacherProfilePage,
  TeacherProfileView,
} from './teacherProfileModels.ts';

export function TeacherProfileReview({
  accountId,
  academic = false,
}: {
  accountId: string;
  academic?: boolean;
}) {
  const [data, setData] = useState<TeacherProfilePage | null>(null);
  const [detail, setDetail] = useState<TeacherProfileView | null>(null);
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true;
    setData(null);
    setDetail(null);
    setError('');
    api<TeacherProfilePage>(profileApprovalPath + '?page=' + page)
      .then(value => {
        if (active) setData(value);
      })
      .catch(e => {
        if (active) setError(teacherProfileError(e, academic));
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
      setDetail(await api<TeacherProfileView>(profileApprovalPath + '/' + id));
    } catch (e) {
      setError(teacherProfileError(e, academic));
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
      await api<TeacherProfileView>(
        profileApprovalPath + '/' + detail.id + '/decision',
        {
          expectedAccountId: accountId,
          expectedRevision: detail.revision,
          outcome: data.get('outcome'),
          reason: data.get('reason'),
        }
      );
      setDetail(null);
      setRefresh(x => x + 1);
    } catch (e) {
      setDetail(null);
      setData(null);
      setError(teacherProfileError(e, academic));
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
              <TeacherProfileCard
                profile={item}
                avatarUrl={`/api/v1${profileApprovalPath}/${item.id}/avatar?revision=${item.revision}`}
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
          {Number(data.total) > Number(data.pageSize) && (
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
                disabled={
                  busy || page * Number(data.pageSize) >= Number(data.total)
                }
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
          <TeacherProfileCard
            profile={detail}
            avatarUrl={`/api/v1${profileApprovalPath}/${detail.id}/avatar?revision=${detail.revision}`}
          />
          {detail.approved && (
            <>
              <h3>Bản công khai trước đó</h3>
              <TeacherProfileCard
                profile={detail.approved}
                avatarUrl={`/api/v1${profileApprovalPath}/${detail.id}/avatar?approved=true&revision=${detail.revision}`}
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
