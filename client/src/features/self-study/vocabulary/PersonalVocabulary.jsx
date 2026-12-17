import { useState } from 'react';
import { searchKey } from '../../../shared/formatting/searchKey.js';
import { ConfirmAction } from '../../../shared/ui/ConfirmAction.jsx';
import { Modal } from '../../../shared/ui/Modal.jsx';
import { Button, Link } from '../StudyControls.jsx';
import { formatVocabularyCount } from './vocabularyCatalog.js';
import { VocabularyWordList } from './VocabularyWordList.jsx';

export function PersonalVocabulary({ ctx }) {
  const { data, patch, notify, openDictionary } = ctx;
  const sets = data.customSets || [];
  const [name, setName] = useState('');
  const [edit, setEdit] = useState(null);
  const [draft, setDraft] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  function setNameAvailable(value, items, except) {
    return (
      value.length >= 1 &&
      value.length <= 50 &&
      !items.some(
        set => set.id !== except && searchKey(set.name) === searchKey(value)
      )
    );
  }

  function updateSets(update) {
    return patch(previous => ({
      customSets: update(previous.customSets || []),
    }));
  }

  function create(event) {
    event.preventDefault();
    const value = name.trim();
    if (!setNameAvailable(value, sets)) {
      notify('Tên bộ từ phải riêng và dài từ 1 đến 50 ký tự.');
      return;
    }
    updateSets(items => [
      ...items,
      { id: crypto.randomUUID(), name: value, words: [] },
    ])
      .then(() => {
        setName('');
        notify('Đã tạo bộ từ.');
      })
      .catch(() => {});
  }

  function openEdit(set, action) {
    setEdit({ set, action });
    setDraft(set.name);
    setError('');
  }

  function closeEdit() {
    if (!busy) setEdit(null);
  }

  async function saveEdit() {
    if (busy || !edit) return;
    const { set, action } = edit;
    const value = draft.trim();
    setBusy(true);
    setError('');
    try {
      await updateSets(items => {
        if (action === 'remove')
          return items.filter(item => item.id !== set.id);
        if (!setNameAvailable(value, items, set.id))
          throw new Error('Tên bộ từ phải riêng và dài từ 1 đến 50 ký tự.');
        return items.map(item =>
          item.id === set.id ? { ...item, name: value } : item
        );
      });
      setEdit(null);
    } catch (failure) {
      setError(failure.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="vocab-personal">
      <section className="vocab-personal-overview">
        <div>
          <span className="vocab-kicker">Không gian của bạn</span>
          <h2>Những từ đáng nhớ, ở đúng một nơi.</h2>
          <p>
            Lưu từ khi bạn bắt gặp chúng, gom thành bộ và quay lại ôn theo nhịp
            riêng.
          </p>
        </div>
        <div
          className="vocab-personal-orbit"
          aria-hidden="true"
        >
          <span>✦</span>
        </div>
      </section>
      <div
        className="vocab-personal-stats"
        aria-label="Tổng quan từ vựng cá nhân"
      >
        <div>
          <span className="vocab-stat-label">Từ đã lưu</span>
          <strong>{formatVocabularyCount(data.saved.length)}</strong>
          <small>Sẵn sàng để học</small>
        </div>
        <div>
          <span className="vocab-stat-label">Đến hạn ôn</span>
          <strong>{formatVocabularyCount(data.dueWords)}</strong>
          <small>Giữ nhịp ghi nhớ</small>
        </div>
        <div>
          <span className="vocab-stat-label">Bộ tự tạo</span>
          <strong>{formatVocabularyCount(sets.length)}</strong>
          <small>Học theo mục tiêu</small>
        </div>
      </div>
      <div className="vocab-personal-actions">
        <a
          className="vocab-personal-action vocab-personal-action-primary"
          href="#/tu-vung/review"
        >
          <span
            className="vocab-action-icon"
            aria-hidden="true"
          >
            ↻
          </span>
          <span>
            <b>Ôn từ đến hạn</b>
            <small>{formatVocabularyCount(data.dueWords)} từ cần ôn</small>
          </span>
          <span aria-hidden="true">→</span>
        </a>
        <a
          className="vocab-personal-action"
          href="#/tu-vung/saved"
        >
          <span
            className="vocab-action-icon"
            aria-hidden="true"
          >
            ☆
          </span>
          <span>
            <b>Tất cả từ đã lưu</b>
            <small>
              {formatVocabularyCount(data.saved.length)} từ trong thư viện
            </small>
          </span>
          <span aria-hidden="true">→</span>
        </a>
      </div>
      <section className="vocab-personal-section">
        <div className="vocab-section-heading">
          <div>
            <span className="vocab-kicker">Bộ học tập</span>
            <h2>Bộ từ cá nhân</h2>
          </div>
          <span className="vocab-section-note">
            {formatVocabularyCount(sets.length)} bộ
          </span>
        </div>
        <form
          onSubmit={create}
          className="vocab-create-set"
        >
          <label>
            <span className="study-sr-only">Tên bộ từ mới</span>
            <input
              aria-label="Tên bộ từ mới"
              placeholder="Ví dụ: Từ vựng cho chuyến đi…"
              maxLength={50}
              value={name}
              required
              onChange={event => setName(event.target.value)}
            />
          </label>
          <button
            type="submit"
            className="btn study-primary"
          >
            + Tạo bộ
          </button>
        </form>
        <div className="vocab-set-grid">
          {sets.map(set => (
            <article
              key={set.id}
              className="vocab-set-card"
            >
              <div className="vocab-set-card-top">
                <span
                  className="vocab-set-mark"
                  aria-hidden="true"
                >
                  {set.name.slice(0, 1).toUpperCase()}
                </span>
                <span className="vocab-set-count">
                  {formatVocabularyCount(set.words.length)} từ
                </span>
              </div>
              <h3>{set.name}</h3>
              <div className="vocab-set-card-actions">
                <Link
                  className="btn study-primary"
                  to={'/tu-vung/set-' + set.id}
                >
                  Học bộ <span aria-hidden="true">→</span>
                </Link>
                <Button onClick={() => openEdit(set, 'rename')}>Đổi tên</Button>
                <Button onClick={() => openEdit(set, 'remove')}>Xóa</Button>
              </div>
              {set.words.length > 0 && (
                <div
                  className="vocab-set-terms"
                  aria-label="Từ trong bộ"
                >
                  {set.words.slice(0, 4).map(term => (
                    <Button
                      key={term}
                      onClick={() =>
                        updateSets(items =>
                          items.map(item =>
                            item.id === set.id
                              ? {
                                  ...item,
                                  words: item.words.filter(
                                    word => word !== term
                                  ),
                                }
                              : item
                          )
                        ).catch(() => {})
                      }
                    >
                      {term} ×
                    </Button>
                  ))}
                  {set.words.length > 4 && (
                    <small>+{set.words.length - 4} từ khác</small>
                  )}
                </div>
              )}
            </article>
          ))}
        </div>
        {!sets.length && (
          <div className="vocab-empty vocab-empty-panel">
            <span aria-hidden="true">✦</span>
            <strong>Bộ đầu tiên của bạn bắt đầu từ một từ.</strong>
            <small>Lưu từ trong kho hoặc tạo một bộ mới ở phía trên.</small>
          </div>
        )}
        {data.sets?.length > 0 && (
          <p className="muted">Tên bộ cũ V4: {data.sets.join(', ')}.</p>
        )}
      </section>
      <section className="vocab-personal-section vocab-saved-section">
        <div className="vocab-section-heading">
          <div>
            <span className="vocab-kicker">Thư viện cá nhân</span>
            <h2>Từ đã lưu</h2>
          </div>
          {!data.saved.length && (
            <Button onClick={() => openDictionary('')}>Tra từ ngay</Button>
          )}
        </div>
        <VocabularyWordList
          words={data.savedWords || []}
          ctx={ctx}
          empty="Chưa có từ đã lưu."
          manage
        />
      </section>
      {edit?.action === 'rename' && (
        <Modal
          title="Đổi tên bộ từ"
          close={closeEdit}
        >
          <form
            className="academic-form"
            onSubmit={event => {
              event.preventDefault();
              saveEdit();
            }}
          >
            <label>
              Tên bộ từ
              <input
                value={draft}
                onChange={event => setDraft(event.target.value)}
                required
                maxLength={50}
                disabled={busy}
              />
            </label>
            {error && (
              <p
                className="v6-error"
                role="alert"
              >
                {error}
              </p>
            )}
            <div className="v6-actions">
              <Button
                onClick={closeEdit}
                disabled={busy}
              >
                Hủy
              </Button>
              <button
                className="btn study-primary"
                type="submit"
                disabled={busy || !draft.trim()}
              >
                {busy ? 'Đang lưu…' : 'Lưu tên'}
              </button>
            </div>
          </form>
        </Modal>
      )}
      {edit?.action === 'remove' && (
        <ConfirmAction
          title="Xóa bộ từ"
          danger
          confirmLabel="Xóa bộ"
          message={`Xóa bộ “${edit.set.name}”? Từ đã lưu và lịch ôn vẫn được giữ.`}
          close={closeEdit}
          onConfirm={saveEdit}
          busy={busy}
          error={error}
        />
      )}
    </div>
  );
}
