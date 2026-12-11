import React, { useId, useRef, useState } from 'react';
import { academic, useRemote } from './academic';
import { courseLevels, coursePrice, courseSkills, courseTopics } from './course-metadata';
import { CourseDiscussion } from './CourseDiscussion';
import { assignmentStatus, dateTime } from './academic-activity';
import { LearningActivities } from './app/LearningActivities';
import { CompletionResult } from './app/CompletionResult';
import { searchKey } from './preferences';
import { FilterSelect, SearchField } from './v6/ui';
import { AudioButton, Runner } from './study/Runner';
import './learner-course-hub.css';
import './learner-course-lesson.css';

const href = path => '#' + path;
const open = path => { location.hash = path; };
const guid = value => /^[0-9a-f-]{36}$/i.test(value || '');

export function LoadState({ remote, loading = 'Đang tải…' }) {
  if (remote.error) return <p role="alert" className="academic-error">{remote.error}{' '}
    <button className="btn" onClick={() => remote.reload().catch(() => {})}>Thử lại</button></p>;
  return remote.loading && !remote.value ? <p role="status">{loading}</p> : null;
}

export function CourseHub({ parts, params, catalog, account, onLogin, refresh }) {
  const [query, setQuery] = useState('');
  const [level, setLevel] = useState('');
  const [skill, setSkill] = useState('');
  const [topic, setTopic] = useState('');
  const [teacher, setTeacher] = useState('');
  const [paid, setPaid] = useState('');
  const [page, setPage] = useState(1);
  const catalogRoute = parts[0] === 'khoa-hoc';
  const tab = params.get('tab');
  const teacherId = params.get('teacher');
  const directoryRoute = parts[0] === 'giao-vien' && (tab === 'teachers' || (tab === 'courses' && teacherId));
  const assignmentsRoute = parts[0] === 'bai-duoc-giao' || (account && tab === 'tasks');
  const ownedRoute = Boolean(account && !directoryRoute && !assignmentsRoute && tab === 'cua-toi');
  const selected = catalogRoute && guid(parts[1]) ? parts[1] : null;
  const filters = new URLSearchParams({ page: String(page) });
  if (query.trim()) filters.set('q', query.trim());
  if (level) filters.set('level', level);
  if (skill) filters.set('skill', skill);
  if (topic) filters.set('topic', topic);
  if (teacher) filters.set('teacher', teacher);
  if (paid) filters.set('paid', paid);
  if (account) filters.set('excludeEnrolled', 'true');
  const hasFilters = Boolean(query.trim() || level || skill || topic || teacher || paid);
  const filtered = hasFilters || page !== 1 || Boolean(account);
  function clearFilters() {
    setQuery(''); setLevel(''); setSkill(''); setTopic(''); setTeacher(''); setPaid(''); setPage(1);
  }
  const explore = !selected && !assignmentsRoute && !directoryRoute && !ownedRoute;
  const search = useRemote(filtered && explore ? '/catalog?' + filters : null, account?.id);
  const source = filtered ? search : catalog;
  const teachers = useRemote(explore ? '/catalog/demo-teachers' : null);
  const enrollments = useRemote(!selected && ownedRoute ? '/enrollments' : null, account?.id);
  const assignments = useRemote(account && assignmentsRoute ? '/demo/assignments' : null, account?.id);
  const learner = Boolean(account);
  const filterFields = [
    { title: 'Trình độ', value: level, update: setLevel, items: courseLevels },
    { title: 'Kỹ năng', value: skill, update: setSkill, items: courseSkills },
    { title: 'Chủ đề', value: topic, update: setTopic, items: courseTopics },
    { title: 'Giảng viên', value: teacher, update: setTeacher,
      items: teachers.value?.map(row => ({ value: row.id, title: row.name })) ?? [] },
    { title: 'Học phí', value: paid, update: setPaid,
      items: [{ value: 'false', title: 'Miễn phí' }, { value: 'true', title: 'Có phí' }] },
  ];

  if (selected) return <CourseDetail key={selected} id={selected} lessonId={parts[2]} sessionId={parts[3]}
    account={account} onLogin={onLogin} refresh={refresh}/>;

  return <div className={learner ? 'v6-page course-hub' : 'v6-page'}>
    {learner ? <header className={`course-hub__intro${explore ? ' course-hub__intro--banner' : ''}`}>
      <div><h1>Học cùng giáo viên</h1>
        {explore && <p>Tìm khóa học theo trình độ, kỹ năng hoặc giảng viên.</p>}
      </div>
      {explore && <img src="/media/course-hub-stationery.webp" alt="" width="900" height="506"/>}
    </header> : <header className="study-head study-reading"><div><h1>🎓 Học cùng giáo viên</h1><p>Khóa học và bài tập từ giảng viên EStudy.</p></div></header>}
    <nav className={learner ? 'course-hub__tabs' : 'hub-tabs'} aria-label="Điều hướng khóa học">
      <a className="btn"
        aria-current={explore ? 'page' : undefined} href="#/khoa-hoc">Khám phá khóa học</a>
      {account && <a className="btn" aria-current={ownedRoute ? 'page' : undefined} href="#/khoa-hoc?tab=cua-toi">Khóa của tôi</a>}
      <a className="btn" aria-current={directoryRoute ? 'page' : undefined} href="#/giao-vien?tab=teachers">Giảng viên</a>
      {account && <a className="btn"
        aria-current={assignmentsRoute ? 'page' : undefined} href="#/bai-duoc-giao">Bài được giao</a>}
    </nav>
    {directoryRoute ? <TeacherDirectory teacherId={teacherId} learner={learner}/> : assignmentsRoute && learner ?
      <CourseAssignments remote={assignments}/> : ownedRoute ?
      <section className="course-hub__section">
        <h2>Khóa của tôi</h2><LoadState remote={enrollments} loading="Đang tải khóa đã ghi danh…"/>
        {enrollments.value?.length === 0 && <div className="course-hub__empty">
          <p>Bạn chưa ghi danh khóa học nào.</p><a className="btn" href="#/khoa-hoc">Khám phá khóa học</a>
        </div>}
        <div className="course-hub__grid">{enrollments.value?.map(course =>
          <CourseTile key={course.id} course={course} learner enrolled/>)}</div>
      </section> : <section className={learner ? 'course-hub__section' : 'study-card'}>
        <h2>Khóa học đã xuất bản</h2>
        <CatalogFilters learner={learner} query={query} fields={filterFields} hasFilters={hasFilters} clear={clearFilters}
          search={value => { setQuery(value.slice(0, 160)); setPage(1); }} resetPage={() => setPage(1)}/>
        {teachers.error && <LoadState remote={teachers}/>}
        <LoadState remote={source} loading="Đang tải khóa học…"/>
        {learner ? (source.value || hasFilters) && <div className="course-hub__results">
          {source.value && <p role="status">{source.value.total} kết quả</p>}
          {hasFilters && <button type="button" className="btn" onClick={clearFilters}>Xóa bộ lọc</button>}
        </div> : source.value && <p role="status">{source.value.total} kết quả</p>}
        {source.value?.items.length === 0 && <div className={learner ? 'course-hub__empty' : undefined}>
          <p>Không có khóa học phù hợp.</p>
          {learner && hasFilters && <button className="btn" type="button" onClick={clearFilters}>Xem tất cả khóa</button>}
        </div>}
        <div className={learner ? 'course-hub__grid' : 'study-grid'}>{source.value?.items.map(course =>
          <CourseTile key={course.id} course={course} learner={learner}/>)}</div>
        {source.value?.totalPages > 1 && <div className={learner ? 'course-hub__pager' : 'study-actions'}>
          <button className="btn" disabled={page === 1} onClick={() => setPage(page - 1)}>← Trước</button>
          <span>Trang {page}/{source.value.totalPages}</span>
          <button className="btn" disabled={page >= source.value.totalPages} onClick={() => setPage(page + 1)}>Sau →</button>
        </div>}
      </section>}
  </div>;
}

