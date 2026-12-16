import { useCallback, useEffect, useRef, useState } from 'react';
import { requestApi } from '../../shared/api/useRemote.js';
import { go } from '../../shared/navigation/useHashRoute.js';

export function useSession({ adminPage, page, resetLink, notify }) {
  const [auth, setAuth] = useState(resetLink ? 'reset' : '');
  const [account, setAccount] = useState(null);
  const [booting, setBooting] = useState(true);
  const [error, setError] = useState('');
  const logoutPending = useRef(false);
  const active =
    account && adminPage === (account.kind === 'Admin') ? account : null;

  const loadAccount = useCallback(async () => {
    try {
      setAccount((await requestApi('/auth/demo-account')) || null);
      setError('');
    } catch (error) {
      setAccount(null);
      setError(error.status === 401 ? '' : error.message);
    } finally {
      setBooting(false);
    }
  }, []);

  useEffect(() => {
    loadAccount();
  }, [loadAccount]);

  async function login(email, password, rememberMe) {
    await requestApi('/auth/demo-login', {
      email,
      password,
      rememberMe,
      portal: adminPage ? 'admin' : 'web',
    });
    await enterWorkspace();
  }

  async function enterWorkspace() {
    const user = await requestApi('/auth/demo-account');
    if (!user)
      throw new Error(
        'Không mở được phiên đăng nhập. Hãy kiểm tra cookie của trình duyệt và thử lại.'
      );
    setAccount(user);
    setError('');
    setAuth('');
    if (user.kind === 'Admin') go('/overview');
    else if (user.kind === 'Teacher') go('/teacher/overview');
    else if (page !== 'khoa-hoc') go('/');
  }

  async function logout() {
    if (logoutPending.current) return;
    logoutPending.current = true;
    try {
      await requestApi('/auth/logout', {});
    } catch (error) {
      if (error.status !== 401) {
        notify(error.message);
        return;
      }
    } finally {
      logoutPending.current = false;
    }
    setAccount(null);
    setAuth('');
    go(adminPage ? '/' : '/landing');
  }

  function rename(name) {
    setAccount(previous => ({ ...previous, name }));
  }

  return {
    active,
    booting,
    error,
    auth,
    setAuth,
    login,
    logout,
    rename,
    loadAccount,
  };
}
