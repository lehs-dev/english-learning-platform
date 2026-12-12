import { useState } from 'react';
import { dateTimeFormatter } from '../../../shared/formatting/dateTime.js';
import { Button } from '../../../shared/ui/Button.jsx';
import { Card } from '../../../shared/ui/Card.jsx';
import { Form } from '../../../shared/ui/Form.jsx';
import { Modal } from '../../../shared/ui/Modal.jsx';
import { DataTable } from '../../../shared/ui/DataTable.jsx';
import { formField } from '../../../shared/ui/formFields.js';
import { staffStatusLabel } from '../staffStatusLabels.js';

export function AccountManagement({
  accountId,
  canManage,
  canManageAdminStatus,
  rows,
  reload,
  run,
  roles,
  busy,
}) {
  const [dialog, setDialog] = useState(null);
  const [createdDay, setCreatedDay] = useState('');
  const people = rows.filter(
    row =>
      (!roles || row.kind !== 'Learner') &&
      (!createdDay ||
        (row.createdAt &&
          new Date(Date.parse(row.createdAt) + 7 * 3600000)
            .toISOString()
            .slice(0, 10) === createdDay))
  );
  const kinds = ['Learner', 'Teacher', 'Admin'].map(value => ({
    value,
    title: staffStatusLabel(value),
  }));
  const accountStates = [
    { value: 'Active', title: 'Hoạt động' },
    { value: 'Locked', title: 'Khóa đăng nhập' },
    { value: 'Disabled', title: 'Vô hiệu hóa' },
    { value: 'PendingActivation', title: 'Chờ kích hoạt' },
  ];
  const accountState = row =>
    row.isSuspended
      ? 'Disabled'
      : row.activationState !== 'Active'
        ? row.activationState
        : row.isLocked
          ? 'Locked'
          : 'Active';
  const close = () => {
    if (!busy) setDialog(null);
  };
  const done = async () => {
    setDialog(null);
    await reload();
  };
  const learners = rows
    .filter(
      row =>
        row.kind === 'Learner' &&
        accountState(row) === 'Active' &&
        !row.teacherLinkUnavailable
    )
    .map(row => ({ value: row.id, title: `${row.name} · ${row.email}` }));
  return (
    <Card
      title={roles ? 'Vai trò tài khoản' : 'Tài khoản demo'}
      extra={
        !roles &&
        canManage && (
          <Button
            primary
            disabled={busy}
            onClick={() => setDialog({ type: 'new' })}
          >
            Tạo tài khoản
          </Button>
        )
      }
    >
      <div className="v6-toolbar">
        <label>
          Ngày tạo (UTC+7)
          <input
            type="date"
            value={createdDay}
            onChange={event => setCreatedDay(event.target.value)}
          />
        </label>
      </div>
      <DataTable
        rows={people}
        search={row => `${row.name} ${row.email}`}
        filterKey={row => row.kind}
        filterTitle="Vai trò"
        filterOptions={kinds}
        filters={[
          {
            id: 'state',
            title: 'Trạng thái tài khoản',
            key: accountState,
            items: accountStates,
          },
        ]}
        columns={[
          [
            'Người dùng',
            row => (
              <div className="academic-user-cell">
                <b>{row.name}</b>
                <small>{row.email}</small>
              </div>
            ),
          ],
          ['Vai trò', row => staffStatusLabel(row.kind)],
          [
            'Ngày tạo',
            row =>
              row.createdAt
                ? dateTimeFormatter.format(new Date(row.createdAt))
                : '—',
          ],
          [
            'Trạng thái',
            row => (
              <span className={'v6-status v6-' + accountState(row)}>
                {
                  accountStates.find(
                    option => option.value === accountState(row)
                  )?.title
                }
              </span>
            ),
          ],
          ...(roles
            ? [
                [
                  'Quyền soạn khóa',
                  row =>
                    row.kind === 'Teacher'
                      ? row.canCreateCourses
                        ? 'Đã cấp'
                        : 'Chưa cấp'
                      : '—',
                ],
              ]
            : []),
          [
            'Thao tác',
            row =>
              canManage &&
              (roles ? (
                row.kind === 'Teacher' && (
                  <Button
                    disabled={
                      busy ||
                      row.isSuspended ||
                      row.activationState !== 'Active'
                    }
                    onClick={() =>
                      run(
                        '/admin/demo/users/' + row.id + '/role',
                        {
                          revision: row.revision,
                          canCreateCourses: !row.canCreateCourses,
                        },
                        reload,
                        (row.canCreateCourses ? 'Đã thu' : 'Đã cấp') +
                          ' quyền soạn khóa. Giáo viên cần đăng nhập lại.'
                      )
                    }
                  >
                    {row.canCreateCourses
                      ? 'Thu quyền soạn khóa'
                      : 'Cấp quyền soạn khóa'}
                  </Button>
                )
              ) : (
                <div className="v6-actions">
                  {row.id !== accountId &&
                    (row.kind !== 'Admin' || canManageAdminStatus) && (
                      <Button
                        disabled={busy}
                        danger={!row.isSuspended}
                        onClick={() =>
                          setDialog({
                            type: 'suspension',
                            row,
                            title: row.isSuspended
                              ? 'Kích hoạt lại tài khoản'
                              : 'Vô hiệu hóa tài khoản',
                          })
                        }
                      >
                        {row.isSuspended ? 'Kích hoạt lại' : 'Vô hiệu hóa'}
                      </Button>
                    )}
                  {row.id !== accountId &&
                    !row.isSuspended &&
                    (row.isLocked || row.accessFailedCount > 0) && (
                      <Button
                        disabled={busy}
                        onClick={() =>
                          setDialog({
                            type: 'unlock',
                            row,
                            title: row.isLocked
                              ? 'Mở khóa đăng nhập'
                              : 'Đặt lại số lần đăng nhập lỗi',
                          })
                        }
                      >
                        {row.isLocked
                          ? 'Mở khóa đăng nhập'
                          : 'Đặt lại số lần đăng nhập lỗi'}
                      </Button>
                    )}
                  {row.kind === 'Teacher' &&
                    accountState(row) === 'PendingActivation' && (
                      <Button
                        disabled={busy}
                        onClick={() =>
                          setDialog({
                            type: 'teacher-activation',
                            row,
                            title: 'Cấp lại yêu cầu kích hoạt',
                            requestId: crypto.randomUUID(),
                          })
                        }
                      >
                        Cấp lại kích hoạt
                      </Button>
                    )}
                </div>
              )),
          ],
        ]}
      />
      {dialog?.type === 'new' && (
        <Modal
          title="Tạo tài khoản demo"
          close={close}
        >
          <Form
            busy={busy}
            onCancel={close}
            submit="Tạo tài khoản"
            fields={values => [
              formField('Vai trò', 'kind', 'select', kinds, true),
              {
                ...formField('Tên hiển thị', 'name', 'text', null, true),
                maxLength: 40,
              },
              {
                ...formField(
                  'Email @estudy.test',
                  'email',
                  'email',
                  null,
                  true
                ),
                maxLength: 254,
              },
              ...(values.kind === 'Teacher'
                ? [
                    formField(
                      'Học viên liên kết',
                      'linkedLearnerId',
                      'select',
                      learners,
                      true
                    ),
                  ]
                : []),
              {
                ...formField('Mật khẩu', 'password', 'password', null, true),
                maxLength: 128,
              },
              {
                ...formField(
                  'Xác nhận mật khẩu',
                  'confirmPassword',
                  'password',
                  null,
                  true
                ),
                maxLength: 128,
              },
            ]}
            onSave={values =>
              run(
                '/admin/demo/users',
                {
                  ...values,
                  expectedAccountId: accountId,
                  linkedLearnerId:
                    values.kind === 'Teacher' ? values.linkedLearnerId : null,
                },
                done,
                'Đã tạo tài khoản demo.'
              )
            }
          />
        </Modal>
      )}
      {dialog?.row && (
        <Modal
          title={dialog.title}
          close={close}
        >
          <p>
            {dialog.row.name} · {dialog.row.email}
          </p>
          <Form
            busy={busy}
            onCancel={close}
            submit="Xác nhận"
            fields={[
              {
                ...formField('Lý do', 'reason', 'textarea', null, true),
                maxLength: 1000,
              },
            ]}
            onSave={values =>
              run(
                `/admin/demo/users/${dialog.row.id}/${dialog.type}`,
                {
                  expectedAccountId: accountId,
                  revision: dialog.row.revision,
                  reason: values.reason,
                  ...(dialog.type === 'suspension'
                    ? { suspend: !dialog.row.isSuspended }
                    : {}),
                  ...(dialog.type === 'teacher-activation'
                    ? {
                        requestId: dialog.requestId,
                        expectedRevision: dialog.row.revision,
                      }
                    : {}),
                },
                done
              )
            }
          />
        </Modal>
      )}
    </Card>
  );
}
