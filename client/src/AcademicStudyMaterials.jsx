import React, { useRef, useState } from 'react';
import { academic, useRemote } from './academic';
import { LoadState } from './academic-courses';
import { dateTime } from './academic-activity';
import { Button, Card, Modal, Table } from './v6/ui';

const endpoint = '/admin/demo/study-materials';
const kinds = {
  Typing: 'Gõ câu',
  Vocabulary: 'Từ vựng & từ điển',
  Grammar: 'Ngữ pháp',
  Pronunciation: 'Phát âm',
  Reading: 'Đọc & dịch',
  Video: 'Video',
};
const statuses = {
  Draft: 'Bản nháp',
  Published: 'Đã công bố',
  Archived: 'Lưu trữ',
};
const vocabTopics = {
  Travel: 'Du lịch',
  'Daily life': 'Đời sống',
  'Food and drink': 'Ẩm thực',
  People: 'Con người',
  Education: 'Giáo dục',
  Work: 'Công việc',
  Health: 'Sức khỏe',
  Nature: 'Thiên nhiên',
};
const levels = {
  A1: 'A1',
  A2: 'A2',
  B1: 'B1',
  B2: 'B2',
  C1: 'C1',
  C2: 'C2',
  '—': 'Tổng hợp',
};
const filterOptions = labels =>
  Object.entries(labels).map(([value, title]) => ({ value, title }));
const emptyPair = () => ({ en: '', vi: '', alternates: [] });
const emptyQuestion = () => ({
  prompt: '',
  options: ['', '', '', ''],
  correct: '',
  explanation: '',
});

export function AcademicStudyMaterials({ accountId }) {
  const remote = useRemote(endpoint, accountId);
  const [editor, setEditor] = useState(null);
  const detail = useRemote(
    editor?.id
      ? endpoint + '/detail?' + new URLSearchParams({ id: editor.id })
      : null,
    accountId
  );
  const options = remote.value;
  return (
    <Card
      title="Danh mục tự học"
      extra={
        options?.canEdit && (
          <Button
            primary
            onClick={() =>
              setEditor({
                requestId: crypto.randomUUID(),
              })
            }
          >
            Thêm học liệu
          </Button>
        )
      }
    >
      <LoadState
        remote={remote}
        loading="Đang tải danh mục học liệu…"
      />
      {options && (
        <Table
          rows={options.items}
          search={row => [row.title, row.level, kinds[row.module]].join(' ')}
          placeholder="Tìm tên học liệu…"
          filters={[
            {
              id: 'module',
              title: 'Phân hệ',
              key: row => row.module,
              items: filterOptions(kinds),
            },
            {
              id: 'status',
              title: 'Trạng thái',
              key: row => row.status,
              items: filterOptions(statuses),
            },
          ]}
          columns={[
            ['Học liệu', row => <b>{row.title}</b>],
            ['Phân hệ', row => kinds[row.module]],
            ['Trình độ', row => row.level || '—'],
            [
              'Trạng thái',
              row => (
                <>
                  <span className={'v6-status v6-' + row.status}>
                    {statuses[row.status]}
                  </span>
                  {row.hasDraft && row.status !== 'Draft' && (
                    <small className="material-draft-label">Có bản nháp</small>
                  )}
                </>
              ),
            ],
            [
              'Cập nhật',
              row =>
                row.updatedAt ? dateTime.format(new Date(row.updatedAt)) : '—',
            ],
            [
              'Thao tác',
              row => (
                <Button onClick={() => setEditor({ id: row.id })}>
                  {options.canEdit ? 'Mở biên soạn' : 'Xem học liệu'}
                  <span className="study-sr-only"> {row.title}</span>
                </Button>
              ),
            ],
          ]}
        />
      )}
      {editor && options && (
        <Modal
          title={editor.id ? 'Biên soạn học liệu' : 'Thêm học liệu'}
          close={() => setEditor(null)}
        >
          {editor.id && (
            <LoadState
              remote={detail}
              loading="Đang tải nội dung…"
            />
          )}
          {(!editor.id || detail.value) && (
            <MaterialEditor
              key={editor.id || editor.requestId}
              {...{ accountId, options }}
              initial={detail.value}
              requestId={editor.requestId}
              refresh={() => remote.reload().catch(() => {})}
            />
          )}
        </Modal>
      )}
    </Card>
  );
}

