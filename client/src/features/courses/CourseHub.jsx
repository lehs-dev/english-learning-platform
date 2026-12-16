import { useRemote } from '../../shared/api/useRemote.js';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import { isRouteId } from './courseRoutes.js';
import { useCatalogFilters, PublishedCatalog } from './PublishedCatalog.jsx';
import { TeacherDirectory } from './TeacherDirectory.jsx';
import { CourseTile } from './CourseTile.jsx';
import { CourseDetail } from './CourseDetail.jsx';

export function CourseHub({
  parts,
  params,
  catalog,
  account,
  onLogin,
  refresh,
}) {
  const catalogRoute = parts[0] === 'khoa-hoc';
  const tab = params.get('tab');
  const teacherId = params.get('teacher');
  const directoryRoute =
    parts[0] === 'giao-vien' &&
    (tab === 'teachers' || (tab === 'courses' && teacherId));
  const ownedRoute = Boolean(account && !directoryRoute && tab === 'cua-toi');
  const selected = catalogRoute && isRouteId(parts[1]) ? parts[1] : null;
  const explore = !selected && !directoryRoute && !ownedRoute;

  // Keep filters when switching tabs or returning from a course detail page.
  const filters = useCatalogFilters();

  if (selected)
    return (
      <CourseDetail
        key={selected}
        id={selected}
        lessonId={parts[2]}
        sessionId={parts[3]}
        account={account}
        onLogin={onLogin}
        refresh={refresh}
      />
    );

  return (
    <div className={`v6-page course-hub${account ? '' : ' guest-course-hub'}`}>
      <header
        className={`course-hub__intro${explore ? ' course-hub__intro--banner' : ''}`}
      >
        <div>
          <h1>Học cùng giáo viên</h1>
          {explore && (
            <p>Tìm khóa học theo trình độ, kỹ năng hoặc giảng viên.</p>
          )}
        </div>
        {explore && (
          <img
            src="/media/course-hub-stationery.webp"
            alt=""
            width="900"
            height="506"
          />
        )}
      </header>
      <nav
        className="course-hub__tabs"
        aria-label="Điều hướng khóa học"
      >
        <a
          className="btn"
          aria-current={explore ? 'page' : undefined}
          href="#/khoa-hoc"
        >
          Khám phá khóa học
        </a>
        {account && (
          <a
            className="btn"
            aria-current={ownedRoute ? 'page' : undefined}
            href="#/khoa-hoc?tab=cua-toi"
          >
            Khóa của tôi
          </a>
        )}
        <a
          className="btn"
          aria-current={directoryRoute ? 'page' : undefined}
          href="#/giao-vien?tab=teachers"
        >
          Giảng viên
        </a>
      </nav>
      {directoryRoute ? (
        <TeacherDirectory teacherId={teacherId} />
      ) : ownedRoute ? (
        <MyCourses accountId={account.id} />
      ) : (
        <PublishedCatalog {...{ account, catalog, filters }} />
      )}
    </div>
  );
}

function MyCourses({ accountId }) {
  const enrollments = useRemote('/enrollments', accountId);
  return (
    <section className="course-hub__section">
      <h2>Khóa của tôi</h2>
      <LoadState
        remote={enrollments}
        loading="Đang tải khóa đã ghi danh…"
      />
      {enrollments.value?.length === 0 && (
        <div className="course-hub__empty">
          <p>Bạn chưa ghi danh khóa học nào.</p>
          <a
            className="btn"
            href="#/khoa-hoc"
          >
            Khám phá khóa học
          </a>
        </div>
      )}
      <div className="course-hub__grid">
        {enrollments.value?.map(course => (
          <CourseTile
            key={course.id}
            course={course}
            enrolled
          />
        ))}
      </div>
    </section>
  );
}
