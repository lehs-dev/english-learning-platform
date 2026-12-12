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
    <>
      <div className="study-grid study-quick-links">
        <a
          className="study-tile"
          href="#/tu-vung/review"
        >
          <div>
            <b>Ôn từ đến hạn</b>
            <small>{formatVocabularyCount(data.dueWords)} từ cần ôn</small>
          </div>
        </a>
        <a
          className="study-tile"
          href="#/tu-vung/saved"
        >
          <div>
            <b>Tất cả từ đã lưu</b>
            <small>{formatVocabularyCount(data.saved.length)} từ</small>
          </div>
        </a>
      </div>
      <section className="study-card">
        <h2>Bộ từ cá nhân</h2>
        <form
          onSubmit={create}
          className="study-actions"
        >
          <input
            aria-label="Tên bộ từ mới"
            placeholder="Tên bộ từ mới"
            maxLength={50}
            value={name}
            required
            onChange={event => setName(event.target.value)}
          />
          <button
            type="submit"
            className="btn study-primary"
          >
            Tạo bộ
          </button>
        </form>
        {sets.map(set => (
          <div
            key={set.id}
            className="study-set"
          >
            <div className="study-between">
              <b>
                {set.name} · {formatVocabularyCount(set.words.length)} từ
              </b>
              <div className="study-actions">
                <Link to={'/tu-vung/set-' + set.id}>Học bộ</Link>
                <Button onClick={() => openEdit(set, 'rename')}>Đổi tên</Button>
                <Button onClick={() => openEdit(set, 'remove')}>Xóa bộ</Button>
              </div>
            </div>
            <div className="study-actions">
              {set.words.map(term => (
                <Button
                  key={term}
                  onClick={() =>
                    updateSets(items =>
                      items.map(item =>
                        item.id === set.id
                          ? {
                              ...item,
                              words: item.words.filter(word => word !== term),
                            }
                          : item
                      )
                    ).catch(() => {})
                  }
                >
                  {term} ×
                </Button>
              ))}
            </div>
          </div>
        ))}
        {data.sets?.length > 0 && (
          <p className="muted">Tên bộ cũ V4: {data.sets.join(', ')}.</p>
        )}
      </section>
      <section className="study-card">
        <h2>Từ đã lưu</h2>
        <VocabularyWordList
          words={data.savedWords || []}
          ctx={ctx}
          empty="Chưa có từ đã lưu."
          manage
        />
        {!data.saved.length && (
          <Button onClick={() => openDictionary('')}>Tra từ ngay</Button>
        )}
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
    </>
  );
}
