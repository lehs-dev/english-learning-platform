import { useRef, useState } from 'react';
import { requestApi, useRemote } from '../../shared/api/useRemote.js';
import { passwordError } from '../auth/validation.js';
import { dateTimeFormatter } from '../../shared/formatting/dateTime.js';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import { LearnerPanel } from './LearnerPanel.jsx';

export function TeacherApplicationForm({ data }) {
  const current = useRemote('/teacher-applications/me', data.id);
  const partnership = useRemote(
    current.value?.application?.status === 'Approved'
      ? '/teacher/partnership'
      : null,
    data.id
  );
  const [editing, setEditing] = useState(false);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const application = current.value?.application;
  const status = {
    Pending: 'Chờ xét duyệt',
    Approved: 'Đã duyệt',
    Rejected: 'Từ chối',
  };
  async function submit(event) {
    event.preventDefault();
    if (busy) return;
    const form = Object.fromEntries(new FormData(event.currentTarget));
    setBusy(true);
    setError('');
    try {
      await requestApi('/teacher-applications/me', {
        ...form,
        expectedAccountId: data.id,
        requestId: crypto.randomUUID(),
        previousApplicationId: application?.id || null,
        previousRevision: application?.revision || null,
      });
      await current.reload();
      setEditing(false);
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <LearnerPanel title="Ứng tuyển giảng viên">
      <LoadState remote={current} />
      {application && (
        <p>
          {status[application.status]}
          {application.decisionReason && ' · ' + application.decisionReason}
        </p>
      )}
      {application?.status === 'Approved' && (
        <>
          <LoadState remote={partnership} />
          {partnership.value && (
            <TeacherActivation
              partnership={partnership}
              accountId={data.id}
            />
          )}
        </>
      )}
      {current.value &&
        (!application || application.status === 'Rejected') &&
        (editing ? (
          <form
            className="academic-form"
            onSubmit={submit}
          >
            <p>
              Giới thiệu, bằng cấp và kinh nghiệm xuất hiện trong danh bạ khi
              giảng viên có khóa công khai.
            </p>
            <label>
              Họ tên
              <input
                name="fullName"
                required
                maxLength={160}
                defaultValue={application?.fullName || data.name}
              />
            </label>
            {[
              ['bio', 'Giới thiệu'],
              ['teachingExperience', 'Kinh nghiệm giảng dạy'],
              ['motivation', 'Lý do ứng tuyển'],
              ['qualificationSummary', 'Bằng cấp hoặc chứng chỉ'],
            ].map(([field, label]) => (
              <label key={field}>
                {label}
                <textarea
                  name={field}
                  required
                  maxLength={2000}
                  defaultValue={application?.[field]}
                />
              </label>
            ))}
            {error && (
              <p
                className="academic-error"
                role="alert"
              >
                {error}
              </p>
            )}
            <button
              className="btn dark"
              type="submit"
              disabled={busy}
            >
              Gửi hồ sơ
            </button>
            <button
              className="btn"
              type="button"
              onClick={() => setEditing(false)}
            >
              Hủy
            </button>
          </form>
        ) : (
          <button
            className="btn"
            onClick={() => setEditing(true)}
          >
            {application ? 'Gửi lại hồ sơ' : 'Tạo hồ sơ ứng tuyển'}
          </button>
        ))}
    </LearnerPanel>
  );
}

function TeacherActivation({ partnership, accountId }) {
  const { teacher, grant } = partnership.value;
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const requestId = useRef(null);

  async function activate(event) {
    event.preventDefault();
    if (busy) return;
    const input = Object.fromEntries(new FormData(event.currentTarget));
    const invalidPassword = passwordError(input.newPassword);
    if (invalidPassword || input.newPassword !== input.confirmPassword) {
      setError(invalidPassword || 'Mật khẩu xác nhận chưa khớp.');
      return;
    }
    setBusy(true);
    setError('');
    requestId.current ??= crypto.randomUUID();
    try {
      await requestApi(
        '/teacher/activate',
        {
          ...input,
          expectedAccountId: accountId,
          grantId: grant.grantId,
          requestId: requestId.current,
        },
        accountId
      );
      await partnership.reload();
    } catch (error) {
      setError(
        error.code === 'identity.reauthentication_failed'
          ? 'Mật khẩu học viên chưa đúng.'
          : error.status === 429
            ? 'Bạn đã thử quá nhiều lần. Hãy đợi một phút rồi thử lại.'
            : 'Không thể kích hoạt tài khoản giảng viên. Hãy kiểm tra thông tin hoặc tải lại trang.'
      );
    } finally {
      setBusy(false);
    }
  }

  if (!teacher)
    return <p>Hồ sơ đã duyệt và đang chờ quản trị viên cấp tài khoản.</p>;
  if (teacher.activationState === 'Active')
    return (
      <p>
        Tài khoản giảng viên đã kích hoạt. Đăng nhập ở cổng Teacher với tên{' '}
        <strong>{teacher.username}</strong>.
      </p>
    );
  if (!grant)
    return (
      <p>Yêu cầu kích hoạt đã hết hạn hoặc tạm dừng. Liên hệ quản trị viên.</p>
    );
  return (
    <form
      className="academic-form"
      onSubmit={activate}
    >
      {partnership.value.notices?.[0]?.kind === 'Reissued' && (
        <p role="status">Quản trị viên đã cấp lại yêu cầu kích hoạt.</p>
      )}
      <p>
        Tên đăng nhập giảng viên <strong>{teacher.username}</strong> · Hạn kích
        hoạt{' '}
        <time dateTime={grant.expiresAt}>
          {dateTimeFormatter.format(new Date(grant.expiresAt))}
        </time>
      </p>
      <label>
        Mật khẩu học viên hiện tại
        <input
          name="learnerPassword"
          type="password"
          autoComplete="current-password"
          minLength={8}
          maxLength={128}
          required
        />
      </label>
      <label>
        Mật khẩu mới cho giảng viên
        <input
          name="newPassword"
          type="password"
          autoComplete="new-password"
          minLength={8}
          maxLength={128}
          required
        />
      </label>
      <label>
        Xác nhận mật khẩu mới
        <input
          name="confirmPassword"
          type="password"
          autoComplete="new-password"
          minLength={8}
          maxLength={128}
          required
        />
      </label>
      {error && (
        <p
          className="academic-error"
          role="alert"
        >
          {error}
        </p>
      )}
      <button
        className="btn dark"
        type="submit"
        disabled={busy}
      >
        {busy ? 'Đang kích hoạt…' : 'Kích hoạt tài khoản giảng viên'}
      </button>
    </form>
  );
}