function CatalogFilters({ learner, query, fields, hasFilters, clear, search, resetPage }) {
  const [expanded, setExpanded] = useState(false);
  const filtersId = useId();
  const activeCount = fields.filter(field => field.value).length;
  const searchField = <SearchField value={query} onChange={search} placeholder="Tìm tên khóa học…"
    ariaLabel={learner ? 'Tìm tên khóa học' : undefined}/>;
  const selects = fields.map(({ title, value, update, items }) =>
    <FilterSelect key={title} title={title} value={value} items={items}
      onChange={next => { update(next); resetPage(); }}/>);
  const clearButton = hasFilters && <button type="button" className="btn" onClick={clear}>Xóa bộ lọc</button>;
  if (!learner) return <div className="v6-toolbar">{searchField}{selects}{clearButton}</div>;
  return <div className="course-hub__filter-panel">
    <div className="course-hub__filter-search">{searchField}
      <button type="button" className="btn course-hub__filter-toggle" aria-expanded={expanded} aria-controls={filtersId}
        onClick={() => setExpanded(value => !value)}>Bộ lọc{activeCount > 0 && ` (${activeCount})`}</button>
    </div>
    <div className="course-hub__filter-fields" id={filtersId} data-expanded={expanded}>{selects}</div>
  </div>;
}

