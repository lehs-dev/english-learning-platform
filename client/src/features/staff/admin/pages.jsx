import { DiscussionReportQueue } from '../../../CourseDiscussion';
import {
  AcademicAnalytics,
  AcademicAudit,
} from '../../../AcademicAdminReportsPanel';
import { AcademicStudyMaterials } from '../../../AcademicStudyMaterials';
import { TeacherProfileReview } from '../../../app/TeacherProfilesPage';
import { StaffProfile } from '../StaffProfile';
import { AdminRecords, AdminResults } from './AdminRecords';
import { Users } from './Users';
import { Applications } from './Applications';
import { AdminOverview } from './AdminOverview';
import { ReviewCourses } from './ReviewCourses';

function ManageUsers({ account, data, tab, reload, action }) {
  return (
    data && (
      <Users
        accountId={account.id}
        canManage={data.canManageAccounts}
        canManageAdminStatus={data.canManageDemoAdminStatus}
        rows={data.accounts}
        roles={tab === 'roles'}
        reload={reload}
        run={action.run}
        busy={action.busy}
      />
    )
  );
}

function ManageApplications({ account, data, reload, action }) {
  return (
    data && (
      <>
        <Applications
          rows={data.applications}
          reload={reload}
          run={action.run}
          busy={action.busy}
          error={action.error}
        />
        <TeacherProfileReview
          accountId={account.id}
          academic
        />
      </>
    )
  );
}

function Records({ account, tab }) {
  return (
    <AdminRecords
      key={tab}
      tab={tab}
      accountId={account.id}
    />
  );
}

export const adminPages = [
  {
    key: 'overview',
    title: 'Tổng quan',
    Page: ({ data, link }) =>
      data && (
        <AdminOverview
          data={data}
          link={link}
        />
      ),
  },
  { key: 'users', title: 'Người dùng', Page: ManageUsers },
  { key: 'roles', title: 'Vai trò & quyền', Page: ManageUsers },
  { key: 'accounts', title: 'Hồ sơ ứng tuyển', Page: ManageApplications },
  {
    key: 'review',
    title: 'Kiểm duyệt khóa',
    Page: ({ account, reload }) => (
      <ReviewCourses
        account={account}
        reloadDashboard={reload}
      />
    ),
  },
  { key: 'courses', title: 'Khóa học', Page: Records },
  {
    key: 'resources',
    title: 'Học liệu tự học',
    Page: ({ account }) => <AcademicStudyMaterials accountId={account.id} />,
  },
  { key: 'enrollments', title: 'Ghi danh', Page: Records },
  {
    key: 'results',
    title: 'Kết quả học tập',
    Page: ({ data }) => data && <AdminResults data={data} />,
  },
  {
    key: 'discussion-reports',
    title: 'Báo cáo bình luận',
    Page: ({ account }) => <DiscussionReportQueue accountId={account.id} />,
  },
  {
    key: 'reports',
    title: 'Thống kê',
    Page: ({ account }) => <AcademicAnalytics accountId={account.id} />,
  },
  {
    key: 'audit',
    title: 'Nhật ký',
    Page: ({ account }) => <AcademicAudit accountId={account.id} />,
  },
  { key: 'profile', title: 'Hồ sơ', Page: StaffProfile },
];
