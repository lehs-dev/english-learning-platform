export const modes = {
  Typing: 'Gõ câu',
  Dictation: 'Nghe chép',
  Shadowing: 'Nói nhại',
  Flashcards: 'Thẻ từ',
  Deep: 'Học sâu',
  Standard: 'Tiêu chuẩn',
  Quiz: 'Trắc nghiệm',
  ListenSpeak: 'Nghe và nói',
  ViEn: 'Việt → Anh',
  EnVi: 'Anh → Việt',
  Read: 'Đọc',
};

export const modules = {
  Typing: 'Gõ câu',
  Vocab: 'Từ vựng',
  Grammar: 'Ngữ pháp',
  Pronounce: 'Phát âm',
  Sentence: 'Dịch câu',
  Passage: 'Đọc và dịch',
  News: 'Báo song ngữ',
  Video: 'Video',
  Class: 'Học với giáo viên',
};

export function artFor(module: keyof typeof modules) {
  return {
    Vocab: 'Vocabulary',
    Pronounce: 'Pronunciation',
    Sentence: 'Messages',
    News: 'Reading',
    Passage: 'Reading',
    Class: 'Teacher',
    Typing: 'Typing',
    Grammar: 'Grammar',
    Video: 'Video',
  }[module];
}
const subjects: [RegExp, string][] = [
  [/du lịch|đi lại|travel/i, 'Roadmap'],
  [/gia đình|nhà cửa/i, 'Home'],
  [/sức khỏe/i, 'Health'],
  [/ẩm thực|ăn uống|cà phê/i, 'Cafe'],
  [/thiên nhiên|thời tiết/i, 'Nature'],
  [/kinh doanh|văn phòng|công việc/i, 'Briefcase'],
  [/họp|giáo dục|trường học|thuyết trình/i, 'Teacher'],
  [/bạn bè|con người|chào hỏi/i, 'Friends'],
  [/giao tiếp|email|khách hàng/i, 'Messages'],
  [/mua sắm/i, 'Shopping'],
  [/phỏng vấn/i, 'Pronunciation'],
  [/công nghệ/i, 'Typing'],
  [/đời sống/i, 'Bell'],
  [/sở thích/i, 'Video'],
  [/oxford 5000/i, 'Dictionary'],
  [/oxford 3000/i, 'Reading'],
];
export function subjectArt(title: string, fallback: string) {
  return subjects.find(([re]) => re.test(title))?.[1] ?? fallback;
}
