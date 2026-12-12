import React, { useEffect, useId, useRef, useState } from 'react';
import { searchKey } from '../preferences.js';
import { SearchIcon } from '../shared/SearchIcon';

export const labels = {
  Draft: 'Bản nháp',
  PendingReview: 'Chờ duyệt',
  Approved: 'Đã duyệt',
  Rejected: 'Từ chối',
  Unpublished: 'Chưa công bố',
  Published: 'Đã xuất bản',
  Suspended: 'Đình chỉ',
  Archived: 'Lưu trữ',
  Open: 'Mở',
  NotOpen: 'Chưa mở',
  Full: 'Hết chỗ',
  Closed: 'Đã đóng',
  Upcoming: 'Sắp học',
  Ongoing: 'Đang học',
  Ended: 'Kết thúc',
  Active: 'Hoạt động',
  Locked: 'Đã khóa',
  Disabled: 'Vô hiệu',
  Revoked: 'Thu hồi quyền',
  Pending: 'Chờ thanh toán',
  Paid: 'Đã thanh toán',
  Failed: 'Thất bại',
  Cancelled: 'Đã hủy',
  Expired: 'Hết hạn',
  Refunded: 'Đã hoàn tiền',
  NotStarted: 'Chưa làm',
  InProgress: 'Đang xử lý',
  Submitted: 'Đã nộp',
  Graded: 'Đã chấm',
  Withdrawn: 'Thu hồi',
  Scheduled: 'Đã lên lịch',
  Completed: 'Hoàn thành',
  Answered: 'Đã trả lời',
  Resolved: 'Đã giải quyết',
  Retired: 'Ngừng công bố',
  Student: 'Học viên',
  Teacher: 'Giảng viên',
  Admin: 'Quản trị viên',
  Essay: 'Tự luận',
  Typing: 'Luyện câu',
  Resource: 'Học liệu',
  Assessment: 'Đề kiểm tra',
  Text: 'Lý thuyết',
  Document: 'Tài liệu',
  Video: 'Video',
  Audio: 'Âm thanh',
  Vocabulary: 'Từ vựng',
  Grammar: 'Ngữ pháp',
  Reading: 'Đọc hiểu',
  IPA: 'Phát âm IPA',
  PracticeRef: 'Practice',
  SharedResourceRef: 'Học liệu tham chiếu',
};
export const label = x => labels[x] || x || '—';
export const local = x =>
  x ? new Date(Date.parse(x) + 7 * 3600000).toISOString().slice(0, 16) : '';
export const asIso = x => (x ? new Date(x + '+07:00').toISOString() : '');
export const dateField = (title, key, required = true) => ({
  title,
  key,
  type: 'datetime-local',
  required,
});
export const f = (
  title,
  key,
  type = 'text',
  options = null,
  required = false
) => ({
  title,
  key,
  type,
  options,
  required,
});
export const opt = (value, title) => ({ value, title });
export const options = xs =>
  xs.map(x => (typeof x === 'object' ? x : opt(x, label(x))));