function CourseAssignments({ remote }) {
  return <section className="course-hub__section">
    <h2>Bài được giao</h2><LoadState remote={remote} loading="Đang tải bài được giao…"/>
    {remote.value?.length === 0 && <p className="course-hub__empty">Chưa có bài được giao.</p>}
    <div className="course-hub__assignment-list">{remote.value?.map(row => <article className="course-hub__assignment" key={row.id}>
      <div className="course-hub__assignment-header"><div>
        {row.course && <p>{row.course}</p>}
        <h3>{row.revokedAt ? row.title : <a href={href('/' + (row.launchPath || row.activityId))}>{row.title} <span aria-hidden="true">↗</span></a>}</h3>
      </div><span className="course-hub__chip" data-status={row.status}>{assignmentStatus(row.status)}
        {row.percent != null && ` · ${row.percent}%`}{row.passed != null && (row.passed ? ' · Đạt' : ' · Chưa đạt')}
      </span></div>
      {row.dueAt && <p className="course-hub__due">Hạn nộp <time dateTime={row.dueAt}>{dateTime.format(new Date(row.dueAt))}</time></p>}
      {row.instructions && <p>{row.instructions}</p>}
      {row.feedback && <p className="course-hub__assignment-feedback"><strong>Nhận xét</strong> · {row.feedback}</p>}
    </article>)}</div>
  </section>;
}

function TeacherDirectory({ teacherId, learner }) {
  const remote = useRemote('/catalog/demo-teachers');
  const [query, setQuery] = useState('');
  const names = remote.value?.filter(row => (!teacherId || row.id === teacherId) &&
    searchKey(row.name + ' ' + (row.specialties || '')).includes(searchKey(query)));
  return <section className={learner ? 'course-hub__section' : 'study-card'}>
    <div className={learner ? 'course-hub__directory-header' : 'study-between'}><h2>Giảng viên EStudy</h2>
    {teacherId ? <a href="#/giao-vien?tab=teachers">← Tất cả giảng viên</a> :
      <SearchField value={query} onChange={setQuery} ariaLabel="Tìm giảng viên" placeholder="Tìm tên hoặc chuyên môn…"/>}</div>
    <LoadState remote={remote} loading="Đang tải giảng viên…"/>
    {names?.length === 0 && <p className={learner ? 'course-hub__empty' : undefined}>Không tìm thấy giảng viên có khóa đã xuất bản.</p>}
    <div className={learner ? 'course-hub__grid' : 'study-grid academic-card-actions'}>{names?.map(row => teacherId ?
      <div key={row.id} className={learner ? 'course-hub__profile' : 'academic-directory-course-list'}>
        <div className={learner ? 'course-hub__teacher-bio' : undefined}>
          <div className={learner ? 'course-hub__teacher-heading' : undefined}>
            {learner ? <TeacherAvatar teacher={row}/> : row.avatarUrl &&
              <img className="academic-avatar-preview" alt={`Ảnh đại diện ${row.name}`} src={row.avatarUrl}/>}
            <h3>{row.name}</h3>
          </div>
          {row.introduction && <p>{row.introduction}</p>}
          {row.specialties && <p><strong>Chuyên môn</strong> · {row.specialties}</p>}
          {row.qualifications && <p><strong>Bằng cấp</strong> · {row.qualifications}</p>}
          {row.experience && <p><strong>Kinh nghiệm</strong> · {row.experience}</p>}
          {row.levels?.length > 0 && <p><strong>Trình độ giảng dạy</strong> · {row.levels.join(', ')}</p>}
        </div>
        <div className={learner ? 'course-hub__grid' : undefined}>{row.courses.map(course =>
          <CourseTile key={course.id} course={course} learner={learner}/>)}</div>
      </div> : <a key={row.id} className={learner ? 'course-hub__teacher' : 'study-tile'}
        href={href('/giao-vien?tab=courses&teacher=' + row.id)}>
        {learner ? <TeacherAvatar teacher={row}/> : <span className="study-tile-icon">
          {row.avatarUrl ? <img className="academic-avatar" alt="" src={row.avatarUrl}/> : '🎓'}</span>}
        <div><b>{row.name}</b><small>{row.courses.length} khóa đã xuất bản</small>
          {row.introduction && <p>{row.introduction}</p>}</div><span aria-hidden="true">›</span>
      </a>)}</div>
  </section>;
}

