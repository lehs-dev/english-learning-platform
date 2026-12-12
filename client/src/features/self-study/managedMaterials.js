export function typingGroups(materials = []) {
  const groups = new Map();
  for (const lesson of materials) {
    const groupId = lesson.id.split('/')[1];
    if (!groups.has(groupId)) {
      groups.set(groupId, {
        id: groupId,
        title: lesson.topic,
        level: lesson.level,
        lessons: [],
      });
    }
    groups.get(groupId).lessons.push(lesson);
  }
  return [...groups.values()];
}

export function typingPath(materials, level) {
  const groups = typingGroups(materials).filter(group =>
    group.lessons.some(lesson => !lesson.isArchived)
  );
  return (
    groups.find(group => group.id === 'lo-trinh-' + level.toLowerCase()) ||
    groups[0]
  );
}
