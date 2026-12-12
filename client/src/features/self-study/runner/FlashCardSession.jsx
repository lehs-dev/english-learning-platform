import { AudioButton, Button, Link } from '../StudyControls.jsx';
import { StudyXp } from '../StudyHistory.jsx';
import { FlashCardRound } from '../VocabularyFlashCard.jsx';

export function FlashCardSession({
  activity,
  ctx,
  back,
  flashCards,
  practice,
  active,
  completedDetail,
  saveWord,
  errorView,
}) {
  const { data, notify } = ctx;
  const { session, item, graded, busy, begin, command, advance, next, pause } =
    practice;
  async function markFlash(value) {
    if (!item || graded || busy) return;
    const result = await command('answer', { itemId: item.id, value });
    if (result?.session.status === 'InProgress') await advance(result.session);
  }

  if (!session || session.status === 'Abandoned')
    return (
      <section className="study-card vocab-focus-loading">
        <h1>{activity.title}</h1>
        {activity.items.length || active ? (
          <Button
            primary
            disabled={busy}
            onClick={() => begin()}
          >
            {busy ? 'Đang mở flashcard…' : 'Mở flashcard'}
          </Button>
        ) : (
          <p className="muted">
            {activity.mode === 'review'
              ? 'Bạn đã ôn hết các từ đến hạn.'
              : 'Lượt này chưa có từ để học.'}
          </p>
        )}
        {back && <Link to={back}>← Về bộ từ</Link>}
        {errorView}
      </section>
    );
  if (session.status === 'Completed')
    return (
      <section className="study-card vocab-focus-loading vocab-focus-result">
        <span className="study-tag">{flashCards.label}</span>
        <h1>
          {activity.mode === 'review'
            ? 'Đã hoàn thành lượt ôn'
            : 'Đã hoàn thành lượt học'}
        </h1>
        <p>
          Bạn đã {activity.mode === 'review' ? 'ôn' : 'học'}{' '}
          {session.result.answered}/{session.result.totalItems} thẻ trong bộ{' '}
          {activity.title}.
        </p>
        {completedDetail.value && (
          <StudyXp
            awards={completedDetail.value.xpAwards}
            reason={completedDetail.value.xpReason}
          />
        )}
        <div className="study-actions">
          {back && <Link to={back}>← Về bộ từ</Link>}
          {flashCards.next && (
            <Link
              to={flashCards.next}
              className="btn study-primary"
            >
              Học lượt tiếp
            </Link>
          )}
          {activity.mode === 'review' && activity.items.length > 0 && (
            <Button
              primary
              disabled={busy}
              onClick={() => begin()}
            >
              Ôn lượt tiếp
            </Button>
          )}
        </div>
        {errorView}
      </section>
    );
  return (
    <FlashCardRound
      title={activity.title}
      label={flashCards.label}
      session={session}
      item={item}
      word={flashCards.words.find(word => word.id === item.id)}
      graded={graded}
      busy={busy}
      audio={
        item.audio && (
          <AudioButton
            key={item.id}
            text={item.audio}
            data={data}
            notify={notify}
            iconOnly
            className="btn vocab-card-audio"
            aria-label="Nghe phát âm"
          >
            <svg
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.8"
              strokeLinecap="round"
              strokeLinejoin="round"
              aria-hidden="true"
            >
              <path d="M11 5 6 9H3v6h3l5 4V5Zm4 4a4 4 0 0 1 0 6m3-9a8 8 0 0 1 0 12" />
            </svg>
          </AudioButton>
        )
      }
      saved={data.saved.includes(item.word)}
      onSave={saveWord}
      onMark={markFlash}
      onContinue={next}
      onDefer={() => advance(session)}
      onPause={async () => {
        if ((await pause()) && back) location.hash = back;
      }}
      error={errorView}
    />
  );
}