function TeacherAvatar({ teacher }) {
  const initials = teacher.name.trim().split(/\s+/).slice(-2).map(part => Array.from(part)[0]).join('').toUpperCase();
  return <span className="course-hub__avatar" aria-hidden="true">{teacher.avatarUrl ?
    <img alt="" src={teacher.avatarUrl} loading="lazy"/> : initials}</span>;
}

function CourseTile({ course, learner, enrolled }) {
  if (learner) {
    const status = enrolled ? { Active: 'Đang học', Completed: 'Đã hoàn thành', Withdrawn: 'Đã hủy ghi danh' }[course.status] :
      course.priceVnd != null && coursePrice(course.priceVnd);
    return <a className="course-hub__course" data-level={course.level}
      href={href('/khoa-hoc/' + (enrolled ? course.courseVersionId : course.id))}>
      <div className="course-hub__course-meta">
        <span className="course-hub__level" aria-label={`Trình độ ${course.level}`}>{course.level}</span>
        {status && <span className="course-hub__chip" data-status={course.status}>{status}</span>}
      </div>
      <div className="course-hub__course-body">
        <h3>{course.title}</h3>
        {course.teacherName && <p>{course.teacherName}</p>}
        <span className="course-hub__course-link" aria-hidden="true">{enrolled ? 'Mở khóa học' : 'Xem khóa học'} <span>→</span></span>
      </div>
    </a>;
  }
  return <a className="study-tile" href={href('/khoa-hoc/' + course.id)}><span className="study-tile-icon">📘</span>
    <div><b>{course.title}</b><small>{course.level} · {coursePrice(course.priceVnd)}{course.teacherName && ` · ${course.teacherName}`}</small></div><span>›</span></a>;
}

