export const studyMaterialEndpoint = '/admin/demo/study-materials';

export const studyMaterialKinds = {
  Typing: 'Gõ câu',
  Vocabulary: 'Từ vựng & từ điển',
  Grammar: 'Ngữ pháp',
  Pronunciation: 'Phát âm',
  Reading: 'Đọc & dịch',
  Video: 'Video',
};

export const studyMaterialStatuses = {
  Draft: 'Bản nháp',
  Published: 'Đã công bố',
  Archived: 'Lưu trữ',
};

export const studyMaterialTopics = {
  Travel: 'Du lịch',
  'Daily life': 'Đời sống',
  'Food and drink': 'Ẩm thực',
  People: 'Con người',
  Education: 'Giáo dục',
  Work: 'Công việc',
  Health: 'Sức khỏe',
  Nature: 'Thiên nhiên',
};

export const studyMaterialLevels = {
  A1: 'A1',
  A2: 'A2',
  B1: 'B1',
  B2: 'B2',
  C1: 'C1',
  C2: 'C2',
  '—': 'Tổng hợp',
};

export const studyMaterialFilterOptions = labels =>
  Object.entries(labels).map(([value, title]) => ({ value, title }));

export const createEmptyMaterialPair = () => ({
  en: '',
  vi: '',
  alternates: [],
});

export const createEmptyMaterialQuestion = () => ({
  prompt: '',
  options: ['', '', '', ''],
  correct: '',
  explanation: '',
});
