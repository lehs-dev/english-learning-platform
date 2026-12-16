import { useState } from 'react';
import { searchKey } from '../formatting/searchKey.js';
import { SearchField } from './SearchField.jsx';
import { FilterSelect } from './FilterSelect.jsx';
import { Button } from './Button.jsx';

/**
 * @template Row
 * @param {{rows:Row[],columns:[string,(row:Row)=>import('react').ReactNode][],
 * search?:(row:Row)=>string,filterKey?:(row:Row)=>string,filterOptions?:unknown[],
 * filterTitle?:string,filters?:unknown[],placeholder?:string}} props
 */
export function DataTable({
  columns,
  rows,
  search = row => JSON.stringify(row),
  filterKey,
  filterOptions = [],
  filterTitle = 'Trạng thái',
  filters = [],
  placeholder = 'Tìm kiếm…',
}) {
  const [query, setQuery] = useState('');
  const [values, setValues] = useState({});
  const [page, setPage] = useState(0);
  const [pageSize, setPageSize] = useState(8);
  const filterConfig = [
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
  const term = searchKey(query);
  const filteredRows = rows.filter(
    row =>
      searchKey(search(row)).includes(term) &&
      filterConfig.every(
        filter =>
          !values[filter.id] || String(filter.key(row)) === values[filter.id]
      )
  );
  const pages = Math.max(1, Math.ceil(filteredRows.length / pageSize));
  const currentPage = Math.min(page, pages - 1);
  const active = !!query || filterConfig.some(filter => values[filter.id]);
  const firstRow = currentPage * pageSize;
  const visibleRows = filteredRows.slice(firstRow, firstRow + pageSize);
  const clear = () => {
    setQuery('');
    setValues({});
    setPage(0);
  };
  return (
    <>
      <div className="v6-toolbar">
        <SearchField
          value={query}
          placeholder={placeholder}
          onChange={value => {
            setQuery(value);
            setPage(0);
          }}
        />
        {filterConfig.map(filter => (
          <FilterSelect
            key={filter.id}
            title={filter.title}
            value={values[filter.id] || ''}
            items={filter.items}
            onChange={value => {
              setValues(old => ({ ...old, [filter.id]: value }));
              setPage(0);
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
          {filteredRows.length}/{rows.length} mục
        </small>
      </div>
      <div className="ws-table-wrap">
        <table className="ws-table">
          <thead>
            <tr>
              {columns.map(([header]) => (
                <th
                  key={header}
                  scope="col"
                >
                  {header}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {visibleRows.map((row, index) => (
              <tr key={row.id || index}>
                {columns.map(([header, render]) => (
                  <td key={header}>{render(row)}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {!filteredRows.length && (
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
          {filteredRows.length
            ? `Hiển thị ${firstRow + 1}–${firstRow + visibleRows.length} / ${filteredRows.length} mục`
            : '0 kết quả'}
        </span>
        {filteredRows.length > 0 && (
          <div className="v6-pagination">
            <label className="v61-page-size">
              Mỗi trang{' '}
              <select
                aria-label="Số mục mỗi trang"
                value={pageSize}
                onChange={e => {
                  setPageSize(Number(e.target.value));
                  setPage(0);
                }}
              >
                {[8, 15, 30].map(n => (
                  <option key={n}>{n}</option>
                ))}
              </select>
            </label>
            <Button
              aria-label="Trang trước"
              disabled={!currentPage}
              onClick={() => setPage(currentPage - 1)}
            >
              ‹
            </Button>
            <span>
              {currentPage + 1}/{pages}
            </span>
            <Button
              aria-label="Trang sau"
              disabled={currentPage + 1 >= pages}
              onClick={() => setPage(currentPage + 1)}
            >
              ›
            </Button>
          </div>
        )}
      </div>
    </>
  );
}
