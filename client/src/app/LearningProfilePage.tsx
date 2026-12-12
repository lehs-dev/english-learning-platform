import { useEffect, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type { Options } from './types/LearningProfile/Options';
import type { ProfileView } from './types/LearningProfile/ProfileView';

export type { LearningProfile } from './types/LearningProfile/LearningProfile';
export type { ProfileView } from './types/LearningProfile/ProfileView';

const goals = [
  'Giao tiếp hằng ngày',
  'Công việc và sự nghiệp',
  'Du lịch',
  'Thi chứng chỉ IELTS/TOEIC',
  'Học tập và nghiên cứu',
  'Phát triển bản thân',
];
const levels: Record<string, string> = {
  A1: 'Mới bắt đầu',
  A2: 'Sơ cấp',
  B1: 'Trung cấp',
  B2: 'Trung cấp cao',
  C1: 'Nâng cao',
  C2: 'Thành thạo',
};
const steps = [
  'Trình độ',
  'Mục tiêu',
  'Giọng Anh',
  'Thời gian',
  'Quyền riêng tư',
  'Xác nhận',
];

function browserZone(): string {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone ?? '';
  } catch {
    return '';
  }
}

function intlZone(id: string): string | null {
  if (!id) return null;
  try {
    return (
      new Intl.DateTimeFormat('en', { timeZone: id }).resolvedOptions()
        .timeZone ?? null
    );
  } catch {
    return null;
  }
}

// Compare both sides in the same Intl runtime: Chromium may canonicalize
// Asia/Kolkata to Asia/Calcutta (and Asia/Ho_Chi_Minh to Asia/Saigon).
// Do not guess from UTC offset: unrelated regions can share the same offset.
// If the browser cannot resolve a unique supported ID, require a choice.
function supportedZone(id: string, available: string[]): string {
  if (available.includes(id)) return id;
  const normalized = intlZone(id);
  if (!normalized) return '';
  const matches = available.filter(
    candidate => intlZone(candidate) === normalized
  );
  return matches.length === 1 ? matches[0] : '';
}