function CourseDetail({ id, lessonId, sessionId, account, onLogin, refresh }) {
  const enrollment = useRemote(account ? `/enrollments/${id}?includePinned=true` : null, account?.id);
  const currentEnrollment = enrollment.value?.enrollment;
  const enrollmentId = currentEnrollment?.status !== 'Withdrawn' ? currentEnrollment?.id : null;
  const pinned = enrollment.value?.pinnedEnrollment;
  const coursePath = enrollmentId ? `/enrollments/${id}/outline` : `/catalog/${id}`;
  const course = useRemote(account && !enrollment.value && !enrollment.error ? null : coursePath, account?.id);
  const sessionOpen = Boolean(account && guid(sessionId));
  const currentLesson = course.value?.lessons.findIndex(lesson => lesson.id === lessonId) ?? -1;
  const progressPage = 1 + Math.floor(Math.max(0, currentLesson) / 50);
  const progress = useRemote(enrollmentId && !sessionOpen ? `/progress/${enrollmentId}/lessons?pageSize=50&page=${progressPage}` : null, account?.id);
  const summary = useRemote(enrollmentId && !sessionOpen ? `/progress/${enrollmentId}/summary` : null, account?.id);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const starting = useRef(false);

  async function enroll() {
    setBusy(true);
    setError('');
    try {
      const enrolled = await academic('/enrollments', { courseVersionId: id, expectedAccountId: account.id });
      if (enrolled.courseVersionId !== id) open('/khoa-hoc/' + enrolled.courseVersionId);
      else {
        setNotice('Đã ghi danh. Mở một bài để bắt đầu học.');
        await enrollment.reload();
      }
    }
    catch (error) { setError(error.message); }
    finally { setBusy(false); }
  }

  async function start(targetLessonId) {
    if (!enrollmentId || !targetLessonId || starting.current) return;
    starting.current = true;
    setBusy(true);
    setError('');
    try {
      const session = await academic('/sessions', { enrollmentId, lessonId: targetLessonId,
        mode: 'Study', requestKey: crypto.randomUUID() }, account.id);
      open('/khoa-hoc/' + id + '/' + targetLessonId + '/' + session.id);
    } catch (error) { setError(error.message); }
    finally { starting.current = false; setBusy(false); }
  }

  if (sessionOpen) return <CourseSession key={sessionId} id={sessionId} account={account} refresh={refresh}
    courseId={id} courseTitle={course.value?.title} lessons={course.value?.lessons}
    restart={start} starting={busy} startError={error}/>;

  const details = course.value;
  const selected = details?.lessons.find(lesson => lesson.id === lessonId);
  if (!account) return <GuestCoursePreview course={course} lesson={selected} onLogin={onLogin}/>;

  const lessonProgress = progress.value?.items.find(item => item.lessonId === lessonId);
  const openLessonSession = lessonProgress?.openSessionId;
  const paidCourse = details?.priceVnd > 0;
  const progressSummary = summary.value;
  return <div className="teacher-course-view">
    <nav className="teacher-lesson-breadcrumbs" aria-label="Đường dẫn khóa học">
      <a href="#/khoa-hoc">← Danh mục</a>
      {selected && <><span aria-hidden="true">/</span><a href={href('/khoa-hoc/' + id)}>{details.title}</a></>}
    </nav>
    <header className="teacher-lesson-hero">
      {details && <ul className="teacher-lesson-meta" aria-label="Thông tin khóa học">
        <li>Trình độ {details.level}</li><li>{coursePrice(details.priceVnd)}</li>
        {details.estimatedMinutes > 0 && <li>Thời lượng dự kiến · {details.estimatedMinutes} phút</li>}
      </ul>}
      <h1>{selected?.title || details?.title || 'Khóa học'}</h1>
      {details?.summary && !selected && <p>{details.summary}</p>}
      {details?.teacherId && <div className="teacher-lesson-byline">
        <span>Giảng viên</span>
        <a href={href('/giao-vien?tab=courses&teacher=' + details.teacherId)}>{details.teacherName || 'Xem hồ sơ'}</a>
      </div>}
    </header>
    <LoadState remote={course}/><LoadState remote={enrollment}/>
    {notice && <p role="status" className="teacher-lesson-notice">{notice}</p>}
    {error && <p role="alert" className="study-error">{error}</p>}
    {details && <div className="teacher-lesson-layout">
      <div className="teacher-lesson-main">
        {!selected && details.objective && <section className="teacher-lesson-surface">
          <h2>Mục tiêu học tập</h2><p className="teacher-lesson-objective">{details.objective}</p>
        </section>}
        <section className="teacher-lesson-surface">
          <div className="teacher-lesson-outline-heading">
            <h2>Giáo trình khóa học</h2><span>{details.lessons.length} bài học</span>
          </div>
          <ol className="teacher-lesson-outline" role="list">
            {details.lessons.map((lesson, index) => {
              const completed = progress.value?.items?.some(item => item.lessonId === lesson.id && item.isCompleted);
              const title = `Bài ${index + 1} · ${lesson.title}`;
              const statusId = completed ? `teacher-lesson-status-${lesson.id}` : undefined;
              const content = <>
                <span className="teacher-lesson-index" aria-hidden="true">{index + 1}</span>
                <strong>{lesson.title}</strong>
                {completed && <span className="teacher-lesson-done" id={statusId}>Đã hoàn thành</span>}
              </>;
              return <li key={lesson.id}>
                {enrollmentId ? <a href={href(`/khoa-hoc/${id}/${lesson.id}`)} aria-label={title}
                  aria-describedby={statusId} aria-current={lesson.id === lessonId ? 'page' : undefined}>
                  {content}<span className="teacher-lesson-arrow" aria-hidden="true">↗</span>
                </a> : <div>{content}</div>}
              </li>;
            })}
          </ol>
        </section>
        {selected && enrollmentId && <LessonNavigation versionId={id} lessonId={lessonId} lessons={details.lessons}/>}
      </div>
      <aside className="teacher-lesson-surface teacher-lesson-enrollment" aria-label={enrollmentId ? 'Tiến độ khóa học' : 'Ghi danh khóa học'}>
        <h2>{enrollmentId ? 'Tiến độ khóa học' : 'Ghi danh khóa học'}</h2>
        <LoadState remote={summary}/>
        {progressSummary && <>
          {progressSummary.totalLessons > 0 && <progress aria-label="Tiến độ khóa học"
            value={progressSummary.completedLessons} max={progressSummary.totalLessons}/>}
          <p>{progressSummary.completedLessons}/{progressSummary.totalLessons} bài hoàn thành
            {progressSummary.firstCompletedAt && ` · Hoàn thành khóa ngày ${dateTime.format(new Date(progressSummary.firstCompletedAt))}`}</p>
        </>}
        {pinned && <a className="btn dark" href={href('/khoa-hoc/' + pinned.courseVersionId)}>Mở khóa đã ghi danh →</a>}
        {currentEnrollment?.status === 'Withdrawn' && !pinned && <p>Ghi danh này đã được hủy.</p>}
        {paidCourse && !enrollmentId && !pinned && <p>Khóa học có phí đang chờ mở đăng ký.</p>}
        {!paidCourse && enrollment.value && !currentEnrollment && !pinned &&
          <button className="btn dark" onClick={enroll} disabled={busy}>Ghi danh miễn phí →</button>}
        {selected && enrollmentId && <div className="teacher-lesson-action-stack">
          {openLessonSession ? <a className="btn dark" href={href(`/khoa-hoc/${id}/${lessonId}/${openLessonSession}`)}>Tiếp tục bài học →</a>
            : <button className="btn dark" onClick={() => start(lessonId)} disabled={busy}>{lessonProgress?.isCompleted ? 'Học lại bài' : 'Mở bài học'} →</button>}
          {lessonProgress?.lastSessionId && <a className="btn" href={href(`/khoa-hoc/${id}/${lessonId}/${lessonProgress.lastSessionId}`)}>Kết quả gần nhất</a>}
        </div>}
      </aside>
    </div>}
    {selected && enrollmentId && <div className="teacher-lesson-discussion">
      <CourseDiscussion key={selected.id} versionId={id} lessonId={selected.id} accountId={account.id}/>
    </div>}
  </div>;
}

