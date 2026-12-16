import { staffStatusLabel } from '../../staffStatusLabels.js';

const studioStates = [
  'ChangesRequested',
  'Draft',
  'InReview',
  'Approved',
  'Published',
];
export const studioState = version =>
  version.publicationState || version.status;
export const studioStateLabel = state =>
  state === 'Published' ? 'Đang công bố' : staffStatusLabel(state);
export const studioCourseRoute = id => '#/teacher/courses/' + id;

export function selectVersion(id) {
  location.hash = studioCourseRoute(id);
}

function compareVersion(left, right) {
  return (
    left.title.localeCompare(right.title, 'vi') ||
    right.versionNumber - left.versionNumber
  );
}

export function versionRows(rows, showHistory = false) {
  return rows
    .filter(row => studioStates.includes(studioState(row)) !== showHistory)
    .sort(
      showHistory
        ? compareVersion
        : (left, right) =>
            studioStates.indexOf(studioState(left)) -
              studioStates.indexOf(studioState(right)) ||
            compareVersion(left, right)
    );
}

export function relatedVersions(rows, course) {
  const related = versionRows(
    rows.filter(row => row.courseId === course.courseId && row.id !== course.id)
  );
  const activeVersion = related.find(row => studioState(row) === 'Published');
  const workingVersion = related.find(row => studioState(row) !== 'Published');
  const canClone =
    ['Published', 'Archived'].includes(studioState(course)) &&
    !activeVersion &&
    !workingVersion;

  return { activeVersion, workingVersion, canClone };
}
