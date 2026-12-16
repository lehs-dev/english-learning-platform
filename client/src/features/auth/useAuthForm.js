import { useState } from 'react';
import { requestApi } from '../../shared/api/useRemote.js';
import { passwordError, registrationErrors } from './validation.js';

function validationErrors(mode, values) {
  if (mode === 'register') return registrationErrors(values);
  const { email, password, confirmation } = values;
  const errors = {};
  if (mode === 'forgot') {
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim()))
      errors.email = 'Nhập địa chỉ email hợp lệ.';
  } else if (mode === 'reset') {
    const invalidPassword = passwordError(password);
    if (invalidPassword) errors.password = invalidPassword;
    if (!confirmation || confirmation !== password)
      errors.confirmation = 'Mật khẩu xác nhận chưa khớp.';
  } else {
    if (!email.trim()) errors.email = 'Nhập email hoặc tên đăng nhập.';
    if (!password) errors.password = 'Nhập mật khẩu.';
  }
  return errors;
}

export function useAuthForm({
  mode,
  setMode,
  submit,
  resetLink,
  onPasswordReset,
}) {
  const [values, setValues] = useState({
    name: '',
    email: '',
    password: '',
    confirmation: '',
  });
  const [touched, setTouched] = useState({});
  const [serverFields, setServerFields] = useState({});
  const [rememberMe, setRememberMe] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const register = mode === 'register';
  const forgot = mode === 'forgot';
  const reset = mode === 'reset';
  const userId = resetLink?.get('userId') ?? '';
  const token = resetLink?.get('token') ?? '';
  const validReset =
    /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(userId) &&
    token.length > 0 &&
    token.length <= 4096;
  const errors = validationErrors(mode, values);

  async function enter(event) {
    event.preventDefault();
    if (busy || (reset && !validReset)) return;
    setTouched({ name: true, email: true, password: true, confirmation: true });
    setServerFields({});
    const [invalidField] = Object.keys(errors);
    if (invalidField) {
      event.currentTarget.elements[invalidField]?.focus();
      return;
    }
    setBusy(true);
    setError('');
    setNotice('');
    const { name, email, password, confirmation } = values;
    try {
      if (register) {
        await requestApi('/auth/demo-register', {
          name,
          email,
          password,
          confirmPassword: confirmation,
        });
        switchMode('login');
        setNotice(
          'Yêu cầu đăng ký đã được tiếp nhận. Nếu bạn đã có tài khoản, hãy đăng nhập hoặc khôi phục mật khẩu.'
        );
      } else if (forgot) {
        await requestApi('/auth/forgot-password', { email: email.trim() });
        setNotice(
          'Nếu email đủ điều kiện, liên kết sẽ có trong hộp thư demo Mailpit.'
        );
      } else if (reset) {
        await requestApi('/auth/reset-password', {
          userId,
          token,
          newPassword: password,
          confirmPassword: confirmation,
        });
        await onPasswordReset();
        switchMode('login');
        setNotice('Đã đổi mật khẩu. Hãy đăng nhập bằng mật khẩu mới.');
      } else await submit(email, password, rememberMe);
    } catch (error) {
      const field = {
        'academic.invalid_display_name': 'name',
        'academic.invalid_email': 'email',
        'academic.invalid_password': 'password',
        'academic.password_mismatch': 'confirmation',
      }[error.code];
      if (register && field) setServerFields({ [field]: error.message });
      else if (reset && error.code === 'identity.invalid_reset')
        setError(
          'Liên kết đã hết hạn, đã dùng hoặc không hợp lệ. Hãy yêu cầu liên kết mới.'
        );
      else if (error.status === 401)
        setError(
          'Thông tin đăng nhập chưa đúng hoặc tài khoản chưa thể đăng nhập.'
        );
      else if (error.status === 429)
        setError('Bạn đã gửi quá nhiều yêu cầu. Hãy đợi một phút rồi thử lại.');
      else
        setError(
          'Không thể xử lý yêu cầu. Hãy tải lại trang hoặc thử lại sau.'
        );
    } finally {
      setBusy(false);
    }
  }

  function switchMode(next) {
    setMode(next);
    setTouched({});
    setServerFields({});
    setError('');
    setNotice('');
    setValues(previous => ({ ...previous, password: '', confirmation: '' }));
  }

  function field(name) {
    return {
      name,
      value: values[name],
      busy,
      message: touched[name] && (errors[name] || serverFields[name]),
      onBlur: () => setTouched(previous => ({ ...previous, [name]: true })),
      onChange: event => {
        const value = event.target.value;
        setValues(previous => ({ ...previous, [name]: value }));
        setServerFields({});
        setError('');
      },
    };
  }

  return {
    field,
    enter,
    switchMode,
    busy,
    notice,
    error,
    validReset,
    rememberMe,
    setRememberMe,
  };
}