function Field({
  label,
  value,
  onChange,
  maxLength,
  required,
  multiline = false,
  readOnly = false,
}) {
  const props = {
    value: value ?? '',
    onChange: event => onChange(event.target.value),
    maxLength,
    required,
    readOnly,
  };
  return (
    <label>
      {label}
      {multiline ? (
        <textarea
          {...props}
          rows={3}
        />
      ) : (
        <input
          {...props}
          type="text"
        />
      )}
    </label>
  );
}

function Select({
  label,
  value,
  onChange,
  choices,
  blank = 'Chọn…',
  disabled = false,
}) {
  return (
    <label>
      {label}
      <select
        value={value ?? ''}
        onChange={event => onChange(event.target.value)}
        disabled={disabled}
      >
        {blank && <option value="">{blank}</option>}
        {Object.entries(choices).map(([key, text]) => (
          <option
            key={key}
            value={key}
          >
            {text}
          </option>
        ))}
      </select>
    </label>
  );
}

function MaterialEditor({ initial, accountId, options, requestId, refresh }) {
  const [stored, setStored] = useState(initial?.item);
  const [module, setModule] = useState(initial?.item.module || 'Typing');
  const [form, setForm] = useState(
    initial?.data || { title: '', pairs: [emptyPair()] }
  );
  const [dirty, setDirty] = useState(!initial);
  const [pending, setPending] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const locked = useRef(false);
  const word = form.word ?? {};
  const sentences = stored?.id.startsWith('luyen-dich-thuat/tung-cau/');
  const video = options.videos.find(item => item.key === form.mediaKey);
  const draft = stored?.hasDraft;

  function setField(key, value) {
    setForm(current => ({ ...current, [key]: value }));
    setDirty(true);
    setConfirm('');
    setNotice('');
  }

  function changeModule(value) {
    setModule(value);
    setForm({
      title: '',
      pairs: ['Typing', 'Reading', 'Pronunciation'].includes(value)
        ? [emptyPair()]
        : [],
      questions: value === 'Grammar' ? [emptyQuestion()] : [],
    });
  }

  function setWord(key, value) {
    setField('word', { ...word, [key]: value });
  }

  function selectVideo(key) {
    const selected = options.videos.find(item => item.key === key);
    setForm(current => ({
      ...current,
      mediaKey: key,
      pairs: selected?.pairs ?? [],
      topic: current.topic || '',
      title: current.title || selected?.title || '',
    }));
    setDirty(true);
  }

  async function apply(action) {
    if (locked.current) return;
    locked.current = true;
    setPending(action);
    setError('');
    setNotice('');
    try {
      const base = { id: stored?.id, revision: stored?.revision };
      const result = await academic(
        endpoint + '/' + action,
        action === 'draft'
          ? {
              ...base,
              module,
              requestId,
              data: {
                ...form,
                title: module === 'Vocabulary' ? word.term : form.title,
              },
            }
          : base,
        accountId
      );
      setStored(result.item);
      setForm(result.data);
      setDirty(false);
      setConfirm('');
      setNotice(
        action === 'draft'
          ? 'Đã lưu bản nháp.'
          : action === 'publish'
            ? 'Đã công bố cho học viên.'
            : 'Đã lưu trữ học liệu.'
      );
      refresh();
    } catch (e) {
      setError(e.message);
    } finally {
      locked.current = false;
      setPending('');
    }
  }

  const publishLabel =
    stored?.status === 'Archived' && !draft
      ? 'Khôi phục công bố'
      : 'Công bố bản nháp';
  return (
    <form
      className="material-editor"
      onSubmit={event => {
        event.preventDefault();
        apply('draft');
      }}
    >
      {stored && (
        <p className="material-editor-status">
          <span className={'v6-status v6-' + stored.status}>
            {statuses[stored.status]}
          </span>
          {stored.status === 'Published' && draft && (
            <span>
              Bản đã công bố tiếp tục hiển thị cho học viên trong lúc biên soạn.
            </span>
          )}
          {stored.status === 'Archived' && (
            <span>Học liệu đã ẩn khỏi danh mục tự học.</span>
          )}
        </p>
      )}
      <fieldset disabled={Boolean(pending) || !options.canEdit}>
        <legend>Thông tin học liệu</legend>
        <div className="material-fields">
          {!stored && (
            <Select
              label="Phân hệ"
              value={module}
              choices={kinds}
              onChange={changeModule}
              blank=""
            />
          )}
          {module !== 'Vocabulary' && (
            <Field
              label="Tên bài"
              value={form.title}
              maxLength={160}
              required
              onChange={value => setField('title', value)}
            />
          )}
          <Select
            label="Trình độ"
            value={form.level}
            choices={levels}
            blank="Không gắn trình độ"
            onChange={value => setField('level', value)}
          />
          {module === 'Vocabulary' ? (
            <Select
              label="Chủ đề"
              value={form.topic}
              choices={vocabTopics}
              blank="Chưa gắn chủ đề"
              onChange={value => setField('topic', value)}
            />
          ) : (
            module !== 'Typing' &&
            module !== 'Grammar' && (
              <Field
                label={module === 'Pronunciation' ? 'Nhóm âm' : 'Chủ đề'}
                value={form.topic}
                maxLength={120}
                onChange={value => setField('topic', value)}
              />
            )
          )}
          {module === 'Pronunciation' && (
            <Field
              label="Ký hiệu âm"
              value={form.symbol}
              maxLength={24}
              onChange={value => setField('symbol', value)}
            />
          )}
          {module === 'Video' && (
            <Select
              label="Video có sẵn"
              value={form.mediaKey}
              choices={Object.fromEntries(
                options.videos.map(item => [item.key, item.title])
              )}
              onChange={selectVideo}
              disabled={
                stored?.status === 'Published' || stored?.status === 'Archived'
              }
            />
          )}
        </div>
        {['Grammar', 'Pronunciation'].includes(module) && (
          <Field
            label={module === 'Grammar' ? 'Lý thuyết' : 'Hướng dẫn phát âm'}
            value={form.body}
            maxLength={5000}
            multiline
            onChange={value => setField('body', value)}
          />
        )}
        {module === 'Grammar' && (
          <>
            <Field
              label="Ví dụ (mỗi dòng một câu)"
              value={form.examples?.join('\n')}
              maxLength={5000}
              multiline
              onChange={value => setField('examples', value.split('\n'))}
            />
            <Field
              label="Lỗi thường gặp (mỗi dòng một mục)"
              value={form.notes?.join('\n')}
              maxLength={5000}
              multiline
              onChange={value => setField('notes', value.split('\n'))}
            />
          </>
        )}
        {module === 'Vocabulary' && (
          <div className="material-fields">
            <Field
              label="Từ tiếng Anh"
              value={word.term}
              maxLength={200}
              required
              readOnly={
                stored?.status === 'Published' || stored?.status === 'Archived'
              }
              onChange={value => setWord('term', value)}
            />
            <Field
              label="Nghĩa tiếng Việt"
              value={word.meaning}
              maxLength={1000}
              onChange={value => setWord('meaning', value)}
            />
            <Field
              label="Từ loại"
              value={word.partOfSpeech}
              maxLength={32}
              onChange={value => setWord('partOfSpeech', value)}
            />
            <Field
              label="Phiên âm IPA"
              value={word.ipa}
              maxLength={120}
              onChange={value => setWord('ipa', value)}
            />
            <Field
              label="Ví dụ"
              value={word.example}
              maxLength={800}
              onChange={value => setWord('example', value)}
            />
            <Field
              label="Bản dịch ví dụ"
              value={word.exampleTranslation}
              maxLength={800}
              onChange={value => setWord('exampleTranslation', value)}
            />
          </div>
        )}
      </fieldset>
      {['Typing', 'Reading', 'Pronunciation', 'Video'].includes(module) && (
        <PairEditor
          {...{ module, video }}
          pairs={form.pairs ?? []}
          disabled={Boolean(pending) || !options.canEdit}
          onChange={pairs => setField('pairs', pairs)}
        />
      )}
      {module === 'Reading' && !sentences && (
        <fieldset disabled={Boolean(pending) || !options.canEdit}>
          <legend>Từ trong bài đọc</legend>
          <Field
            label="Từ tra cứu nhanh (mỗi dòng một mục)"
            value={form.examples?.join('\n')}
            maxLength={5000}
            multiline
            onChange={value => setField('examples', value.split('\n'))}
          />
        </fieldset>
      )}
      {(module === 'Grammar' || (module === 'Reading' && !sentences)) && (
        <QuestionEditor
          module={module}
          questions={form.questions ?? []}
          disabled={Boolean(pending) || !options.canEdit}
          onChange={questions => setField('questions', questions)}
        />
      )}
      {error && (
        <p
          className="v6-error"
          role="alert"
        >
          {error}
        </p>
      )}
      {notice && (
        <p
          className="v6-notice"
          role="status"
        >
          {notice}
        </p>
      )}
      <div className="material-actions">
        {options.canEdit && (
          <Button
            type="submit"
            primary
            disabled={!dirty || Boolean(pending)}
          >
            {pending === 'draft' ? 'Đang lưu…' : 'Lưu bản nháp'}
          </Button>
        )}
        {options.canEdit &&
          stored &&
          (draft || stored.status === 'Archived') && (
            <Button
              disabled={dirty || Boolean(pending)}
              onClick={() => setConfirm('publish')}
            >
              {publishLabel}
            </Button>
          )}
        {options.canArchive && stored && stored.status !== 'Archived' && (
          <Button
            danger
            disabled={dirty || Boolean(pending)}
            onClick={() => setConfirm('archive')}
          >
            Lưu trữ
          </Button>
        )}
      </div>
      {confirm && (
        <section
          className="material-confirm"
          aria-label="Xác nhận thay đổi"
        >
          <p>
            {confirm === 'archive'
              ? stored.status === 'Draft'
                ? 'Chuyển bản nháp vào kho lưu trữ?'
                : 'Ẩn bài khỏi danh mục tự học? Học viên vẫn có thể hoàn thành phiên đang làm.'
              : 'Công bố nội dung này cho các lượt học mới?'}
          </p>
          <div className="v6-actions">
            <Button
              primary
              disabled={Boolean(pending)}
              onClick={() => apply(confirm)}
            >
              {confirm === 'archive' ? 'Xác nhận lưu trữ' : 'Xác nhận công bố'}
            </Button>
            <Button
              disabled={Boolean(pending)}
              onClick={() => setConfirm('')}
            >
              Quay lại biên soạn
            </Button>
          </div>
        </section>
      )}
    </form>
  );
}

