import { useState } from 'react';
import { useRemote } from '../../../../shared/api/useRemote.js';
import { LoadState } from '../../../../shared/ui/LoadState.jsx';
import { Button } from '../../../../shared/ui/Button.jsx';
import { Card } from '../../../../shared/ui/Card.jsx';
import { ConfirmAction } from '../../../../shared/ui/ConfirmAction.jsx';
import { DataTable } from '../../../../shared/ui/DataTable.jsx';
import {
  studioState,
  studioStateLabel,
  studioCourseRoute,
  selectVersion,
  versionRows,
} from './courseVersions.js';
import { courseRoot, studioActions } from './studioActions.js';
import { CourseSummary } from './CourseSummary.jsx';
import { CourseOutline } from './CourseOutline.jsx';
import { StudioDialog } from './StudioDialog.jsx';

export function CourseStudio({
  accountId,
  run,
  busy,
  error,
  courseId,
  reloadDashboard,
}) {
  const remote = useRemote(courseRoot, accountId);
  const [form, setForm] = useState(null);
  const [confirmation, setConfirmation] = useState(null);
  const [showHistory, setShowHistory] = useState(false);
  const course = remote.value?.find(row => row.id === courseId);
  const editable =
    course && ['Draft', 'ChangesRequested'].includes(course.status);
  const hasChapters = course?.sections.some(section => !section.isDefault);

  const closeConfirmation = () => setConfirmation(null);
  const closeForm = () => setForm(null);
  const refresh = async () => {
    await remote.reload();
    await reloadDashboard();
  };

  const { publication, outline, save } = studioActions({
    accountId,
    course,
    run,
    refresh,
    closeForm,
    setConfirmation,
  });

  return (
    <>
      <LoadState remote={remote} />
      {remote.value && !course && (
        <CourseList
          rows={remote.value}
          courseId={courseId}
          onCreate={() => setForm({ type: 'course-new' })}
          showHistory={showHistory}
          setShowHistory={setShowHistory}
        />
      )}
      {course && (
        <>
          <CourseSummary
            {...{ course, editable, busy, publication }}
            versions={remote.value}
            onEdit={() => setForm({ type: 'course-edit' })}
          />
          <CourseOutline
            {...{ course, editable, busy, hasChapters, setForm, outline }}
          />
        </>
      )}
      {form && (
        <StudioDialog
          {...{
            form,
            course,
            busy,
            error,
            hasChapters,
            accountId,
            save,
            closeForm,
          }}
        />
      )}
      {confirmation && (
        <ConfirmAction
          {...confirmation}
          close={closeConfirmation}
          {...{ busy, error }}
        />
      )}
    </>
  );
}

function CourseList({ rows, courseId, onCreate, showHistory, setShowHistory }) {
  const shownRows = versionRows(rows, showHistory);
  return (
    <Card
      title="Khóa học của tôi"
      extra={
        <Button
          primary
          onClick={onCreate}
        >
          + Tạo khóa học
        </Button>
      }
    >
      {courseId && (
        <p role="status">
          Không tìm thấy phiên bản khóa trong danh sách của bạn.
        </p>
      )}
      <div
        className="v6-actions teacher-studio-views"
        role="group"
        aria-label="Nhóm phiên bản khóa"
      >
        <Button
          primary={!showHistory}
          aria-pressed={!showHistory}
          onClick={() => setShowHistory(false)}
        >
          Đang quản lý
        </Button>
        <Button
          primary={showHistory}
          aria-pressed={showHistory}
          onClick={() => setShowHistory(true)}
        >
          Lịch sử phiên bản
        </Button>
      </div>
      <p className="teacher-studio-intro">
        {showHistory
          ? 'Xem lại các phiên bản đã thay thế, lưu trữ hoặc bị ẩn.'
          : 'Mở bản nháp để soạn bài, theo dõi bản gửi duyệt hoặc xem bản đang nhận ghi danh.'}
      </p>
      <DataTable
        key={String(showHistory)}
        rows={shownRows}
        search={row => row.title}
        filterKey={studioState}
        filterOptions={[...new Set(shownRows.map(studioState))].map(value => ({
          value,
          title: studioStateLabel(value),
        }))}
        placeholder="Tìm khóa học…"
        columns={[
          [
            'Khóa học',
            row => <a href={studioCourseRoute(row.id)}>{row.title}</a>,
          ],
          ['Trình độ', row => row.level],
          ['Phiên bản', row => 'v' + row.versionNumber],
          [
            'Trạng thái',
            row => (
              <span
                className="teacher-course-state"
                data-state={studioState(row)}
              >
                {studioStateLabel(studioState(row))}
              </span>
            ),
          ],
          [
            'Giáo trình',
            row => <Button onClick={() => selectVersion(row.id)}>Mở →</Button>,
          ],
        ]}
      />
    </Card>
  );
}
