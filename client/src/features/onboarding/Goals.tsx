import { useState } from 'react';
import { useCommand, useQuery } from '../../shared/api/useQuery';
import { useAccount } from '../../shared/api/session';
import { Remote, Status, fields } from '../../shared/ui/Remote';
import { go } from '../../shared/navigation/useHashRoute';
import type { Schema } from '../../shared/api/v2';
import { SkillArt } from '../../shared/ui/SkillArt';
export function Goals() {
  const { user, refresh } = useAccount(),
    change = user?.nextStep === 'Learn';
  const day = useQuery('getDay', change ? {} : null),
    options = useQuery('getPlanningOptions', {});
  const job = useCommand(),
    [level, set] = useState<Schema['Level']>();
  return (
    <section className="sheet narrow">
      <SkillArt kind="Teacher" />
      <h1>{change ? 'Đổi mục tiêu' : 'Lập lịch học của bạn'}</h1>
      <p>
        {change
          ? 'Lịch mới sẽ bắt đầu từ ngày mai. Lịch hôm nay và kết quả cũ được giữ lại.'
          : 'Chọn ba thông tin để EStudy sắp xếp bài học theo ngày.'}
      </p>
      {change && (
        <Remote data={day}>
          {d => (
            <p>
              Hiện tại · {d.plan?.goalLevel} · {d.plan?.dailyMinutes} phút
            </p>
          )}
        </Remote>
      )}
      <Remote data={options}>
        {o => {
          if (!o.currentLevels.length)
            return (
              <p role="status">
                Chưa có lộ trình được phát hành. Vui lòng quay lại sau.
              </p>
            );
          const current = day.value?.upcomingPlan ?? day.value?.plan;
          const currentLevel =
            level ??
            o.currentLevels.find(l => l === current?.startLevel) ??
            o.currentLevels[0];
          return (
            <form
              onSubmit={e => {
                const get = fields(e);
                job.run(
                  'createPlan',
                  {
                    body: {
                      currentLevel,
                      targetLevel: get('target') as Schema['Level'],
                      minutesPerDay: Number(get('minutes')),
                      expectedStamp: (
                        day.value?.upcomingPlan ?? day.value?.plan
                      )?.stamp,
                    },
                  },
                  () => {
                    go('/');
                    refresh();
                  }
                );
              }}
            >
              <label>
                Trình độ hiện tại
                <select
                  required
                  value={currentLevel}
                  onChange={e => set(e.target.value as Schema['Level'])}
                >
                  {o.currentLevels.map(l => (
                    <option key={l}>{l}</option>
                  ))}
                </select>
              </label>
              <label>
                Trình độ mục tiêu
                <select
                  defaultValue={current?.goalLevel}
                  key={currentLevel + (current?.planId ?? '')}
                  required
                  name="target"
                >
                  {o.targetsByLevel[currentLevel]?.map(l => (
                    <option key={l}>{l}</option>
                  ))}
                </select>
              </label>
              <label>
                Thời gian mỗi ngày
                <select
                  name="minutes"
                  key={current?.planId}
                  defaultValue={current?.dailyMinutes}
                  required
                >
                  {o.minutesPerDayOptions.map(m => (
                    <option
                      value={m}
                      key={m}
                    >
                      {m} phút
                    </option>
                  ))}
                </select>
              </label>
              <Status job={job} />
              <button
                className="primary"
                disabled={job.busy || (change && !day.value)}
              >
                {change ? 'Lưu mục tiêu' : 'Bắt đầu học'}
              </button>
            </form>
          );
        }}
      </Remote>
    </section>
  );
}
