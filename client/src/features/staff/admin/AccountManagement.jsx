import { useState } from 'react';
import { dateTimeFormatter } from '../../../shared/formatting/dateTime.js';
import { Button } from '../../../shared/ui/Button.jsx';
import { Card } from '../../../shared/ui/Card.jsx';
import { Form } from '../../../shared/ui/Form.jsx';
import { Modal } from '../../../shared/ui/Modal.jsx';
import { DataTable } from '../../../shared/ui/DataTable.jsx';
import { formField } from '../../../shared/ui/formFields.js';
import { staffStatusLabel } from '../staffStatusLabels.js';
import {
  accountState,
  filterAccounts,
  linkedLearners,
} from './accountFilters.js';

const kinds = ['Learner', 'Teacher', 'Admin'].map(value => ({
  value,
  title: staffStatusLabel(value),
}));
const stateLabels = {
  Active: 'Hoạt động',
  Locked: 'Khóa đăng nhập',
  Disabled: 'Vô hiệu hóa',
  PendingActivation: 'Chờ kích hoạt',
};
const accountStates = Object.entries(stateLabels).map(([value, title]) => ({
  value,
  title,
}));

function AccountStatus({ row }) {
  const state = accountState(row);
  return <span className={'v6-status v6-' + state}>{stateLabels[state]}</span>;
}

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
  const people = filterAccounts(rows, roles, createdDay);
  const close = () => {
    if (!busy) setDialog(null);
  };
  const done = async () => {
    setDialog(null);
    await reload();
  };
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
          ['Trạng thái', row => <AccountStatus row={row} />],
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
      {dialog && (
        <AccountDialog
          dialog={dialog}
          rows={rows}
          busy={busy}
          run={run}
          accountId={accountId}
          close={close}
          done={done}
        />
      )}
    </Card>
  );
}

function AccountDialog({ dialog, rows, busy, run, accountId, close, done }) {
  const creating = dialog.type === 'new';
  return (
    <Modal
      title={creating ? 'Tạo tài khoản demo' : dialog.title}
      close={close}
    >
      {creating ? (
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
              ...formField('Email @estudy.test', 'email', 'email', null, true),
              maxLength: 254,
            },
            ...(values.kind === 'Teacher'
              ? [
                  formField(
                    'Học viên liên kết',
                    'linkedLearnerId',
                    'select',
                    linkedLearners(rows),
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
      ) : (
        <>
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
        </>
      )}
    </Modal>
  );
}
