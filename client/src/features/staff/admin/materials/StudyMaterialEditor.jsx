import { useRef, useState } from 'react';
import { requestApi } from '../../../../shared/api/useRemote.js';
import { Button } from '../../../../shared/ui/Button.jsx';
import {
  createEmptyMaterialPair,
  createEmptyMaterialQuestion,
  studyMaterialEndpoint,
  studyMaterialStatuses,
} from './studyMaterialDefinitions.js';
import { StudyMaterialTextField } from './StudyMaterialFields.jsx';
import { StudyMaterialMetadata } from './StudyMaterialMetadata.jsx';
import { StudyMaterialPairEditor } from './StudyMaterialPairEditor.jsx';
import { StudyMaterialQuestionEditor } from './StudyMaterialQuestionEditor.jsx';

export function StudyMaterialEditor({
  initial,
  accountId,
  options,
  requestId,
  refresh,
}) {
  const [stored, setStored] = useState(initial?.item);
  const [module, setModule] = useState(initial?.item.module || 'Typing');
  const [form, setForm] = useState(
    initial?.data || { title: '', pairs: [createEmptyMaterialPair()] }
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
        ? [createEmptyMaterialPair()]
        : [],
      questions: value === 'Grammar' ? [createEmptyMaterialQuestion()] : [],
    });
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
      const result = await requestApi(
        studyMaterialEndpoint + '/' + action,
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
            {studyMaterialStatuses[stored.status]}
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
      <StudyMaterialMetadata
        stored={stored}
        module={module}
        form={form}
        options={options}
        disabled={Boolean(pending) || !options.canEdit}
        onFieldChange={setField}
        onModuleChange={changeModule}
        onVideoSelect={selectVideo}
      />
      {['Typing', 'Reading', 'Pronunciation', 'Video'].includes(module) && (
        <StudyMaterialPairEditor
          {...{ module, video }}
          pairs={form.pairs ?? []}
          disabled={Boolean(pending) || !options.canEdit}
          onChange={pairs => setField('pairs', pairs)}
        />
      )}
      {module === 'Reading' && !sentences && (
        <fieldset disabled={Boolean(pending) || !options.canEdit}>
          <legend>Từ trong bài đọc</legend>
          <StudyMaterialTextField
            label="Từ tra cứu nhanh (mỗi dòng một mục)"
            value={form.examples?.join('\n')}
            maxLength={5000}
            multiline
            onChange={value => setField('examples', value.split('\n'))}
          />
        </fieldset>
      )}
      {(module === 'Grammar' || (module === 'Reading' && !sentences)) && (
        <StudyMaterialQuestionEditor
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
