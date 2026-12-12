import { useState } from 'react';
import { requestApi } from '../../shared/api/useRemote.js';
import { ACCENTS, GOALS, LEVELS, MINUTES } from './preferences.js';
import { StudyHero } from '../self-study/StudyUI.jsx';
import { LearnerAvatar } from './LearnerAvatar.jsx';
import { TeacherApplicationForm } from './TeacherApplicationForm.jsx';

export function LearnerProfile({ data, refresh, notify, setDark }) {
  const [values, setValues] = useState(() => ({ ...data.preferences }));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const joined = data.joinedAt
    ? new Date(data.joinedAt).toLocaleDateString('vi-VN', {
        dateStyle: 'medium',
        timeZone: 'Asia/Ho_Chi_Minh',
      })
    : null;

  function change(key, value) {
    setValues(current => ({
      ...current,
      [key]: value,
      ...(key === 'level' &&
      LEVELS.indexOf(value) > LEVELS.indexOf(current.targetLevel)
        ? { targetLevel: value }
        : {}),
    }));
  }
  async function save(e) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    setError('');
    try {
      await requestApi('/demo/profile', values, data.id);
      const updated = await refresh();
      setValues({ ...updated.preferences });
      notify('Đã cập nhật hồ sơ');
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="study-workspace learner-settings">
      <StudyHero
        kind="Settings"
        title="Cài đặt & hồ sơ"
        sub="Quản lý thông tin cá nhân và tùy chọn học tập."
      />
      <div className="settings-layout">
        <section
          className="study-card settings-card"
          aria-labelledby="settings-profile"
        >
          <h2 id="settings-profile">Hồ sơ học viên</h2>
          <LearnerAvatar
            data={data}
            refresh={refresh}
          />
          <form
            id="learner-profile"
            className="settings-profile-form"
            onSubmit={save}
          >
            <div className="settings-fields">
              <label>
                Tên hiển thị
                <input
                  required
                  minLength={2}
                  maxLength={40}
                  autoComplete="nickname"
                  disabled={busy}
                  value={values.name}
                  onChange={event => change('name', event.target.value)}
                />
              </label>
              <label>
                Email
                <input
                  type="email"
                  value={data.email}
                  readOnly
                />
              </label>
            </div>
            <dl className="settings-facts">
              <div>
                <dt>Trạng thái tài khoản</dt>
                <dd>
                  <span className="settings-account-status">
                    {data.accountStatus}
                  </span>
                </dd>
              </div>
              {joined && (
                <div>
                  <dt>Ngày tham gia</dt>
                  <dd>
                    <time dateTime={data.joinedAt}>{joined}</time>
                  </dd>
                </div>
              )}
            </dl>
            {error && (
              <p
                className="study-error"
                role="alert"
              >
                {error}{' '}
                <button
                  type="button"
                  className="btn study-button"
                  disabled={busy}
                  onClick={async () => {
                    try {
                      const current = await refresh();
                      setValues({ ...current.preferences });
                      setError('');
                    } catch (failure) {
                      setError(failure.message);
                    }
                  }}
                >
                  Tải hồ sơ mới nhất
                </button>
              </p>
            )}
            <button
              className="btn study-button study-primary"
              type="submit"
              disabled={busy}
            >
              {busy ? 'Đang lưu…' : 'Lưu hồ sơ'}
            </button>
          </form>
        </section>
        <div className="settings-side">
          <section
            className="study-card settings-card"
            aria-labelledby="settings-learning"
          >
            <h2 id="settings-learning">Tùy chọn học tập</h2>
            <div className="settings-fields settings-preferences">
              <label>
                Trình độ hiện tại
                <select
                  form="learner-profile"
                  disabled={busy}
                  value={values.level}
                  onChange={e => change('level', e.target.value)}
                >
                  {LEVELS.map(level => (
                    <option key={level}>{level}</option>
                  ))}
                </select>
              </label>
              <label>
                Trình độ mục tiêu
                <select
                  form="learner-profile"
                  disabled={busy}
                  value={values.targetLevel}
                  onChange={e => change('targetLevel', e.target.value)}
                >
                  {LEVELS.slice(LEVELS.indexOf(values.level)).map(level => (
                    <option key={level}>{level}</option>
                  ))}
                </select>
              </label>
              <label>
                Mục đích học
                <select
                  form="learner-profile"
                  disabled={busy}
                  value={values.goal}
                  onChange={e => change('goal', e.target.value)}
                >
                  {GOALS.map(goal => (
                    <option key={goal}>{goal}</option>
                  ))}
                </select>
              </label>
              <label>
                Giọng đọc mặc định
                <select
                  form="learner-profile"
                  disabled={busy}
                  value={values.accent}
                  onChange={e => change('accent', e.target.value)}
                >
                  {ACCENTS.map(accent => (
                    <option key={accent}>{accent}</option>
                  ))}
                </select>
              </label>
              <label>
                Thời lượng mỗi ngày
                <select
                  form="learner-profile"
                  disabled={busy}
                  value={values.minutes}
                  onChange={e => change('minutes', Number(e.target.value))}
                >
                  {MINUTES.map(minutes => (
                    <option
                      key={minutes}
                      value={minutes}
                    >
                      {minutes} phút
                    </option>
                  ))}
                </select>
              </label>
            </div>
            <label className="settings-theme settings-privacy">
              <span>Cho phép chia sẻ hoạt động</span>
              <input
                form="learner-profile"
                type="checkbox"
                role="switch"
                disabled={busy}
                checked={values.privacy}
                onChange={e => change('privacy', e.target.checked)}
              />
              <span
                className="settings-toggle"
                aria-hidden="true"
              />
            </label>
            <a
              className="btn study-button settings-setup"
              href="#/chao-mung"
            >
              Thiết lập lại hành trình học
            </a>
          </section>
          <section
            className="study-card settings-card"
            aria-labelledby="settings-appearance"
          >
            <h2 id="settings-appearance">Giao diện</h2>
            <label className="settings-theme">
              <span>Giao diện tối</span>
              <input
                type="checkbox"
                role="switch"
                checked={data.dark}
                onChange={event => setDark(event.target.checked)}
              />
              <span
                className="settings-toggle"
                aria-hidden="true"
              />
            </label>
          </section>
        </div>
      </div>
      <div className="settings-teacher">
        <TeacherApplicationForm data={data} />
      </div>
    </div>
  );
}