function GuestCoursePreview({ course, lesson, onLogin }) {
  const details = course.value;
  return <>
    <header className="study-head study-reading"><div><h1>{details?.title || 'Khóa học'}</h1>
      {details && <p>Trình độ {details.level} · {coursePrice(details.priceVnd)}</p>}</div>
      <a className="btn" href="#/khoa-hoc">← Danh mục</a></header>
    <LoadState remote={course}/>
    {details && <section className="study-card">
      {details.summary && <p>{details.summary}</p>}
      {details.objective && <p><strong>Mục tiêu học tập</strong> · {details.objective}</p>}
      {details.estimatedMinutes > 0 && <p><strong>Thời lượng dự kiến</strong> · {details.estimatedMinutes} phút</p>}
      {details.teacherId && <p>Giảng viên <a href={href('/giao-vien?tab=courses&teacher=' + details.teacherId)}>
        {details.teacherName || 'Xem hồ sơ'}</a></p>}
      <h2>{lesson?.title || 'Giáo trình khóa học'}</h2>
      {details.priceVnd > 0 ? <p>Khóa học có phí đang chờ mở đăng ký.</p> :
        <button className="btn dark" onClick={onLogin}>Đăng nhập để ghi danh →</button>}
      <div className="study-grid">{details.lessons.map((item, index) => <div className="study-tile" key={item.id}>
        <span className="study-tile-icon">📖</span><b>Bài {index + 1} · {item.title}</b>
      </div>)}</div>
    </section>}
  </>;
}

function LessonNavigation({ versionId, lessonId, lessons }) {
  const index = lessons?.findIndex(lesson => lesson.id === lessonId) ?? -1;
  if (index < 0 || lessons.length < 2) return null;
  const previous = lessons[index - 1];
  const next = lessons[index + 1];
  const path = item => href(`/khoa-hoc/${versionId}/${item.id}`);
  return <nav className="teacher-lesson-neighbors" aria-label="Điều hướng bài học">
    {previous && <a className="teacher-lesson-previous" href={path(previous)} aria-label={`Bài trước · ${previous.title}`}>
      <span aria-hidden="true">←</span><div><small>Bài trước</small><strong>{previous.title}</strong></div>
    </a>}
    {next && <a className="teacher-lesson-next" href={path(next)} aria-label={`Bài tiếp theo · ${next.title}`}>
      <div><small>Bài tiếp theo</small><strong>{next.title}</strong></div><span aria-hidden="true">→</span>
    </a>}
  </nav>;
}