export const jump = x => {
  location.hash = x;
  window.scrollTo(0, 0);
};
export function Button({ children, primary = false, danger = false, ...p }) {
  return (
    <button
      type="button"
      className={
        'btn v6-button ' +
        (primary ? 'dark ' : '') +
        (danger ? 'v6-danger' : '')
      }
      {...p}
    >
      {children}
    </button>
  );
}
export function Card({ title, extra, children }) {
  return (
    <section className="ws-card v6-card">
      <div className="v6-card-title">
        <h2>{title}</h2>
        {extra}
      </div>
      {children}
    </section>
  );
}
export function Status({ value }) {
  return <span className={'v6-status v6-' + value}>{label(value)}</span>;
}
export function Fields({ fields, value, onChange }) {
  return (
    <div className="v6-fields">
      {fields.map(
        ({
          title,
          key,
          type,
          options: opts,
          required,
          disabled,
          maxLength,
        }) => (
          <label
            key={key}
            className={type === 'textarea' || type === 'multi' ? 'v6-wide' : ''}
          >
            {type !== 'checkbox' && (
              <span>
                {title}
                {required ? ' *' : ''}
              </span>
            )}
            {type === 'textarea' ? (
              <textarea
                required={required}
                disabled={disabled}
                maxLength={maxLength}
                value={value[key] ?? ''}
                onChange={e => onChange(key, e.target.value)}
              />
            ) : type === 'select' ? (
              <select
                disabled={disabled}
                required={required}
                value={value[key] ?? ''}
                onChange={e => onChange(key, e.target.value)}
              >
                <option value="">— Chọn —</option>
                {options(opts || []).map(o => (
                  <option
                    key={o.value}
                    value={o.value}
                  >
                    {o.title}
                  </option>
                ))}
              </select>
            ) : type === 'multi' ? (
              <div className="v6-checks">
                {options(opts || []).map(o => (
                  <label key={o.value}>
                    <input
                      type="checkbox"
                      disabled={disabled}
                      checked={(value[key] || []).includes(o.value)}
                      onChange={e =>
                        onChange(
                          key,
                          e.target.checked
                            ? [...(value[key] || []), o.value]
                            : (value[key] || []).filter(x => x !== o.value)
                        )
                      }
                    />
                    {o.title}
                  </label>
                ))}
              </div>
            ) : type === 'checkbox' ? (
              <span>
                <input
                  type="checkbox"
                  checked={!!value[key]}
                  disabled={disabled}
                  onChange={e => onChange(key, e.target.checked)}
                />{' '}
                {title}
              </span>
            ) : (
              <input
                required={required}
                disabled={disabled}
                maxLength={maxLength}
                type={type}
                value={
                  type === 'datetime-local'
                    ? local(value[key])
                    : (value[key] ?? '')
                }
                onChange={e =>
                  onChange(
                    key,
                    type === 'number'
                      ? e.target.value === ''
                        ? null
                        : Number(e.target.value)
                      : type === 'datetime-local'
                        ? e.target.value
                          ? asIso(e.target.value)
                          : ''
                        : e.target.value
                  )
                }
              />
            )}
          </label>
        )
      )}
    </div>
  );
}
export function Form({
  initial = {},
  fields,
  onSave,
  onCancel,
  children,
  submit = 'Lưu',
  extra,
  busy = false,
}) {
  const [values, setValues] = useState(initial);
  const set = (key, value) => setValues(old => ({ ...old, [key]: value }));
  return (
    <form
      className="v6-form"
      aria-busy={busy}
      onSubmit={event => {
        event.preventDefault();
        if (!busy) onSave(values);
      }}
    >
      <Fields
        fields={typeof fields === 'function' ? fields(values) : fields}
        value={values}
        onChange={set}
      />
      {children?.(values, set)}
      <div className="v6-actions">
        <Button
          primary
          type="submit"
          disabled={busy}
        >
          {busy ? 'Đang lưu…' : submit}
        </Button>
        {extra?.(values)}
        {onCancel && (
          <Button
            disabled={busy}
            onClick={onCancel}
          >
            Hủy
          </Button>
        )}
      </div>
    </form>
  );
}
export const NAV_ICONS = {
  overview: '⌂',
  courses: '▤',
  resources: '▧',
  bank: '?',
  exams: '☑',
  students: '♧',
  assignments: '▣',
  schedule: '◷',
  qa: '◌',
  reports: '▥',
  notifications: '♢',
  profile: '☺',
  users: '♧',
  accounts: '♙',
  roles: '⚿',
  cms: '▦',
  review: '✓',
  enrollments: '▤',
  results: '▥',
  orders: '₫',
  tickets: '⚑',
  audit: '≡',
};
export function NavIcon({ id }) {
  return (
    <span
      className="v6-nav-icon"
      aria-hidden="true"
    >
      {NAV_ICONS[id] || '•'}
    </span>
  );
}
export function AccountFooter({ user, role, logout, children }) {
  return (
    <div className="v6-account">
      <div className="v6-account-person">
        <span
          className="v6-account-avatar"
          aria-hidden="true"
        >
          {user.name
            ?.trim()
            .split(/\s+/)
            .slice(-2)
            .map(x => x[0])
            .join('')
            .toUpperCase() || 'ES'}
        </span>
        <div>
          <b title={user.name}>{user.name}</b>
          <small>{role}</small>
        </div>
      </div>
      {children && (
        <details className="v6-account-extra">
          <summary aria-label="Thao tác tài khoản">
            Tùy chọn tài khoản <span>⋯</span>
          </summary>
          <div>{children}</div>
        </details>
      )}
      <Button onClick={logout}>↪ Đăng xuất</Button>
    </div>
  );
}
export function SearchField({
  value,
  onChange,
  placeholder = 'Tìm kiếm…',
  ariaLabel = 'Tìm kiếm',
  disabled,
  maxLength,
}) {
  return (
    <div className="v61-search">
      <SearchIcon />
      <input
        type="search"
        aria-label={ariaLabel}
        placeholder={placeholder}
        value={value}
        disabled={disabled}
        maxLength={maxLength}
        onChange={event => onChange(event.target.value)}
      />
      {value && (
        <button
          type="button"
          aria-label="Xóa từ khóa"
          disabled={disabled}
          onClick={() => onChange('')}
        >
          ×
        </button>
      )}
    </div>
  );
}
export function FilterSelect({ title, value, onChange, items }) {
  return (
    <label className="v61-filter">
      <span>{title}</span>
      <select
        aria-label={title}
        value={value}
        onChange={e => onChange(e.target.value)}
      >
        <option value="">Tất cả</option>
        {options(items).map(o => (
          <option
            key={o.value}
            value={o.value}
          >
            {o.title}
          </option>
        ))}
      </select>
    </label>
  );
}
export function Table({
  columns,
  rows,
  search = x => JSON.stringify(x),
  filterKey,
  filterOptions = [],
  filterTitle = 'Trạng thái',
  filters = [],
  placeholder = 'Tìm kiếm…',
}) {
  const [q, Q] = useState(''),
    [values, V] = useState({}),
    [page, P] = useState(0),
    [size, Z] = useState(8);
  const config = [
    ...(filterKey
      ? [
          {
            id: 'primary',
            title: filterTitle,
            key: filterKey,
            items: filterOptions,
          },
        ]
      : []),
    ...filters,
  ];
  const list = rows.filter(
    x =>
      searchKey(search(x)).includes(searchKey(q)) &&
      config.every(f => !values[f.id] || String(f.key(x)) === values[f.id])
  );
  const pages = Math.max(1, Math.ceil(list.length / size)),
    p = Math.min(page, pages - 1),
    active = !!q || config.some(f => values[f.id]);
  const clear = () => {
    Q('');
    V({});
    P(0);
  };
  return (
    <>
      <div className="v6-toolbar">
        <SearchField
          value={q}
          placeholder={placeholder}
          onChange={v => {
            Q(v);
            P(0);
          }}
        />
        {config.map(f => (
          <FilterSelect
            key={f.id}
            title={f.title}
            value={values[f.id] || ''}
            items={f.items}
            onChange={v => {
              V(old => ({ ...old, [f.id]: v }));
              P(0);
            }}
          />
        ))}
        {active && (
          <button
            type="button"
            className="v61-reset"
            onClick={clear}
          >
            × Xóa lọc
          </button>
        )}
        <small>
          {list.length}/{rows.length} mục
        </small>
      </div>
      <div className="ws-table-wrap">
        <table className="ws-table">
          <thead>
            <tr>
              {columns.map(([h]) => (
                <th
                  key={h}
                  scope="col"
                >
                  {h}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {list.slice(p * size, (p + 1) * size).map((r, i) => (
              <tr key={r.id || i}>
                {columns.map(([h, render]) => (
                  <td key={h}>{render(r)}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {!list.length && (
        <div className="v6-empty">
          <b>{rows.length ? 'Không tìm thấy kết quả' : 'Chưa có dữ liệu'}</b>
          {rows.length
            ? 'Thử từ khóa khác hoặc bỏ bộ lọc.'
            : 'Dữ liệu mới sẽ xuất hiện tại đây.'}
          {active && (
            <div>
              <button
                className="v61-reset"
                type="button"
                onClick={clear}
              >
                Xóa bộ lọc
              </button>
            </div>
          )}
        </div>
      )}
      <div className="v6-table-footer">
        <span>
          {list.length
            ? `Hiển thị ${p * size + 1}–${Math.min((p + 1) * size, list.length)} / ${list.length} mục`
            : '0 kết quả'}
        </span>
        {list.length > 0 && (
          <div className="v6-pagination">
            <label className="v61-page-size">
              Mỗi trang{' '}
              <select
                aria-label="Số mục mỗi trang"
                value={size}
                onChange={e => {
                  Z(Number(e.target.value));
                  P(0);
                }}
              >
                {[8, 15, 30].map(n => (
                  <option key={n}>{n}</option>
                ))}
              </select>
            </label>
            <Button
              aria-label="Trang trước"
              disabled={!p}
              onClick={() => P(p - 1)}
            >
              ‹
            </Button>
            <span>
              {p + 1}/{pages}
            </span>
            <Button
              aria-label="Trang sau"
              disabled={p + 1 >= pages}
              onClick={() => P(p + 1)}
            >
              ›
            </Button>
          </div>
        )}
      </div>
    </>
  );
}
export function Modal({ title, close, children }) {
  const id = useId();
  const dialog = useRef(null);
  useEffect(() => {
    const opener = document.activeElement;
    dialog.current?.focus();
    return () => opener?.focus();
  }, []);
  return (
    <div
      className="cms-overlay"
      onClick={close}
    >
      <section
        ref={dialog}
        tabIndex={-1}
        role="dialog"
        aria-modal="true"
        aria-labelledby={id}
        className="cms-dialog v6-modal"
        onClick={event => event.stopPropagation()}
        onKeyDown={event => {
          if (event.key === 'Escape') close();
        }}
      >
        <div className="v6-card-title">
          <h2 id={id}>{title}</h2>
          <Button onClick={close}>Đóng ×</Button>
        </div>
        {children}
      </section>
    </div>
  );
}

export function ConfirmAction({
  title,
  message,
  confirmLabel = 'Xác nhận',
  danger = false,
  onConfirm,
  close,
  busy = false,
  error = '',
}) {
  const cancel = () => {
    if (!busy) close();
  };
  return (
    <Modal
      title={title}
      close={cancel}
    >
      <p>{message}</p>
      {error && (
        <p
          role="alert"
          className="v6-error"
        >
          {error}
        </p>
      )}
      <div className="v6-actions">
        <Button
          autoFocus
          disabled={busy}
          onClick={cancel}
        >
          Hủy
        </Button>
        <Button
          primary={!danger}
          danger={danger}
          disabled={busy}
          onClick={onConfirm}
        >
          {busy ? 'Đang xử lý…' : confirmLabel}
        </Button>
      </div>
    </Modal>
  );
}

export function Metrics({ items }) {
  return (
    <div className="ws-metrics v6-metrics">
      {items.map(([title, value, click]) => (
        <button
          className="ws-metric"
          key={title}
          type="button"
          disabled={!click}
          onClick={click}
        >
          <small>{title}</small>
          <strong>{value}</strong>
          {click && <span>Xem chi tiết →</span>}
        </button>
      ))}
    </div>
  );
}
