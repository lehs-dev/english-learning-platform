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
  const setup = useQuery(
    'getLearningSetup',
    import.meta.env.MODE === 'mock' ? null : {}
  );
  const [beginner, begin] = useState(false);
  const complete = () => {
    if (!location.hash.startsWith('#/khoa-hoc/')) go('/');
    refresh();
  };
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
              {d.plan
                ? 'Hiện tại · ' +
                  d.plan.goalLevel +
                  ' · ' +
                  d.plan.dailyMinutes +
                  ' phút'
                : 'Bạn đang học tự do.'}
            </p>
          )}
        </Remote>
      )}
      <Remote data={options}>
        {o => {
          if (!o.currentLevels.length && !setup.value?.beginnerTargets.length)
            return (
              <p role="status">
                Chưa có chặng mới phù hợp. Bạn có thể học tự do hoặc ôn lại bài
                cũ.
                {change && <a href="#/knowledge"> Xem kiến thức đã học →</a>}
              </p>
            );
          const current = day.value?.upcomingPlan ?? day.value?.plan;
          const currentLevel =
            level ??
            o.currentLevels.find(l => l === current?.startLevel) ??
            o.currentLevels[0];
          const first = beginner || !o.currentLevels.length;
          return (
            <form
              onSubmit={e => {
                const get = fields(e);
                if (first) {
                  void job.run(
                    'completeLearningSetup',
                    {
                      body: {
                        mode: 'Beginner',
                        targetLevel: get('target') as Schema['Level'],
                        minutesPerDay: Number(get('minutes')),
                        expectedStamp: current?.stamp,
                      },
                    },
                    complete
                  );
                  return;
                }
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
                  complete
                );
              }}
            >
              <label>
                Trình độ hiện tại
                <select
                  required
                  value={first ? 'Beginner' : currentLevel}
                  onChange={e => {
                    begin(e.target.value === 'Beginner');
                    if (e.target.value !== 'Beginner')
                      set(e.target.value as Schema['Level']);
                  }}
                >
                  {!!setup.value?.beginnerTargets.length && (
                    <option value="Beginner">Bắt đầu từ đầu · học từ A1</option>
                  )}
                  {o.currentLevels.map(l => (
                    <option key={l}>{l}</option>
                  ))}
                </select>
              </label>
              <label>
                Trình độ mục tiêu
                <select
                  defaultValue={current?.goalLevel}
                  key={String(first) + currentLevel + (current?.planId ?? '')}
                  required
                  name="target"
                >
                  {(first
                    ? setup.value?.beginnerTargets
                    : o.targetsByLevel[currentLevel]
                  )?.map(l => (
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
      <Status job={job} />
      {setup.value?.free && (
        <div className="slip">
          <p>
            Bạn có thể xem kho bài hoặc vào lớp trước, rồi lập lịch sau trong
            Cài đặt.
          </p>
          <button
            disabled={job.busy}
            onClick={() =>
              job.run(
                'completeLearningSetup',
                { body: { mode: 'Free' } },
                complete
              )
            }
          >
            Học tự do, lập lịch sau
          </button>
        </div>
      )}
      {change && <a href="#/lessons">Xem kho bài để tự học →</a>}
    </section>
  );
}