function CourseSession({ id, account, courseId, courseTitle, lessons, refresh, restart, starting, startError }) {
  const remote = useRemote('/sessions/' + id, account.id);
  const [session, setSession] = useState(null);
  const current = session || remote.value;
  const result = useRemote(current?.status === 'Completed' ? '/sessions/' + id + '/result' : null, account.id);
  const [busy, setBusy] = useState(false);
  const pending = useRef(false);
  const retry = useRef(null);
  const [error, setError] = useState('');

  async function command(path, data = {}) {
    if (pending.current) return;
    pending.current = true;
    setBusy(true);
    setError('');
    try {
      const input = { revision: current.revision, ...data };
      const intent = JSON.stringify([path, input]);
      if (retry.current?.intent !== intent) retry.current = { intent, requestKey: crypto.randomUUID() };
      const answer = await academic('/sessions/' + id + '/' + path, { ...input, requestKey: retry.current.requestKey }, account.id);
      setSession(await remote.reload());
      retry.current = null;
      if (path === 'complete') await refresh?.();
      return answer;
    } catch (error) {
      setError(error.message);
      throw error;
    } finally { pending.current = false; setBusy(false); }
  }
  const issue = (...args) => command(...args).catch(() => {});

  return <div className="teacher-course-view teacher-course-session">
    <nav className="teacher-lesson-breadcrumbs" aria-label="Đường dẫn bài học">
      <a href={href(`/khoa-hoc/${courseId}`)}>← Về khóa học</a>
    </nav>
    <header className="teacher-lesson-hero">
      {courseTitle && <p className="teacher-session-course-name">{courseTitle}</p>}
      <h1>{current?.lessonTitle || 'Bài học'}</h1>
    </header>
    <LoadState remote={remote}/>{(error || startError) && <p className="study-error" role="alert">{error || startError}</p>}
    {current && <section className="teacher-session-content">
      {current.status === 'Completed' ? <div className="teacher-session-result">
        <LoadState remote={result}/>{result.value && <CompletionResult result={result.value}/>}
        {current.courseVersionId === courseId && <div className="teacher-session-actions">
          <button className="btn dark" disabled={starting} onClick={() => restart(current.lessonId)}>Học lại bài</button>
        </div>}
      </div>
        : current.status === 'Paused' ? <div className="teacher-lesson-surface teacher-session-paused">
          <p>Bài học đã tạm dừng.</p>
          <button className="btn dark" onClick={() => issue('resume')} disabled={busy}>Tiếp tục bài học</button>
        </div>
        : current.status === 'Active' ? <>
          <LearningActivities session={current} busy={busy} accountId={account.id}
            onSubmit={(exerciseId, answer) => command('answers', { exerciseId, answer })}
            onAcknowledge={block => issue('instructions/' + block + '/acknowledge')}
            onAssistance={(action, exercise) => issue('exercises/' + exercise + '/' + action)}/>
          <div className="teacher-session-actions">
            <button className="btn" onClick={() => issue('pause')} disabled={busy}>Tạm dừng</button>
            <button className="btn dark" onClick={() => issue('complete')} disabled={busy}>Hoàn thành bài học</button>
          </div></> : <p className="teacher-lesson-surface">Phiên học đã kết thúc.</p>}
    </section>}
    {current?.courseVersionId === courseId && <LessonNavigation versionId={courseId} lessonId={current.lessonId} lessons={lessons}/>}
    {current?.lessonId && current.courseVersionId && <div className="teacher-lesson-discussion">
      <CourseDiscussion versionId={current.courseVersionId} lessonId={current.lessonId} accountId={account.id}/>
    </div>}
  </div>;
}

