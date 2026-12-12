// V6.1: student preferences remain compatible with the existing per-account learning profile.
export const LEVELS = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
export const MINUTES = [5, 10, 15, 30, 45, 60, 180];
export const GOALS = ['Giao tiếp', 'IELTS', 'TOEIC', 'Công việc', 'Du lịch'];
export const ACCENTS = ['Anh-Anh', 'Anh-Mỹ'];
export const CERTIFICATES = ['IELTS', 'TOEIC', 'Chưa rõ / Chỉ muốn học'];
export const defaultSetup = {
  level: 'A1',
  targetLevel: 'B1',
  goal: 'Giao tiếp',
  certificate: 'Chưa rõ / Chỉ muốn học',
  accent: 'Anh-Anh',
  minutes: 30,
  privacy: false,
};
export function needsOnboarding(user, profile = {}) {
  return (
    user?.type === 'Student' &&
    user.status === 'Active' &&
    user.onboardingRequired === true &&
    !(profile.onboardingAccountId === user.id && profile.onboardingCompletedAt)
  );
}
export function initialSetup(profile = {}, userId, allowLegacy = false) {
  const prior =
    profile.onboardingDraft?.accountId === userId
      ? profile.onboardingDraft.values
      : {};
  // For new students use private-by-default. For returning students who voluntarily revisit, preserve preferences.
  const existing =
    allowLegacy ||
    (profile.onboardingAccountId === userId && profile.onboardingCompletedAt)
      ? profile
      : {};
  const v = {
    ...defaultSetup,
    ...Object.fromEntries(
      Object.keys(defaultSetup)
        .filter(k => existing[k] !== undefined)
        .map(k => [k, existing[k]])
    ),
    ...prior,
  };
  return {
    level: LEVELS.includes(v.level) ? v.level : 'A1',
    targetLevel: LEVELS.includes(v.targetLevel) ? v.targetLevel : 'B1',
    goal: GOALS.includes(v.goal) ? v.goal : 'Giao tiếp',
    certificate: CERTIFICATES.includes(v.certificate)
      ? v.certificate
      : defaultSetup.certificate,
    accent: ACCENTS.includes(v.accent) ? v.accent : 'Anh-Anh',
    minutes: MINUTES.includes(Number(v.minutes)) ? Number(v.minutes) : 30,
    privacy: v.privacy === true,
  };
}
export function stepValid(step, v) {
  if (step === 0)
    return LEVELS.includes(v.level) && CERTIFICATES.includes(v.certificate);
  if (step === 1)
    return (
      LEVELS.includes(v.targetLevel) &&
      LEVELS.indexOf(v.targetLevel) >= LEVELS.indexOf(v.level) &&
      GOALS.includes(v.goal)
    );
  if (step === 2) return ACCENTS.includes(v.accent);
  if (step === 3) return MINUTES.includes(v.minutes);
  if (step === 4) return typeof v.privacy === 'boolean';
  return [0, 1, 2, 3, 4].every(i => stepValid(i, v));
}
export function completionPatch(userId, values, now = Date.now()) {
  if (!userId || !stepValid(5, values))
    throw new Error('Vui lòng hoàn tất các thiết lập học tập.');
  return {
    ...Object.fromEntries(Object.keys(defaultSetup).map(k => [k, values[k]])),
    onboardingAccountId: userId,
    onboardingCompletedAt: new Date(now).toISOString(),
    onboardingDraft: null,
  };
}
export function searchKey(value) {
  return String(value ?? '')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[đĐ]/g, 'd')
    .toLowerCase()
    .trim();
}
export function dictionaryMatches(words, query) {
  const q = searchKey(query);
  if (!q) return [];
  return words
    .filter(w => searchKey(w.en).includes(q) || searchKey(w.vi).includes(q))
    .sort(
      (a, b) =>
        Number(searchKey(b.en) === q) - Number(searchKey(a.en) === q) ||
        Number(searchKey(b.en).startsWith(q)) -
          Number(searchKey(a.en).startsWith(q))
    );
}

export function savedVideoLinks(raw) {
  try {
    const links = JSON.parse(raw);
    return Array.isArray(links)
      ? links.filter(link => typeof link === 'string' && link.trim())
      : [];
  } catch {
    return [];
  }
}
