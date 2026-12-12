import { Card } from '../../../shared/ui/Card.jsx';
import { TeacherDiscussionInbox } from '../../discussions/TeacherDiscussionInbox.jsx';
import { StaffProfile } from '../StaffProfile.jsx';
import { LearnerRoster } from './LearnerRoster.jsx';
import { TeacherOverview } from './TeacherOverview.jsx';
import { TeacherReports } from './TeacherReports.jsx';
import { TeacherQuestionBank } from './questions/TeacherQuestionBank.jsx';
import { CourseStudio } from './studio/CourseStudio.jsx';

function Courses({ account, parts, data, link, action, reload }) {
  if (!data) return null;
  if (!data.canCreateCourses)
    return (
      <Card title="Quyền soạn khóa">
        <p>
          Tài khoản hiện chưa có quyền soạn khóa học. Quản trị viên có thể cấp
          lại quyền.
        </p>
        <a
          className="btn"
          href={link('students')}
        >
          Xem học viên →
        </a>
      </Card>
    );
  return (
    <CourseStudio
      accountId={account.id}
      run={action.run}
      busy={action.busy}
      error={action.error}
      courseId={parts[2]}
      reloadDashboard={reload}
    />
  );
}

export const teacherPages = [
  {
    key: 'overview',
    title: 'Tổng quan',
    Page: ({ data, link }) =>
      data && (
        <TeacherOverview
          data={data}
          link={link}
        />
      ),
  },
  { key: 'courses', title: 'Khóa học', Page: Courses },
  {
    key: 'bank',
    title: 'Ngân hàng câu hỏi',
    Page: ({ account }) => <TeacherQuestionBank accountId={account.id} />,
  },
  {
    key: 'students',
    title: 'Học viên',
    Page: ({ data }) => data && <LearnerRoster rows={data.roster} />,
  },
  {
    key: 'discussion',
    title: 'Thảo luận',
    Page: ({ account, parts }) => (
      <TeacherDiscussionInbox
        accountId={account.id}
        versionId={parts[2]}
        lessonId={parts[3]}
      />
    ),
  },
  {
    key: 'reports',
    title: 'Báo cáo',
    Page: ({ account }) => <TeacherReports accountId={account.id} />,
  },
  { key: 'profile', title: 'Hồ sơ', Page: StaffProfile },
];
