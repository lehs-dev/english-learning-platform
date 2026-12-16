import { AudioButton } from '../self-study/StudyControls.jsx';
import React, { useState } from 'react';
import { Brand } from '../../shared/ui/Brand.jsx';
import {
  LEVELS,
  MINUTES,
  GOALS,
  ACCENTS,
  CERTIFICATES,
  initialSetup,
  stepValid,
  completionPatch,
} from '../learner/preferences.js';
const labels = [
  'Trình độ',
  'Mục tiêu',
  'Giọng tiếng Anh',
  'Mỗi ngày',
  'Quyền riêng tư',
  'Sẵn sàng',
];
const icons = ['◎', '⚑', '♫', '◷', '♢', '✦'];
const copy = [
  [
    'Trình độ của bạn',
    'Chọn mức phù hợp nhất với khả năng hiện tại. Đây là tự đánh giá, không phải kết quả chứng chỉ.',
  ],
  [
    'Bạn muốn đạt tới đâu?',
    'Một mục tiêu rõ ràng giúp bạn duy trì động lực. Bạn có thể thay đổi sau.',
  ],
  [
    'Bạn muốn học giọng nào?',
    'Áp dụng cho giọng đọc tổng hợp của bài luyện, tra từ và phát âm. Video/audio có sẵn giữ giọng gốc.',
  ],
  [
    'Mỗi ngày bạn học bao lâu?',
    'Chọn thời gian phù hợp với lịch của bạn. Duy trì đều đặn quan trọng hơn học thật nhiều.',
  ],
  [
    'Quyền riêng tư của bạn',
    'Chọn tùy chọn chia sẻ hoạt động cho hồ sơ của bạn.',
  ],
  [
    'Tất cả đã sẵn sàng!',
    'Kiểm tra lại lựa chọn của bạn trước khi vào trang học tập.',
  ],
];
const descriptions = [
  'Người mới – gần như chưa biết gì',
  'Biết một số từ và câu đơn giản',
  'Đã có thể giao tiếp, trò chuyện cơ bản',
  'Khá tự tin, hiểu nội dung phức tạp hơn',
  'Thành thạo, trôi chảy và linh hoạt',
  'Sử dụng tiếng Anh rất thành thạo',
];
function Choice({ selected, onClick, children, disabled = false }) {
  return (
    <button
      type="button"
      className={'ob-choice' + (selected ? ' is-selected' : '')}
      aria-pressed={selected}
      disabled={disabled}
      onClick={onClick}
    >
      <span
        className="ob-radio"
        aria-hidden="true"
      />
      {children}
    </button>
  );
}
export default function OnboardingPage({
  data,
  userId,
  required,
  patch,
  onFinish,
  onLogout,
}) {
  const [v, V] = useState(() => initialSetup(data, userId, !required)),
    [step, S] = useState(() =>
      data.onboardingDraft?.accountId === userId
        ? Math.min(5, Math.max(0, Number(data.onboardingDraft.step) || 0))
        : 0
    ),
    [error, E] = useState(''),
    [busy, B] = useState(false);
  const save = (values, next = step) =>
    patch({ onboardingDraft: { accountId: userId, values, step: next } });
  const change = (key, value) => {
    const next = { ...v, [key]: value };
    if (
      key === 'level' &&
      LEVELS.indexOf(next.targetLevel) < LEVELS.indexOf(value)
    )
      next.targetLevel = value;
    V(next);
    save(next);
    E('');
  };
  const move = next => {
    S(next);
    save(v, next);
    E('');
  };
  const advance = async () => {
    if (busy) return;
    if (!stepValid(step, v)) {
      E('Hãy chọn một tùy chọn hợp lệ để tiếp tục.');
      return;
    }
    if (step < 5) move(step + 1);
    else {
      try {
        B(true);
        await onFinish(completionPatch(userId, v));
      } catch (e) {
        E(e.message);
      } finally {
        B(false);
      }
    }
  };
  return (
    <div className="ob-page">
      <header className="ob-header">
        <Brand />
        <button
          type="button"
          className="ob-link"
          onClick={onLogout}
        >
          Đăng xuất ↗
        </button>
      </header>
      <div className="ob-shell">
        <aside className="ob-aside">
          <div className="ob-illustration">
            <img
              src="/owl-estudy.svg"
              alt=""
            />
            <span className="ob-spark">✦</span>
          </div>
          <span className="ob-kicker">HÀNH TRÌNH CỦA BẠN</span>
          <h1>Chào mừng đến EStudy!</h1>
          <p>
            Xin chào, {data.name}. Chỉ vài lựa chọn để bắt đầu học tiếng Anh
            theo cách của bạn.
          </p>
          <div className="ob-side-steps">
            {labels.map((t, i) => (
              <div
                key={t}
                className={i === step ? 'current' : i < step ? 'done' : ''}
              >
                <span>{i < step ? '✓' : icons[i]}</span>
                {t}
              </div>
            ))}
          </div>
          <div className="ob-note">
            🌱 Thiết lập được lưu vào tài khoản và có thể chỉnh sửa trong hồ sơ.
          </div>
        </aside>
        <main className="ob-main">
          <div className="ob-progress-head">
            <span>Bước {step + 1} / 6</span>
            <b>{labels[step]}</b>
          </div>
          <div
            className="ob-progress"
            aria-label={`Bước ${step + 1} trên 6`}
          >
            {labels.map((t, i) => (
              <span
                key={t}
                className={i <= step ? 'filled' : ''}
              />
            ))}
          </div>
          <nav
            className="ob-stepper"
            aria-label="Các bước thiết lập"
          >
            {labels.map((t, i) => (
              <button
                key={t}
                type="button"
                aria-current={step === i ? 'step' : undefined}
                disabled={i > step}
                onClick={() => move(i)}
              >
                {i < step ? '✓ ' : ''}
                {t}
              </button>
            ))}
          </nav>
          <section className="ob-card">
            <span className="ob-step-icon">{icons[step]}</span>
            <h2>{copy[step][0]}</h2>
            <p className="ob-description">{copy[step][1]}</p>
            {step === 0 && (
              <>
                <h3>Bạn quan tâm đến chứng chỉ nào?</h3>
                <div className="ob-chips">
                  {CERTIFICATES.map(t => (
                    <button
                      key={t}
                      type="button"
                      aria-pressed={v.certificate === t}
                      className={v.certificate === t ? 'selected' : ''}
                      onClick={() => change('certificate', t)}
                    >
                      {t}
                    </button>
                  ))}
                </div>
                <h3>Trình độ hiện tại</h3>
                <div className="ob-options">
                  {LEVELS.map((l, i) => (
                    <Choice
                      key={l}
                      selected={v.level === l}
                      onClick={() => change('level', l)}
                    >
                      <span className="ob-option-text">{descriptions[i]}</span>
                      <span className="ob-level">{l}</span>
                    </Choice>
                  ))}
                </div>
              </>
            )}
            {step === 1 && (
              <>
                <h3>Trình độ mục tiêu</h3>
                <div className="ob-options ob-two">
                  {LEVELS.map((l, i) => (
                    <Choice
                      key={l}
                      disabled={i < LEVELS.indexOf(v.level)}
                      selected={v.targetLevel === l}
                      onClick={() => change('targetLevel', l)}
                    >
                      <span className="ob-option-text">Hoàn thành {l}</span>
                      {l === v.level && <small>Hiện tại</small>}
                    </Choice>
                  ))}
                </div>
                <h3>Mục đích học</h3>
                <div className="ob-chips">
                  {GOALS.map(g => (
                    <button
                      type="button"
                      key={g}
                      aria-pressed={v.goal === g}
                      className={v.goal === g ? 'selected' : ''}
                      onClick={() => change('goal', g)}
                    >
                      {g}
                    </button>
                  ))}
                </div>
              </>
            )}
            {step === 2 && (
              <div className="ob-options">
                {ACCENTS.map((a, i) => (
                  <div
                    className="ob-voice"
                    key={a}
                  >
                    <Choice
                      selected={v.accent === a}
                      onClick={() => change('accent', a)}
                    >
                      <span className="ob-option-text">
                        <b>
                          {i === 0 ? '🇬🇧' : '🇺🇸'} {a}
                        </b>
                        <small>
                          tomato · {i === 0 ? ' /təˈmɑːtəʊ/' : ' /təˈmeɪtoʊ/'}
                        </small>
                      </span>
                    </Choice>
                    <div className="ob-voice-preview">
                      <AudioButton
                        className="ob-listen"
                        text="Tomato. Hello, welcome to EStudy."
                        data={{ accent: a }}
                        aria-label={'Nghe thử ' + a}
                      >
                        🔊 Nghe thử
                      </AudioButton>
                    </div>
                  </div>
                ))}
                <p className="ob-note">
                  EStudy dùng giọng tổng hợp khi thiết bị chưa có giọng đọc
                  tiếng Anh.
                </p>
              </div>
            )}
            {step === 3 && (
              <div className="ob-options ob-two">
                {MINUTES.map(n => (
                  <Choice
                    key={n}
                    selected={v.minutes === n}
                    onClick={() => change('minutes', n)}
                  >
                    <span className="ob-option-text">
                      {n % 60 === 0 ? n / 60 + ' giờ' : n + ' phút'}
                    </span>
                  </Choice>
                ))}
                <div className="ob-note ob-full">
                  ⏱️ Mục tiêu {v.minutes} phút mỗi ngày · {v.minutes * 7} phút
                  mỗi tuần.
                </div>
              </div>
            )}
            {step === 4 && (
              <>
                <div className="ob-note">
                  <b>Dữ liệu trên EStudy Demo</b>
                  <p>
                    Hồ sơ và kết quả được lưu trên máy chủ demo cục bộ. Chỉ dùng
                    dữ liệu giả. Bản demo không dùng dịch vụ AI hoặc giao dịch
                    tiền thật.
                  </p>
                </div>
                <label className="ob-privacy">
                  <span>
                    <b>Cho phép chia sẻ hoạt động</b>
                    <small>
                      EStudy lưu tùy chọn này trong hồ sơ. Bản demo chỉ hiển thị
                      bí danh trên bảng xếp hạng đối với tài khoản mới.
                    </small>
                  </span>
                  <input
                    type="checkbox"
                    checked={v.privacy}
                    onChange={e => change('privacy', e.target.checked)}
                  />
                </label>
              </>
            )}
            {step === 5 && (
              <>
                <div className="ob-ready">
                  <img
                    src="/owl-estudy.svg"
                    alt=""
                  />
                  <b>Hẹn gặp bạn trong không gian học tập!</b>
                </div>
                <div className="ob-summary">
                  {[
                    ['Trình độ', v.level],
                    ['Mục tiêu', v.targetLevel + ' · ' + v.goal],
                    ['Chứng chỉ', v.certificate],
                    ['Giọng đọc', v.accent],
                    ['Thời gian', v.minutes + ' phút/ngày'],
                    ['Chia sẻ', v.privacy ? 'Cho phép chia sẻ' : 'Riêng tư'],
                  ].map(([k, x]) => (
                    <div key={k}>
                      <small>{k}</small>
                      <b>{x}</b>
                    </div>
                  ))}
                </div>
              </>
            )}
            {error && (
              <p
                role="alert"
                className="v6-error"
              >
                {error}
              </p>
            )}
            <footer className="ob-footer">
              <button
                type="button"
                className="ob-back"
                onClick={() => move(step - 1)}
                disabled={!step}
              >
                ← Quay lại
              </button>
              <button
                type="button"
                className="ob-next"
                onClick={advance}
                disabled={busy}
              >
                {step === 5 ? 'Bắt đầu học' : 'Tiếp tục'} →
              </button>
            </footer>
          </section>
        </main>
      </div>
      <p className="ob-footnote">
        EStudy · Thiết lập lần đầu · Demo học tiếng Anh
      </p>
    </div>
  );
}
