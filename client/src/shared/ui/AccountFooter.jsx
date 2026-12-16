import { Button } from './Button.jsx';

export function AccountFooter({ user, role, logout, children }) {
  return (
    <div className="v6-account">
      <div className="v6-account-person">
        <span
          className="v6-account-avatar"
          aria-hidden="true"
        >
          {user.name
            ?.trim()
            .split(/\s+/)
            .slice(-2)
            .map(x => x[0])
            .join('')
            .toUpperCase() || 'ES'}
        </span>
        <div>
          <b title={user.name}>{user.name}</b>
          <small>{role}</small>
        </div>
      </div>
      {children && (
        <details className="v6-account-extra">
          <summary aria-label="Thao tác tài khoản">
            Tùy chọn tài khoản <span>⋯</span>
          </summary>
          <div>{children}</div>
        </details>
      )}
      <Button onClick={logout}>↪ Đăng xuất</Button>
    </div>
  );
}