export function CurriculumPanel({ account, parts, notify, refresh }) {
  const list = useRemote('/curricula', account.id);
  const versionId = guid(parts[1]) ? parts[1] : list.value?.selection?.curriculumVersionId;
  const details = useRemote(versionId ? '/curricula/' + versionId : null, account.id);
  const [busy, setBusy] = useState(false);

  async function act(fn) {
    setBusy(true);
    try { await fn(); }
    catch (error) { notify(error.message); }
    finally { setBusy(false); }
  }

  async function select() {
    await academic('/curriculum-enrollments', { versionId, expectedAccountId: account.id,
      expectedSelectionId: list.value?.selection?.id || null });
    await list.reload();
    await details.reload();
    await refresh();
    notify('Đã chọn giáo trình.');
  }

  async function launch(chapter, item) {
    const { target } = await academic('/curricula/' + versionId + '/chapters/' + chapter + '/items/' + item + '/launch', undefined, account.id);
    if (target.vocabularyGroupId) {
      open('/tu-vung/giao-trinh-' + target.vocabularyGroupId);
      return;
    }
    if (!target.enrollmentId) {
      const enrolled = await academic('/enrollments', { courseVersionId: target.courseVersionId, expectedAccountId: account.id });
      if (enrolled.courseVersionId !== target.courseVersionId) {
        open('/khoa-hoc/' + enrolled.courseVersionId);
        return;
      }
    }
    open('/khoa-hoc/' + target.courseVersionId + '/' + target.lessonId);
  }

  return <section className="study-card"><h2>Giáo trình EStudy</h2><LoadState remote={list}/><LoadState remote={details}/>
    <div className="study-modes" aria-label="Giáo trình">{list.value?.items.map(item =>
      <a className={'btn' + (item.id === versionId ? ' dark' : '')} key={item.id} aria-current={item.id === versionId ? 'page' : undefined}
        href={href('/lo-trinh/' + item.id)}>{item.title} · {item.level}</a>)}</div>
    {list.value?.items.length === 0 && <p>Chưa có giáo trình xuất bản.</p>}
    {details.value && <><h3>{details.value.version.title}</h3>
      {list.value?.selection?.curriculumVersionId !== versionId && <button className="btn dark" disabled={busy || !details.value.canSelect}
        onClick={() => act(select)}>{busy ? 'Đang cập nhật…' : 'Chọn giáo trình'}</button>}
      {details.value.chapters.map(chapter => <div key={chapter.id}><h4>{chapter.title}</h4><div className="study-grid">
        {chapter.items.map(item => <button className="study-tile" key={item.id} type="button"
          disabled={busy || !item.isAvailable || list.value?.selection?.curriculumVersionId !== versionId}
          onClick={() => act(() => launch(chapter.id, item.id))}><span className="study-tile-icon">{item.isCompleted ? '✅' : '📘'}</span>
          <div><b>{item.title}</b><small>{item.hasPassed ? 'Đã đạt' : item.isCompleted ? 'Đã học' : item.isAvailable ? 'Chưa hoàn thành' : 'Tạm ẩn'}</small></div><span>›</span></button>)}
      </div></div>)}
    </>}
  </section>;
}

export function CurriculumVocabularyPage({ groupId, context }) {
  const remote = useRemote('/demo/curriculum-vocabulary/' + groupId, context.data.id);
  const [mode, setMode] = useState('flash');
  const group = remote.value;
  const modes = [['flash', 'Thẻ ghi nhớ'], ['spell', 'Gõ từ']];
  if (group && new Set(group.words.map(word => word.meaning)).size > 1) modes.splice(1, 0, ['meaning', 'Chọn nghĩa']);
  const back = '/lo-trinh';
  return <><header className="study-head study-vocabulary"><div><span className="study-kicker">ESTUDY · GIÁO TRÌNH</span>
    <h1>📒 {group?.title || 'Từ vựng giáo trình'}</h1>{group && <p>{group.level} · {group.words.length} mục từ</p>}</div>
    <a className="btn" href={href(back)}>← Về giáo trình</a></header><LoadState remote={remote}/>
    {group && <><div className="study-modes" aria-label="Chế độ luyện">{modes.map(([key, label]) =>
      <button key={key} className={mode === key ? 'selected' : ''} aria-pressed={mode === key} onClick={() => setMode(key)}>{label}</button>)}</div>
      <Runner key={mode} ctx={context} back={back} activity={{ id: group.id, title: group.title, level: group.level,
        module: 'Vocabulary', mode, items: group.words.map(word => ({ id: word.id, type: mode === 'flash' ? 'confirm' : mode === 'meaning' ? 'choice' : 'text' })) }}/>
      <section className="study-card"><details><summary>Từ và ví dụ trong nhóm</summary><div className="study-wordlist">
        {group.words.map(word => <div key={word.id}><div><b>{word.displayTerm}</b> · {word.meaning}
          {word.example && <small>{word.example}</small>}</div><AudioButton text={word.displayTerm} data={context.data} notify={context.notify}/></div>)}
      </div></details></section></>}
  </>;
}
