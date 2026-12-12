export const studyModes = [
  { id: 'flashcard', label: 'Thẻ ghi nhớ' },
  { id: 'recognition', label: 'Nhận diện' },
  { id: 'recall', label: 'Nhập đáp án' },
] as const;

export type StudyMode = (typeof studyModes)[number]['id'];
