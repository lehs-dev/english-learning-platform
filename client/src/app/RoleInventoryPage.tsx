import { useEffect, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type { Actor } from '../shared/api';
import type { RolePage } from './types/RoleInventory/RolePage';

export function RoleInventoryPage({
  accountId,
  onUnauthorized,
}: {
  accountId: string;
  onUnauthorized: () => void;
}) {
  const [page, setPage] = useState(1);
  const [version, setVersion] = useState(0);
  const [data, setData] = useState<RolePage | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    const controller = new AbortController();
    setData(null);
    setError('');
    const { signal } = controller;
    void (async () => {
      try {
        const value = await api<RolePage>(
          '/admin/roles?page=' + page,
          undefined,
          signal
        );
        const current = await api<Actor>('/auth/me', undefined, signal);
        if (signal.aborted) return;
        if (current.id !== accountId) {
          onUnauthorized();
          return;
        }
        if (
          current.permissions.includes('admin.access') &&
          current.permissions.includes('roles.manage')
        )
          setData(value);
        else setError('Bạn không còn quyền quản lý role.');
      } catch (e) {
        if (signal.aborted) return;
        if (e instanceof ApiError && e.status === 401) onUnauthorized();
        else
          setError(
            e instanceof ApiError && e.status === 403
              ? 'Bạn không còn quyền quản lý role.'
              : 'Không tải được danh sách role.'
          );
      }
    })();
    return () => controller.abort();
  }, [accountId, page, version, onUnauthorized]);

  return (
    <section className="panel">
      <h2>Role và quyền hiện tại</h2>
      <p>
        Chỉ đọc. Chưa thể chỉnh sửa, cấp hoặc thu hồi quyền. Danh mục không đồng
        nghĩa quyền đã cấp hoặc quyền được phép cấp.
      </p>
      <button
        className="secondary"
        onClick={() => {
          setData(null);
          setVersion(v => v + 1);
        }}
      >
        Tải lại danh sách role
      </button>
      {error ? (
        <p
          role="alert"
          className="error"
        >
          {error}
        </p>
      ) : !data ? (
        <p role="status">Đang tải role…</p>
      ) : (
        <>
          <h3>Danh mục permission</h3>
          <p className="breakable">{data.catalogue.join(' · ')}</p>
          <h3>Role (trang {data.page})</h3>
          {data.items.length === 0 ? (
            <p>Không có role trong trang này.</p>
          ) : (
            <ul>
              {data.items.map(role => (
                <li key={role.id}>
                  <strong>{role.name}</strong>
                  <p className="breakable">
                    {role.permissions.length
                      ? role.permissions.join(' · ')
                      : 'Không có quyền được hỗ trợ'}
                  </p>
                </li>
              ))}
            </ul>
          )}
          <div className="actions">
            <button
              className="secondary"
              disabled={page <= 1}
              onClick={() => {
                setData(null);
                setPage(p => p - 1);
              }}
            >
              Trang trước
            </button>
            <button
              className="secondary"
              disabled={!data.hasMore}
              onClick={() => {
                setData(null);
                setPage(p => p + 1);
              }}
            >
              Trang sau
            </button>
          </div>
        </>
      )}
    </section>
  );
}