function PairEditor({ module, video, pairs, disabled, onChange }) {
  const pronunciation = module === 'Pronunciation';
  const legend = {
    Typing: 'Cặp câu',
    Reading: 'Nội dung song ngữ',
    Pronunciation: 'Từ luyện âm',
    Video: 'Lời thoại video',
  }[module];
  return (
    <fieldset disabled={disabled}>
      <legend>{legend}</legend>
      {module === 'Video' && !video && (
        <p>Chọn video có sẵn để tải các đoạn thoại.</p>
      )}
      {pairs.map((pair, index) => {
        const cue = video?.cues[index];
        const update = (key, value) =>
          onChange(
            pairs.map((entry, i) =>
              i === index ? { ...entry, [key]: value } : entry
            )
          );
        return (
          <fieldset
            key={index}
            className="material-editor-entry"
          >
            <legend>
              {cue
                ? `Đoạn ${index + 1} · ${cue.start}–${cue.end} giây`
                : `Mục ${index + 1}`}
            </legend>
            <div className="material-fields">
              <Field
                label={pronunciation ? 'Từ mẫu' : 'Tiếng Anh'}
                value={pair.en}
                maxLength={2000}
                multiline={!pronunciation}
                onChange={value => update('en', value)}
              />
              <Field
                label={
                  pronunciation
                    ? 'Từ đối chiếu (tùy chọn)'
                    : 'Bản dịch tiếng Việt'
                }
                value={pair.vi}
                maxLength={2000}
                multiline={!pronunciation}
                onChange={value => update('vi', value)}
              />
            </div>
            {!pronunciation && (
              <details>
                <summary>Cách viết khác được chấp nhận</summary>
                <Field
                  label="Đáp án khác (mỗi dòng một đáp án)"
                  value={pair.alternates?.join('\n')}
                  maxLength={4000}
                  multiline
                  onChange={value => update('alternates', value.split('\n'))}
                />
              </details>
            )}
            {module !== 'Video' && (
              <Button
                onClick={() => onChange(pairs.filter((_, i) => i !== index))}
              >
                Bỏ mục {index + 1}
              </Button>
            )}
          </fieldset>
        );
      })}
      {module !== 'Video' && (
        <Button
          disabled={pairs.length >= 40}
          onClick={() => onChange([...pairs, emptyPair()])}
        >
          Thêm mục
        </Button>
      )}
    </fieldset>
  );
}

