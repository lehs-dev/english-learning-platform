export const isRouteId = value => /^[0-9a-f-]{36}$/i.test(value || '');
export const teacherHref = id => '#/giao-vien?tab=courses&teacher=' + id;
export const courseHref = (versionId, lessonId, sessionId) => {
  const path = '#/khoa-hoc/' + versionId;
  if (!lessonId) return path;
  return path + '/' + lessonId + (sessionId ? '/' + sessionId : '');
};
