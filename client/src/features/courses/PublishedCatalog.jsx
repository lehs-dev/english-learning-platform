import { useId, useState } from 'react';
import { useRemote } from '../../shared/api/useRemote.js';
import { courseLevels, courseSkills, courseTopics } from './courseMetadata.js';
import { FilterSelect } from '../../shared/ui/FilterSelect.jsx';
import { SearchField } from '../../shared/ui/SearchField.jsx';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import { CourseTile } from './CourseTile.jsx';

const emptyFilters = { q: '', level: '', skill: '', topic: '', teacher: '' };

export function useCatalogFilters() {
  const [values, setValues] = useState(emptyFilters);
  const [page, setPage] = useState(1);

  function update(name, value) {
    setValues(previous => ({ ...previous, [name]: value }));
    setPage(1);
  }

  function clearFilters() {
    setValues(emptyFilters);
    setPage(1);
  }

  return { values, page, setPage, update, clearFilters };
}

export function PublishedCatalog({ account, catalog, filters }) {
  const { values, page, setPage, update, clearFilters } = filters;
  const params = new URLSearchParams({ page: String(page) });
  for (const [name, value] of Object.entries({
    ...values,
    q: values.q.trim(),
  })) {
    if (value) params.set(name, value);
  }
  const hasFilters = params.size > 1;
  if (account) params.set('excludeEnrolled', 'true');
  const filtered = hasFilters || page !== 1 || Boolean(account);
  const search = useRemote(filtered ? '/catalog?' + params : null, account?.id);
  const source = filtered ? search : catalog;
  const teachers = useRemote('/catalog/demo-teachers');
  return (
    <section className="course-hub__section">
      <h2>Khóa học đã xuất bản</h2>

      <CatalogFilters
        values={values}
        update={update}
        teachers={teachers.value}
      />
      {teachers.error && <LoadState remote={teachers} />}
      <LoadState
        remote={source}
        loading="Đang tải khóa học…"
      />
      {(source.value || hasFilters) && (
        <div className="course-hub__results">
          {source.value && <p role="status">{source.value.total} kết quả</p>}
          {hasFilters && (
            <button
              type="button"
              className="btn"
              onClick={clearFilters}
            >
              Xóa bộ lọc
            </button>
          )}
        </div>
      )}
      {source.value?.items.length === 0 && (
        <div className="course-hub__empty">
          <p>Không có khóa học phù hợp.</p>
          {hasFilters && (
            <button
              className="btn"
              type="button"
              onClick={clearFilters}
            >
              Xem tất cả khóa
            </button>
          )}
        </div>
      )}
      <div className="course-hub__grid">
        {source.value?.items.map(course => (
          <CourseTile
            key={course.id}
            course={course}
          />
        ))}
      </div>
      {source.value?.totalPages > 1 && (
        <div className="course-hub__pager">
          <button
            className="btn"
            disabled={page === 1}
            onClick={() => setPage(page - 1)}
          >
            ← Trước
          </button>
          <span>
            Trang {page}/{source.value.totalPages}
          </span>
          <button
            className="btn"
            disabled={page >= source.value.totalPages}
            onClick={() => setPage(page + 1)}
          >
            Sau →
          </button>
        </div>
      )}
    </section>
  );
}

function CatalogFilters({ values, update, teachers }) {
  const [expanded, setExpanded] = useState(false);
  const filtersId = useId();

  const fields = [
    { name: 'level', title: 'Trình độ', items: courseLevels },
    { name: 'skill', title: 'Kỹ năng', items: courseSkills },
    { name: 'topic', title: 'Chủ đề', items: courseTopics },
    {
      name: 'teacher',
      title: 'Giảng viên',
      items: teachers?.map(row => ({ value: row.id, title: row.name })) ?? [],
    },
  ];
  const activeCount = fields.filter(field => values[field.name]).length;
  const searchField = (
    <SearchField
      value={values.q}
      onChange={value => update('q', value.slice(0, 160))}
      placeholder="Tìm tên khóa học…"
      ariaLabel="Tìm tên khóa học"
    />
  );
  const selects = fields.map(({ title, name, items }) => (
    <FilterSelect
      key={name}
      title={title}
      value={values[name]}
      items={items}
      onChange={next => update(name, next)}
    />
  ));
  return (
    <div className="course-hub__filter-panel">
      <div className="course-hub__filter-search">
        {searchField}
        <button
          type="button"
          className="btn course-hub__filter-toggle"
          aria-expanded={expanded}
          aria-controls={filtersId}
          onClick={() => setExpanded(value => !value)}
        >
          Bộ lọc{activeCount > 0 && ` (${activeCount})`}
        </button>
      </div>
      <div
        className="course-hub__filter-fields"
        id={filtersId}
        data-expanded={expanded}
      >
        {selects}
      </div>
    </div>
  );
}
