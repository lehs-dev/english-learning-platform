import { useState } from 'react';
import { searchKey } from '../formatting/searchKey.js';
import { SearchField } from './SearchField.jsx';
import { FilterSelect } from './FilterSelect.jsx';
import { Button } from './Button.jsx';

export function DataTable({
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
