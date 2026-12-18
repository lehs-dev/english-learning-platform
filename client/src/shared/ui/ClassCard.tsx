import type { ReactNode } from 'react';
import type { Schema } from '../api/v2';
import { SkillArt } from './SkillArt';
import { Avatar } from './WorkspaceUI';

export const classStates: Record<Schema['ClassState'], string> = {
  Draft: 'Bản nháp',
  Pending: 'Chờ duyệt',
  Returned: 'Cần chỉnh sửa',
  Open: 'Đang mở',
  Closed: 'Đã đóng',
  Hidden: 'Đã ẩn',
  Archived: 'Lưu trữ',
};
export const enrollmentLabels = {
  Direct: 'Vào trực tiếp',
  Code: 'Cần mã lớp',
  Approval: 'Giáo viên duyệt ghi danh',
};
export function ClassFacts({ course: c }: { course: Schema['ClassCard'] }) {
  return (
    <div className="class-facts">
      {[
        [c.learners, 'Học viên'],
        [c.lectures, 'Bài giảng'],
        [c.videos, 'Video'],
        [c.questions, 'Câu hỏi'],
      ].map(([n, t]) => (
        <div key={t}>
          <b>{n}</b>
          <small>{t}</small>
        </div>
      ))}
    </div>
  );
}
export function ClassCard({
  course: c,
  actions,
  managed = false,
}: {
  course: Schema['ClassCard'];
  actions?: ReactNode;
  managed?: boolean;
}) {
  const url = '#/khoa-hoc/' + c.classId;
  const [tone, icon] = {
    Direct: ['sky', 'Teacher'],
    Code: ['lilac', 'Briefcase'],
    Approval: ['peach', 'Reading'],
  }[c.joinMode];
  return (
    <article className={'paper course-paper ' + tone}>
      <div className="course-banner">
        <div>
          <div className="tabs">
            <span>
              {c.minLevel}–{c.maxLevel}
            </span>
            <span>{c.topicName}</span>
          </div>
          <h2>
            <a href={managed ? '#/manage/' + c.classId : url}>{c.title}</a>
          </h2>
        </div>
        <SkillArt kind={icon} />
      </div>
      <div className="course-body">
        {!managed && (
          <a
            className="byline"
            href={'#/giao-vien/' + c.teacherId}
          >
            <Avatar
              name={c.teacherName}
              src={c.teacherAvatarUrl}
            />
            {c.teacherName}
          </a>
        )}
        <p>{c.description}</p>
        <ClassFacts course={c} />
        <div className="bar">
          <b>{c.lessons} bài học</b>
          <small>{enrollmentLabels[c.joinMode]}</small>
        </div>
        {actions ?? (
          <a
            className="action"
            href={url}
          >
            Xem lớp →
          </a>
        )}
      </div>
    </article>
  );
}
