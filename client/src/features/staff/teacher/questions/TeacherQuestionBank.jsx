import { useState } from 'react';
import { requestApi } from '../../../../shared/api/useRemote.js';
import { Button } from '../../../../shared/ui/Button.jsx';
import { Card } from '../../../../shared/ui/Card.jsx';
import { Modal } from '../../../../shared/ui/Modal.jsx';
import { QuestionAudio } from '../../../courses/session/ActivityRenderer.tsx';
import { questionBankEndpoint } from './questionBankDefinitions.js';
import { QuestionBankEditor } from './QuestionBankEditor.jsx';
import { QuestionBankFilters } from './QuestionBankFilters.jsx';
import { QuestionBankPagination } from './QuestionBankPagination.jsx';
import { useQuestionBank } from './useQuestionBank.js';

export function TeacherQuestionBank({ accountId }) {
  const bank = useQuestionBank(accountId);
  const [editor, setEditor] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function run(path, body) {
    if (busy) return;
    setBusy(true);
    setError('');
    try {
      await requestApi(path, body, accountId);
      setEditor(null);
      await bank.remote.reload();
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card
      title="Ngân hàng câu hỏi"
      extra={
        <Button
          primary
          disabled={busy}
          onClick={() => {
            setError('');
            setEditor({});
          }}
        >
          Thêm câu hỏi
        </Button>
      }
    >
      <p>Mỗi câu có trình độ A1–C1, bốn lựa chọn và một đáp án đúng.</p>
      <QuestionBankFilters
        bank={bank}
        includeArchived
      />
      {!editor && error && (
        <p
          role="alert"
          className="academic-error"
        >
          {error}
        </p>
      )}
      {bank.remote.value?.items.length > 0 && (
        <div className="academic-list">
          {bank.remote.value.items.map(row => (
            <details key={row.id}>
              <summary>
                {row.prompt}{' '}
                <span className="study-tag">
                  {row.level || 'Chưa có trình độ'}
                </span>
              </summary>
              {!row.canUseInQuiz && (
                <p>
                  Câu cũ cần có trình độ A1–C1 và đủ bốn lựa chọn văn bản để đưa
                  vào bài tập mới.
                </p>
              )}
              {row.uses != null && <p>{row.uses} Quiz sử dụng câu hỏi này</p>}
              {row.passage && <p className="breakable">{row.passage}</p>}
              {row.audioAssetId && (
                <QuestionAudio
                  src={`/api/v1/studio/media/${row.audioAssetId}/content`}
                />
              )}
              <ol type="A">
                {row.options.map((option, index) => (
                  <li key={index}>
                    {option}
                    {row.correctIndex === index ? ' · Đáp án đúng' : ''}
                  </li>
                ))}
              </ol>
              {row.explanation && (
                <p
                  className="breakable"
                  style={{ whiteSpace: 'pre-wrap' }}
                >
                  <strong>Giải thích đáp án</strong> ·{' '}
                  <span>{row.explanation}</span>
                </p>
              )}
              <div className="v6-actions">
                {!row.archivedAt && (
                  <Button
                    disabled={busy}
                    onClick={() => {
                      setError('');
                      setEditor({ row });
                    }}
                  >
                    Sửa câu hỏi
                  </Button>
                )}
                {(row.passage || row.audioAssetId) && (
                  <Button
                    disabled={busy}
                    onClick={() => {
                      setError('');
                      setEditor({ template: row });
                    }}
                  >
                    Tạo bản văn bản
                  </Button>
                )}
                {!row.archivedAt && (
                  <Button
                    disabled={busy}
                    onClick={() =>
                      run(`${questionBankEndpoint}/${row.id}/archive`, {
                        revision: row.revision,
                      })
                    }
                  >
                    Lưu trữ
                  </Button>
                )}
              </div>
            </details>
          ))}
        </div>
      )}
      <QuestionBankPagination bank={bank} />
      {editor && (
        <Modal
          title={editor.row ? 'Sửa câu hỏi' : 'Thêm câu hỏi'}
          close={() => !busy && setEditor(null)}
        >
          {error && (
            <p
              role="alert"
              className="academic-error"
            >
              {error}
            </p>
          )}
          {editor.template && (
            <p>Viết đầy đủ ngữ cảnh vào câu hỏi để dùng trong trắc nghiệm.</p>
          )}
          <QuestionBankEditor
            row={editor.row ?? editor.template}
            busy={busy}
            onCancel={() => {
              setError('');
              setEditor(null);
            }}
            onSave={draft =>
              run(
                editor.row
                  ? `${questionBankEndpoint}/${editor.row.id}`
                  : questionBankEndpoint,
                draft
              )
            }
          />
        </Modal>
      )}
    </Card>
  );
}
