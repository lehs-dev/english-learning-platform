import { DiscussionReportQueue } from '../../discussions/DiscussionReportQueue.jsx';
import { TeacherProfileReview } from '../../teachers/TeacherProfileReview.tsx';
import { StaffProfile } from '../StaffProfile.jsx';
import { AccountManagement } from './AccountManagement.jsx';
import { AdminOverview } from './AdminOverview.jsx';
import { AdminRecords, AdminResults } from './AdminRecords.jsx';
import { CourseApprovalQueue } from './CourseApprovalQueue.jsx';
import { StudyMaterialCatalog } from './materials/StudyMaterialCatalog.jsx';
import { AdminAnalytics, AdminAudit } from './reports/AdminReportsPanel.jsx';
import { TeacherApplicationQueue } from './TeacherApplicationQueue.jsx';

function ManageUsers({ account, data, tab, reload, action }) {
  return (
    data && (
      <AccountManagement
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
        <TeacherApplicationQueue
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
      <CourseApprovalQueue
        account={account}
        reloadDashboard={reload}
      />
    ),
  },
  { key: 'courses', title: 'Khóa học', Page: Records },
  {
    key: 'resources',
    title: 'Học liệu tự học',
    Page: ({ account }) => <StudyMaterialCatalog accountId={account.id} />,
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
    Page: ({ account }) => <AdminAnalytics accountId={account.id} />,
  },
  {
    key: 'audit',
    title: 'Nhật ký',
    Page: ({ account }) => <AdminAudit accountId={account.id} />,
  },
  { key: 'profile', title: 'Hồ sơ', Page: StaffProfile },
];
