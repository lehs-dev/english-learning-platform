import { TeacherProfileEditor } from '../teachers/TeacherProfileEditor.tsx';
import { Card } from '../../shared/ui/Card.jsx';
import { Form } from '../../shared/ui/Form.jsx';
import { formField } from '../../shared/ui/formFields.js';

export function StaffProfile({ account, onRename, action }) {
  const admin = account.kind === 'Admin';
  const path = admin ? '/admin/demo/profile' : '/teacher/demo/profile';
  return (
    <>
      <Card title={admin ? 'Hồ sơ quản trị viên' : 'Hồ sơ giảng viên'}>
        <p>{account.email}</p>
        <Form
          busy={action.busy}
          key={account.name}
          initial={{ name: account.name }}
          fields={[
            {
              ...formField('Tên hiển thị', 'name', 'text', null, true),
              maxLength: 40,
            },
          ]}
          onSave={values =>
            action.run(path, values, () => onRename?.(values.name.trim()))
          }
        />
      </Card>
      {!admin && (
        <TeacherProfileEditor
          accountId={account.id}
          displayName={account.name}
          academic
        />
      )}
    </>
  );
}
