import { useEffect, useId, useRef, useState } from 'react';
import { requestApi } from '../../shared/api/useRemote.js';

export function LearnerAvatar({ data, refresh }) {
  const [busy, setBusy] = useState(false);
  const [file, setFile] = useState(null);
  const [preview, setPreview] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const input = useRef(null);
  const hintId = useId();
  const path = '/demo/profile/avatar';
  const initials = data.name
    .trim()
    .split(/\s+/)
    .slice(-2)
    .map(part => part[0])
    .join('')
    .toLocaleUpperCase('vi-VN');
  const image =
    preview ||
    (data.avatarRevision ? '/api/v1' + path + '?v=' + data.avatarRevision : '');

  useEffect(() => {
    if (!file) {
      setPreview('');
      return;
    }
    const url = URL.createObjectURL(file);
    setPreview(url);
    return () => URL.revokeObjectURL(url);
  }, [file]);

  function selectPhoto(event) {
    const selected = event.target.files?.[0] || null;
    setMessage('');
    if (selected && selected.size > 2 * 1024 * 1024) {
      event.target.value = '';
      setFile(null);
      setError('Ảnh đại diện phải từ 2 MB trở xuống.');
      return;
    }
    setFile(selected);
    setError('');
  }

  function clearPhoto() {
    if (input.current) input.current.value = '';
    setFile(null);
  }

  async function change(event) {
    event.preventDefault();
    if (busy) return;
    const removing = event.nativeEvent.submitter?.value === 'remove';
    if (!removing && !file) return;
    setBusy(true);
    setMessage('');
    setError('');
    const command = {
      expectedAccountId: data.id,
      expectedRevision: data.avatarRevision,
    };
    try {
      if (!removing) {
        const { token } = await requestApi('/auth/csrf');
        const query = new URLSearchParams({ expectedAccountId: data.id });
        if (data.avatarRevision)
          query.set('expectedRevision', data.avatarRevision);
        const response = await fetch('/api/v1' + path + '?' + query, {
          method: 'POST',
          credentials: 'same-origin',
          headers: { 'Content-Type': file.type, 'X-CSRF-TOKEN': token },
          body: file,
        });
        if (!response.ok) {
          const problem = await response.json().catch(() => ({}));
          throw new Error(problem.title || 'Không lưu được ảnh đại diện.');
        }
      } else await requestApi(path + '/remove', command, data.id);
      clearPhoto();
      await refresh();
      setMessage(removing ? 'Đã gỡ ảnh đại diện.' : 'Đã lưu ảnh đại diện.');
    } catch (failure) {
      setError(failure.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form
      className="settings-avatar-form"
      onSubmit={change}
      aria-label="Quản lý ảnh đại diện"
    >
      <div className="settings-avatar">
        {image ? (
          <img
            className="academic-avatar-preview"
            src={image}
            alt={preview ? 'Ảnh đã chọn' : 'Ảnh đại diện hiện tại'}
          />
        ) : (
          <span aria-hidden="true">{initials}</span>
        )}
      </div>
      <div className="settings-avatar-content">
        <b>Ảnh đại diện</b>
        <small id={hintId}>JPG, PNG hoặc WebP tĩnh, tối đa 2 MB.</small>
        <div className="settings-avatar-actions">
          <label
            className="btn study-button settings-file"
            aria-disabled={busy || undefined}
          >
            Chọn ảnh
            <input
              className="study-sr-only"
              ref={input}
              type="file"
              accept="image/jpeg,image/png,image/webp"
              disabled={busy}
              aria-label="Ảnh đại diện"
              aria-describedby={hintId}
              onChange={selectPhoto}
            />
          </label>
          {file && (
            <button
              className="btn study-button study-primary"
              type="submit"
              value="upload"
              disabled={busy}
            >
              {busy ? 'Đang tải ảnh…' : 'Tải ảnh lên'}
            </button>
          )}
          {file && (
            <button
              className="btn study-button"
              type="button"
              disabled={busy}
              onClick={() => {
                clearPhoto();
                setError('');
              }}
            >
              Bỏ chọn
            </button>
          )}
          {data.avatarRevision && !file && (
            <button
              className="btn study-button"
              type="submit"
              value="remove"
              disabled={busy}
            >
              {busy ? 'Đang gỡ ảnh…' : 'Gỡ ảnh'}
            </button>
          )}
        </div>
        {file && <small role="status">{file.name}</small>}
        {message && (
          <p
            className="settings-avatar-message"
            role="status"
          >
            {message}
          </p>
        )}
        {error && (
          <p
            className="study-error"
            role="alert"
          >
            {error}
          </p>
        )}
      </div>
    </form>
  );
}
