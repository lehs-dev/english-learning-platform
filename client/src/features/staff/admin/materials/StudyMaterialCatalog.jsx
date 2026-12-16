import { useState } from 'react';
import { useRemote } from '../../../../shared/api/useRemote.js';
import { dateTimeFormatter } from '../../../../shared/formatting/dateTime.js';
import { Button } from '../../../../shared/ui/Button.jsx';
import { Card } from '../../../../shared/ui/Card.jsx';
import { DataTable } from '../../../../shared/ui/DataTable.jsx';
import { LoadState } from '../../../../shared/ui/LoadState.jsx';
import { Modal } from '../../../../shared/ui/Modal.jsx';
import {
  studyMaterialEndpoint,
  studyMaterialFilterOptions,
  studyMaterialKinds,
  studyMaterialStatuses,
} from './studyMaterialDefinitions.js';
import { StudyMaterialEditor } from './StudyMaterialEditor.jsx';

export function StudyMaterialCatalog({ accountId }) {
  const remote = useRemote(studyMaterialEndpoint, accountId);
  const [editor, setEditor] = useState(null);
  const detail = useRemote(
    editor?.id
      ? studyMaterialEndpoint +
          '/detail?' +
          new URLSearchParams({ id: editor.id })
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
        <DataTable
          rows={options.items}
          search={row =>
            [row.title, row.level, studyMaterialKinds[row.module]].join(' ')
          }
          placeholder="Tìm tên học liệu…"
          filters={[
            {
              id: 'module',
              title: 'Phân hệ',
              key: row => row.module,
              items: studyMaterialFilterOptions(studyMaterialKinds),
            },
            {
              id: 'status',
              title: 'Trạng thái',
              key: row => row.status,
              items: studyMaterialFilterOptions(studyMaterialStatuses),
            },
          ]}
          columns={[
            ['Học liệu', row => <b>{row.title}</b>],
            ['Phân hệ', row => studyMaterialKinds[row.module]],
            ['Trình độ', row => row.level || '—'],
            [
              'Trạng thái',
              row => (
                <>
                  <span className={'v6-status v6-' + row.status}>
                    {studyMaterialStatuses[row.status]}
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
                row.updatedAt
                  ? dateTimeFormatter.format(new Date(row.updatedAt))
                  : '—',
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
            <StudyMaterialEditor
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
