import { useState } from 'react';
import { useRemote } from '../../shared/api/useRemote.js';
import {
  dateTimeFormatter,
  formatDuration,
} from '../../shared/formatting/dateTime.js';
import { studyModuleLabel } from '../../shared/formatting/studyModuleLabel.js';
import { WeekActivity } from '../../shared/ui/WeekActivity.jsx';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import {
  HistoryPager,
  StudyHistoryDetail,
} from '../self-study/StudyHistory.jsx';
import { CompletionResult } from '../courses/session/CompletionResult.tsx';
import { LearnerPanel } from './LearnerPanel.jsx';

export function LearnerActivity({ data }) {
  const activeDays = data.weeklyActivity.filter(day => day.sessions > 0).length;
  return (
    <div className="split academic-analytics">
      <LearnerPanel
        title="Hoạt động 7 ngày"
        color="blue"
        extra={
          <span className="study-tag">{activeDays}/7 ngày có phiên học</span>
        }
      >
        <div className="academic-learner-metrics">
          <div>
            <small>Tổng XP</small>
            <b>{data.xp} XP</b>
          </div>
          <div>
            <small>Thời lượng phiên học</small>
            <b>{formatDuration(data.durationSeconds)}</b>
          </div>
          <a href="#/tu-vung/review">
            <small>Từ cần ôn</small>
            <b>{data.dueWords} từ →</b>
          </a>
        </div>
        <WeekActivity days={data.weeklyActivity} />
        {!activeDays && (
          <p className="muted">Chưa có phiên hoàn thành trong 7 ngày qua.</p>
        )}
      </LearnerPanel>
      <LearnerPanel title="Tiến độ tự học">
        <ul className="academic-count-bars">
          {data.moduleProgress.map(row => (
            <li key={row.module}>
              <div>
                <span>{studyModuleLabel(row.module)}</span>
                <b>
                  {row.total === null
                    ? `${row.completed} bộ đã học`
                    : `${row.completed}/${row.total}`}
                </b>
              </div>
              {row.total !== null && (
                <progress
                  aria-label={studyModuleLabel(row.module)}
                  value={row.completed}
                  max={row.total}
                />
              )}
            </li>
          ))}
        </ul>
      </LearnerPanel>
    </div>
  );
}

export function LearnerRanking({ account }) {
  const ranking = useRemote('/leaderboard?period=all-time', account.id);
  return (
    <LearnerPanel
      title="🏆 Bảng xếp hạng XP"
      color="peach"
    >
      <LoadState
        remote={ranking}
        loading="Đang tải bảng xếp hạng…"
      />
      <ol className="rows study-ranking">
        {ranking.value?.items?.slice(0, 8).map((item, index) => (
          <li
            className={'line study-rank-row' + (item.isYou ? ' is-you' : '')}
            data-rank={item.rank}
            key={index}
          >
            <span
              className="study-rank-number"
              aria-label={'Hạng ' + item.rank}
            >
              {item.rank}
            </span>
            <b>
              {item.displayName}
              {item.isYou ? ' · Bạn' : ''}
            </b>
            <span>{item.xp} XP</span>
          </li>
        ))}
      </ol>
      {ranking.value?.items?.length === 0 && <p>Chưa có học viên đạt XP.</p>}
    </LearnerPanel>
  );
}

export function LearnerHistory({ data, short }) {
  const [page, setPage] = useState(1);
  const history = useRemote(
    short ? null : `/demo/history?page=${page}&pageSize=20`,
    data.id
  );
  const completed = short ? data.history.slice(0, 4) : history.value?.items;
  return (
    <LearnerPanel
      title="📅 Lịch sử học tập"
      color="pink"
      extra={short && <a href="#/hoat-dong">Xem tất cả →</a>}
    >
      {!short && <a href="#/tu-vung/review">Ôn từ đến hạn →</a>}
      {!short && (
        <LoadState
          remote={history}
          loading="Đang tải lịch sử…"
        />
      )}
      {completed?.length === 0 && <p>Chưa có phiên học hoàn thành.</p>}
      <div className="rows">
        {completed?.map(row => (
          <HistoryRow
            key={row.id}
            row={row}
            accountId={data.id}
          />
        ))}
      </div>
      {!short && history.value && (
        <HistoryPager
          page={page}
          hasMore={history.value.hasMore}
          onChange={setPage}
        />
      )}
    </LearnerPanel>
  );
}

function HistoryRow({ row, accountId }) {
  const [open, setOpen] = useState(false);
  const course = row.module === 'Course';
  const detail = useRemote(
    open
      ? course
        ? `/sessions/${row.id}/result`
        : `/demo/history/${row.id}`
      : null,
    accountId
  );
  const category = row.isRetry
    ? 'Ôn lại'
    : row.mode === 'review'
      ? 'Ôn từ đến hạn'
      : row.courseTitle || studyModuleLabel(row.module);
  return (
    <details onToggle={event => setOpen(event.currentTarget.open)}>
      <summary className="breakable">
        <b>{row.title}</b>
        {(row.isRetry || row.mode === 'review') &&
          row.title !== category &&
          ` · ${category}`}{' '}
        ·{' '}
        {row.percent === null
          ? 'Không tính điểm'
          : Number(row.percent.toFixed(1)) + '%'}
      </summary>
      <small>
        {category} · {dateTimeFormatter.format(new Date(row.completedAt))} ·{' '}
        {formatDuration(row.durationSeconds)}
      </small>
      {open && (
        <>
          <LoadState
            remote={detail}
            loading="Đang tải chi tiết phiên…"
          />
          {detail.value &&
            (course ? (
              <CompletionResult result={detail.value} />
            ) : (
              <StudyHistoryDetail detail={detail.value} />
            ))}
        </>
      )}
    </details>
  );
}