function QuestionEditor({ module, questions, disabled, onChange }) {
  return (
    <fieldset disabled={disabled}>
      <legend>
        {module === 'Reading' ? 'Câu hỏi đọc hiểu' : 'Câu hỏi luyện tập'}
      </legend>
      {module === 'Grammar' && (
        <p>
          Dùng một chỗ trống <kbd>___</kbd> trong đề nếu muốn câu xuất hiện ở
          chế độ Điền từ.
        </p>
      )}
      {questions.map((question, index) => {
        const update = patch =>
          onChange(
            questions.map((entry, i) =>
              i === index ? { ...entry, ...patch } : entry
            )
          );
        return (
          <fieldset
            key={index}
            className="material-editor-entry"
          >
            <legend>Câu {index + 1}</legend>
            <Field
              label="Đề bài"
              value={question.prompt}
              maxLength={1000}
              onChange={value => update({ prompt: value })}
            />
            {question.options.map((option, position) => (
              <div
                className="material-option"
                key={position}
              >
                <Field
                  label={'Phương án ' + (position + 1)}
                  value={option}
                  maxLength={500}
                  onChange={value =>
                    update({
                      options: question.options.map((old, i) =>
                        i === position ? value : old
                      ),
                      correct:
                        option && option === question.correct
                          ? value
                          : question.correct,
                    })
                  }
                />
                <label>
                  <input
                    type="radio"
                    name={'correct-' + index}
                    checked={Boolean(option && question.correct === option)}
                    disabled={!option.trim()}
                    onChange={() => update({ correct: option })}
                  />{' '}
                  Đáp án đúng
                </label>
                <Button
                  aria-label={'Bỏ phương án ' + (position + 1)}
                  disabled={question.options.length <= 2}
                  onClick={() =>
                    update({
                      options: question.options.filter(
                        (_, i) => i !== position
                      ),
                      correct:
                        question.correct === option ? '' : question.correct,
                    })
                  }
                >
                  Bỏ
                </Button>
              </div>
            ))}
            <Button
              disabled={question.options.length >= 6}
              onClick={() => update({ options: [...question.options, ''] })}
            >
              Thêm phương án
            </Button>
            <Field
              label="Giải thích"
              value={question.explanation}
              maxLength={1500}
              multiline
              onChange={value => update({ explanation: value })}
            />
            <Button
              onClick={() => onChange(questions.filter((_, i) => i !== index))}
            >
              Bỏ câu {index + 1}
            </Button>
          </fieldset>
        );
      })}
      <Button
        disabled={questions.length >= 40}
        onClick={() => onChange([...questions, emptyQuestion()])}
      >
        Thêm câu hỏi
      </Button>
    </fieldset>
  );
}
