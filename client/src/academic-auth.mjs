export function passwordError(password) {
  if (
    password.length < 8 ||
    password.length > 128 ||
    !/[A-Z]/.test(password) ||
    !/[a-z]/.test(password) ||
    !/[0-9]/.test(password) ||
    !/[^a-zA-Z0-9]/.test(password)
  ) {
    return 'Mật khẩu phải dài 8–128 ký tự, có chữ hoa, chữ thường, chữ số và ký tự đặc biệt.';
  }
  return '';
}

export function registrationErrors({ name, email, password, confirmation }) {
  const errors = {};
  const displayName = name.trim();
  const address = email.trim();
  if (
    displayName.length < 2 ||
    displayName.length > 40 ||
    /\p{Cc}/u.test(displayName)
  ) {
    errors.name =
      'Tên hiển thị phải có từ 2 đến 40 ký tự và không chứa ký tự điều khiển.';
  }
  const emailFormat =
    /^[^\s@]+@(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$/i;
  if (address.length > 254 || !emailFormat.test(address)) {
    errors.email = 'Nhập địa chỉ email hợp lệ.';
  }
  const invalidPassword = passwordError(password);
  if (invalidPassword) errors.password = invalidPassword;
  if (!confirmation || confirmation !== password)
    errors.confirmation = 'Mật khẩu xác nhận chưa khớp.';
  return errors;
}