export function LearningProfilePage({
  view,
  onSaved,
  onUnauthorized,
  onReload,
}: {
  view: ProfileView;
  onSaved: (value: ProfileView) => void;
  onUnauthorized: () => void;
  onReload: () => void;
}) {
  const existing = view.profile;
  const [options, setOptions] = useState<Options | null>(null);
  const [loadError, setLoadError] = useState('');
  const [attempt, setAttempt] = useState(0);
  const [step, setStep] = useState(0);
  const [level, setLevel] = useState(existing?.level ?? '');
  const [goal, setGoal] = useState(existing?.goal ?? '');
  const [custom, setCustom] = useState(
    !!existing && !goals.includes(existing.goal)
  );
  const [accent, setAccent] = useState(existing?.accent ?? '');
  const [minutes, setMinutes] = useState(String(existing?.dailyMinutes ?? 15));
  const [zone, setZone] = useState(() => existing?.timeZoneId ?? browserZone());
  const [mode, setMode] = useState(
    existing?.leaderboardDisplayMode ?? 'ShowName'
  );
  const [alias, setAlias] = useState(existing?.leaderboardDisplayName ?? '');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [conflict, setConflict] = useState(false);
  const [placement, setPlacement] = useState(false);
  useEffect(() => {
    let active = true;
    setLoadError('');
    api<Options>('/profile/options')
      .then(value => {
        if (!active) return;
        setOptions(value);
        setZone(current => supportedZone(current, value.timeZones));
      })
      .catch(e => {
        if (!active) return;
        if (e instanceof ApiError && e.status === 401) onUnauthorized();
        else
          setLoadError(
            e instanceof Error ? e.message : 'Không tải được lựa chọn.'
          );
      });
    return () => {
      active = false;
    };
  }, [attempt, existing, onUnauthorized]);
  const valid = [
    !!level && !!options?.levels.includes(level),
    !!goal.trim() && goal.trim().length <= 500,
    accent === '' || !!options?.accents.includes(accent),
    Number.isInteger(Number(minutes)) &&
      Number(minutes) >= 5 &&
      Number(minutes) <= 180 &&
      !!options?.timeZones.includes(zone),
    ['ShowName', 'Anonymous'].includes(mode) && alias.trim().length <= 40,
  ];
  const save = async () => {
    if (busy || !valid.every(Boolean)) return;
    setBusy(true);
    setError('');
    setConflict(false);
    try {
      const result = await api<ProfileView>('/profile/me', {
        expectedAccountId: view.accountId,
        level,
        goal,
        accent: accent || null,
        dailyMinutes: Number(minutes),
        timeZoneId: zone,
        leaderboardDisplayMode: mode,
        leaderboardDisplayName: alias || null,
        revision: existing?.revision ?? null,
      });
      if (result.accountId !== view.accountId)
        throw new Error('Tài khoản đã thay đổi. Hãy tải lại.');
      onSaved(result);
    } catch (e) {
      if (e instanceof ApiError && e.status === 401) onUnauthorized();
      else {
        setConflict(e instanceof ApiError && e.status === 409);
        setError(e instanceof Error ? e.message : 'Không lưu được hồ sơ.');
      }
    } finally {
      setBusy(false);
    }
  };
  const sections = [
    <fieldset key="level">
      <legend>Trình độ tiếng Anh hiện tại</legend>
      <p className="muted">Tự đánh giá, không phải kết quả chứng nhận.</p>
      {options?.levels.map(l => (
        <label
          key={l}
          className="profile-choice"
        >
          <input
            type="radio"
            name="level"
            checked={level === l}
            onChange={() => setLevel(l)}
          />{' '}
          {l} — {levels[l]}
        </label>
      ))}
      <button
        type="button"
        className="secondary"
        onClick={() => setPlacement(v => !v)}
      >
        Tôi chưa biết trình độ của mình
      </button>
      {placement && (
        <p
          role="status"
          className="notice"
        >
          Bài kiểm tra đầu vào tổng quát đang được chuẩn bị. Hiện tại hãy chọn
          trình độ gần đúng; bạn có thể chỉnh sửa trong Cài đặt sau. Chưa có kết
          quả xếp lớp tự động.
        </p>
      )}
    </fieldset>,
    <fieldset key="goal">
      <legend>Mục tiêu học tiếng Anh</legend>
      {goals.map(g => (
        <label
          className="profile-choice"
          key={g}
        >
          <input
            type="radio"
            name="goal"
            checked={!custom && goal === g}
            onChange={() => {
              setCustom(false);
              setGoal(g);
            }}
          />{' '}
          {g}
        </label>
      ))}
      <label className="profile-choice">
        <input
          type="radio"
          name="goal"
          checked={custom}
          onChange={() => {
            setCustom(true);
            setGoal('');
          }}
        />{' '}
        Mục tiêu khác
      </label>
      {custom && (
        <label>
          Nhập mục tiêu
          <textarea
            value={goal}
            maxLength={500}
            onChange={e => setGoal(e.target.value)}
          />
        </label>
      )}
    </fieldset>,
    <fieldset key="accent">
      <legend>Giọng tiếng Anh ưu tiên</legend>
      {[
        ['US', 'American English'],
        ['UK', 'British English'],
        ['', 'Không ưu tiên'],
      ].map(([v, l]) => (
        <label
          className="profile-choice"
          key={v}
        >
          <input
            type="radio"
            name="accent"
            checked={accent === v}
            onChange={() => setAccent(v)}
          />{' '}
          {l}
        </label>
      ))}
    </fieldset>,
    <fieldset key="time">
      <legend>Thời gian học</legend>
      <label>
        Số phút mỗi ngày
        <input
          type="number"
          min={5}
          max={180}
          step={1}
          value={minutes}
          onChange={e => setMinutes(e.target.value)}
        />
      </label>
      <label>
        Múi giờ
        <select
          value={zone}
          onChange={e => setZone(e.target.value)}
        >
          <option
            value=""
            disabled
          >
            Chọn múi giờ
          </option>
          {options?.timeZones.map(z => (
            <option
              key={z}
              value={z}
            >
              {z}
            </option>
          ))}
        </select>
      </label>
      {!zone && (
        <p
          className="muted"
          role="status"
        >
          Không xác định được múi giờ phù hợp. Vui lòng chọn múi giờ của bạn.
        </p>
      )}
    </fieldset>,
    <fieldset key="privacy">
      <legend>Quyền riêng tư bảng xếp hạng</legend>
      <label className="profile-choice">
        <input
          type="radio"
          name="privacy"
          checked={mode === 'ShowName'}
          onChange={() => setMode('ShowName')}
        />{' '}
        Hiển thị tên
      </label>
      <label className="profile-choice">
        <input
          type="radio"
          name="privacy"
          checked={mode === 'Anonymous'}
          onChange={() => setMode('Anonymous')}
        />{' '}
        Ẩn danh
      </label>
      {mode === 'ShowName' && (
        <label>
          Biệt danh (tùy chọn)
          <input
            value={alias}
            maxLength={40}
            onChange={e => setAlias(e.target.value)}
          />
        </label>
      )}
      <p className="muted">
        Ẩn danh không làm thay đổi XP hoặc thứ hạng. Không công khai email hoặc
        ID tài khoản.
      </p>
    </fieldset>,
  ];
  return (
    <section
      className="panel profile-panel"
      aria-labelledby="profile-heading"
    >
      <h2 id="profile-heading">
        {existing ? 'Cài đặt học tập' : 'Thiết lập hồ sơ học tập'}
      </h2>
      {!existing && <p>Hoàn thành hồ sơ trước khi ghi danh và bắt đầu học.</p>}
      {loadError && (
        <>
          <p role="alert">{loadError}</p>
          <button
            type="button"
            onClick={() => setAttempt(v => v + 1)}
          >
            Thử lại
          </button>
        </>
      )}
      {!options && !loadError && <p role="status">Đang tải lựa chọn…</p>}
      {options && (
        <>
          {!existing && (
            <>
              <p>
                Bước {step + 1}/6 — {steps[step]}
              </p>
              <progress
                max={6}
                value={step + 1}
                aria-label="Tiến độ thiết lập"
              />
            </>
          )}
          <form
            onSubmit={e => {
              e.preventDefault();
              if (existing || step === 5) void save();
              else if (valid[step]) setStep(v => v + 1);
            }}
          >
            {existing ? (
              sections
            ) : step < 5 ? (
              sections[step]
            ) : (
              <dl className="profile-summary">
                <dt>Trình độ</dt>
                <dd>{level}</dd>
                <dt>Mục tiêu</dt>
                <dd>{goal}</dd>
                <dt>Giọng Anh</dt>
                <dd>{accent || 'Không ưu tiên'}</dd>
                <dt>Mỗi ngày</dt>
                <dd>{minutes} phút</dd>
                <dt>Múi giờ</dt>
                <dd>{zone}</dd>
                <dt>Quyền riêng tư</dt>
                <dd>
                  {mode === 'Anonymous' ? 'Ẩn danh' : alias || 'Hiển thị tên'}
                </dd>
              </dl>
            )}
            {error && (
              <p
                role="alert"
                className="error"
              >
                {error}
              </p>
            )}
            {conflict && (
              <button
                type="button"
                className="secondary"
                onClick={onReload}
              >
                Tải lại hồ sơ
              </button>
            )}
            <div className="actions">
              {!existing && step > 0 && (
                <button
                  type="button"
                  className="secondary"
                  disabled={busy}
                  onClick={() => setStep(v => v - 1)}
                >
                  Quay lại
                </button>
              )}
              <button
                disabled={
                  busy ||
                  conflict ||
                  (existing || step === 5
                    ? !valid.every(Boolean)
                    : !valid[step])
                }
              >
                {busy
                  ? 'Đang lưu…'
                  : existing
                    ? 'Lưu cài đặt'
                    : step === 5
                      ? 'Bắt đầu học'
                      : 'Tiếp tục'}
              </button>
            </div>
          </form>
        </>
      )}
    </section>
  );
}
