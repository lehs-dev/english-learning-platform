import { searchKey } from '../../../shared/formatting/searchKey.js';

export function rankVocabularyWords(words, query, language) {
  const key = searchKey(query);
  if (!key) return [];

  function rank(word) {
    if (language !== 'vi') {
      const term = searchKey(word.en);
      if (term === key) return 0;
      if (word.forms?.some(form => searchKey(form) === key)) return 1;
      if (term.startsWith(key)) return 2;
      if (term.includes(key) || searchKey(word.collocation).includes(key))
        return 4;
    }
    if (language === 'en') return Infinity;
    const meaning = searchKey(word.vi);
    if (
      meaning === key ||
      word.senses?.some(sense => searchKey(sense.vi) === key)
    )
      return 3;
    return meaning.includes(key) ||
      word.senses?.some(sense => searchKey(sense.vi).includes(key))
      ? 4
      : Infinity;
  }

  return words
    .map(word => ({ word, rank: rank(word) }))
    .filter(row => Number.isFinite(row.rank))
    .sort((a, b) => a.rank - b.rank || a.word.en.localeCompare(b.word.en))
    .map(row => row.word);
}
