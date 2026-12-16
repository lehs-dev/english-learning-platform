import { slug, vocabTopics } from '../activities.js';

export const vocabularyLevels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

export const vocabularyTopicNames = [
  'Du lịch',
  'Đời sống',
  'Ẩm thực',
  'Con người',
  'Giáo dục',
  'Công việc',
  'Sức khỏe',
  'Thiên nhiên',
];

export const formatVocabularyCount = count =>
  (count ?? 0).toLocaleString('vi-VN');

const isVocabularyReviewDue = (data, word) =>
  Date.parse(data.srs?.[word.en]?.dueAt) <= Date.parse(data.calculatedAt);

export function describeVocabularyBank(bank, data) {
  if (bank === 'review')
    return {
      title: 'Ôn từ đến hạn',
      words: (data.savedWords || []).filter(word =>
        isVocabularyReviewDue(data, word)
      ),
    };
  if (bank === 'saved')
    return { title: 'Từ đã lưu', words: data.savedWords || [] };
  if (bank.startsWith('set-')) {
    const set = data.customSets?.find(item => item.id === bank.slice(4));
    return (
      set && {
        title: set.name,
        words: (data.savedWords || []).filter(word =>
          set.words.includes(word.en)
        ),
      }
    );
  }
  if (bank.startsWith('ca-nhan-'))
    return {
      title: data.sets?.[Number(bank.slice(8))] || 'Bộ từ cũ',
      words: [],
    };
  if (bank === 'cot-loi' || bank === 'oxford-3000')
    return { title: 'Từ vựng cốt lõi' };
  if (bank === 'nang-cao' || bank === 'oxford-5000')
    return { title: 'Từ vựng mở rộng' };
  if (bank.startsWith('chu-de-')) {
    const index = vocabTopics.findIndex(topic => slug(topic) === bank.slice(7));
    return index >= 0 ? { title: vocabularyTopicNames[index] } : null;
  }
  if (/^(ielts|toeic|mo-rong)-(a1|a2|b1|b2|c1|c2)$/.test(bank))
    return { title: 'Từ vựng ' + bank.split('-').at(-1).toUpperCase() };
  return null;
}

export const vocabularyPageSize = 20;
