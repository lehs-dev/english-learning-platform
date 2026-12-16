export function isVocabularyFocus(parts) {
  return (
    parts[0] === 'tu-vung' &&
    (parts[1] === 'review' || (parts.length >= 3 && parts.at(-1) === 'hoc')) &&
    !parts[1]?.startsWith('giao-trinh-')
  );
}

export function vocabularyFlashcardRoute(bank, suffix) {
  return ['/tu-vung', bank, suffix, 'hoc'].filter(Boolean).join('/');
}

export function readVocabularyPage(params) {
  const page = Number(params.get('luot'));
  return Number.isSafeInteger(page) && page > 0 ? page : 1;
}
