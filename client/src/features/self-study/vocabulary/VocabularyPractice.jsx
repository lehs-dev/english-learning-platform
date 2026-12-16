import { useRemote } from '../../../shared/api/useRemote.js';
import { vocabActivity } from '../activities.js';
import { Runner } from '../Runner.jsx';
import { Link } from '../StudyControls.jsx';
import { vocabularyPageSize } from './vocabularyCatalog.js';
import { VocabularyLoadState } from './VocabularyLoadState.jsx';
import {
  readVocabularyPage,
  vocabularyFlashcardRoute,
} from './vocabularyRoutes.js';

export function VocabularyPractice({
  ctx,
  bank,
  details,
  suffix,
  topic,
  back,
}) {
  const { data, params } = ctx;
  const review = bank === 'review';
  const page = review ? 1 : readVocabularyPage(params);
  const query = new URLSearchParams({ bank, page: String(page) });
  if (topic) query.set('topic', topic);
  const remote = useRemote(
    details.words ? null : '/demo/vocabulary?' + query,
    data.id
  );
  const words =
    details.words?.slice(
      (page - 1) * vocabularyPageSize,
      page * vocabularyPageSize
    ) ??
    remote.value?.items ??
    [];
  const actualPage = remote.value?.page ?? page;
  const completionSource = [
    'tu-vung',
    bank,
    suffix,
    actualPage > 1 ? 'luot-' + actualPage : '',
  ]
    .filter(Boolean)
    .join('/');
  const activity = vocabActivity(
    words,
    words,
    completionSource,
    details.title,
    review ? 'review' : 'flash'
  );
  const library = ['/tu-vung', bank, suffix].filter(Boolean).join('/');
  const returnTo = review
    ? back
    : library + (actualPage > 1 ? '?luot=' + actualPage : '');
  if (!details.words && !remote.value)
    return (
      <section className="study-card vocab-focus-loading">
        <Link to={returnTo}>← Về bộ từ</Link>
        <VocabularyLoadState
          remote={remote}
          loading="Đang tải flashcard…"
        />
      </section>
    );
  return (
    <Runner
      key={activity.id}
      activity={activity}
      ctx={ctx}
      back={returnTo}
      flashCards={{
        label: review ? 'Ôn đến hạn' : 'Lượt ' + actualPage,
        words: [...(data.savedWords || []), ...words],
        next:
          !review &&
          (remote.value?.pages ??
            Math.ceil((details.words?.length ?? 0) / vocabularyPageSize)) >
            actualPage
            ? vocabularyFlashcardRoute(bank, suffix) +
              '?luot=' +
              (actualPage + 1)
            : null,
      }}
    />
  );
}
