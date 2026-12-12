import { addedWords, enrichWords } from './study/catalog.js';
export const modules = [
  {
    id: 'go-cau',
    name: 'Học qua gõ câu',
    short: 'Gõ câu',
    icon: '⌨️',
    color: 'blue',
    count: 'Ngân hàng câu mẫu',
    desc: 'Gõ lại câu mẫu, sửa lỗi và nhớ lâu.',
  },
  {
    id: 'tu-vung',
    name: 'Từ vựng',
    icon: '📒',
    color: 'purple',
    count: 'Kho từ mẫu',
    desc: 'Học từ mới, ôn lại mỗi ngày.',
  },
  {
    id: 'ngu-phap',
    name: 'Ngữ pháp',
    icon: '📝',
    color: 'peach',
    count: 'Chủ điểm theo cấp độ',
    desc: 'Hiểu từng bước, đi từ cơ bản.',
  },
  {
    id: 'tu-dien',
    name: 'Từ điển',
    icon: '📖',
    color: 'yellow',
    count: 'Từ điển nội bộ',
    desc: 'Nghĩa, cách đọc và ví dụ.',
  },
  {
    id: 'phat-am',
    name: 'Phát âm',
    icon: '🎙️',
    color: 'teal',
    count: '44 âm & 2 nhóm âm cuối',
    desc: 'Luyện phát âm chuẩn mỗi ngày.',
  },
  {
    id: 'luyen-dich-thuat',
    name: 'Đọc & Dịch',
    icon: '📰',
    color: 'mint',
    count: 'Bài đọc theo cấp độ',
    desc: 'Bản song ngữ, đọc hiểu và dịch đối chiếu.',
  },
  {
    id: 'video',
    name: 'Video luyện tập',
    short: 'Video',
    icon: '🎬',
    color: 'pink',
    count: 'Video có bài tập',
    desc: 'Nghe, nhại, dịch và luyện tập.',
  },
  {
    id: 'lo-trinh',
    name: 'Lộ trình học tập',
    short: 'Lộ trình',
    icon: '🗺️',
    color: 'blue',
    count: 'Bài theo trình độ',
    desc: 'A1 đến C2, theo từng chương.',
  },
  {
    id: 'giao-vien',
    name: 'Học cùng giáo viên',
    icon: '👩‍🏫',
    color: 'yellow',
    count: 'Khóa học EStudy',
    desc: 'Khám phá khóa học và học cùng giáo viên.',
  },
];
export const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
export const chapters = [
  'To be, mạo từ và số nhiều',
  'Câu hỏi, phủ định và be ở hiện tại',
  'There is, giới từ và chủ ngữ it',
  'Hiện tại đơn',
  'Câu hỏi Wh, từ nối, tần suất, have got',
  'Hiện tại tiếp diễn',
  'Quá khứ đơn',
  'Danh từ đếm được và không đếm được',
  'So sánh',
  'Tương lai',
  'Động từ khuyết thiếu',
  'Ôn tập tổng hợp',
];
export const grammar = [
  'Động từ to be',
  'Mạo từ (a, an, the)',
  'Danh từ số nhiều',
  'Đại từ nhân xưng',
  'Tính từ sở hữu',
  'This, that, these, those',
  'There is / There are',
  'Giới từ chỉ nơi chốn',
  'Hiện tại đơn',
  'Câu hỏi Wh',
  'Trạng từ tần suất',
  'Have got',
];
export const life = [
  'Du lịch',
  'Gia đình',
  'Mua sắm',
  'Ăn uống',
  'Giao tiếp hằng ngày',
  'Sức khỏe',
  'Bạn bè',
  'Nhà cửa',
  'Sở thích',
  'Đi lại',
  'Trường học',
  'Thời tiết',
];
export const work = [
  'Văn phòng',
  'Email công việc',
  'Phỏng vấn',
  'Họp hành',
  'Kinh doanh',
  'Thuyết trình',
  'Dịch vụ khách hàng',
  'Công nghệ',
];
export const topics = [
  'Travel',
  'Daily life',
  'Food and drink',
  'People',
  'Education',
  'Work',
  'Health',
  'Nature',
];
export const topicVi = [
  'Du lịch',
  'Đời sống',
  'Ẩm thực',
  'Con người',
  'Giáo dục',
  'Công việc',
  'Sức khỏe',
  'Thiên nhiên',
];
export const plan = [
  ['Ngữ pháp', 'Động từ to be • Bài hướng dẫn', 'ngu-phap/a1-to-be', 4],
  [
    'Gõ câu',
    'To be, mạo từ và số nhiều • Bài 1',
    'go-cau/lo-trinh-a1/bai-1',
    15,
  ],
  [
    'Ngữ pháp',
    'Mạo từ (a, an, the) • Bài hướng dẫn',
    'ngu-phap/a1-articles',
    4,
  ],
  [
    'Gõ câu',
    'To be, mạo từ và số nhiều • Bài 2',
    'go-cau/lo-trinh-a1/bai-2',
    15,
  ],
  [
    'Gõ câu',
    'To be, mạo từ và số nhiều • Bài 3',
    'go-cau/lo-trinh-a1/bai-3',
    15,
  ],
  [
    'Từ vựng',
    'Từ căn bản • Kho EStudy',
    'tu-vung/oxford-3000/vset-demo/hoc',
    10,
  ],
  [
    'Ngữ pháp',
    'Danh từ số nhiều • Bài hướng dẫn',
    'ngu-phap/a1-plural-nouns',
    4,
  ],
];
export const people = [
  ['Ngọc Hà', '🦉', 1774],
  ['Thu Huyền', '🐱', 1761],
  ['Nguyễn Phúc', '🦁', 1655],
  ['Sophiehan', '🐼', 1494],
  ['Việt Châu Trương', '🐳', 1475],
  ['Alice Ho', '🌷', 1422],
  ['Trúc Thanh', '🐸', 1407],
  ['Hoàng Minh', '🐻', 1388],
];
export const teachers = [
  ['Ms. Linh', '👩🏻‍🏫', 'IELTS 8.0', 'Giao tiếp • IELTS', 'Thứ 2 – Thứ 6'],
  ['Mr. David', '👨🏼‍🏫', 'TESOL', 'Phát âm • Giao tiếp', 'Thứ 3 – Chủ nhật'],
  ['Ms. Mai', '👩🏻‍💻', 'TOEIC 980', 'Ngữ pháp • TOEIC', 'Thứ 2 – Thứ 7'],
];
const originalWords = [
  {
    en: 'hello',
    vi: 'xin chào',
    ipa: '/həˈləʊ/',
    type: 'interjection',
    example: 'Hello, how are you?',
    trans: 'Xin chào, bạn khỏe không?',
  },
  {
    en: 'shoe',
    vi: 'giày',
    ipa: '/ʃuː/',
    type: 'noun',
    example: 'These shoes are new.',
    trans: 'Những đôi giày này còn mới.',
  },
  {
    en: 'commitment',
    vi: 'sự cam kết',
    ipa: '/kəˈmɪtmənt/',
    type: 'noun',
    example: 'Learning requires commitment.',
    trans: 'Việc học đòi hỏi sự cam kết.',
  },
  {
    en: 'apple',
    vi: 'quả táo',
    ipa: '/ˈæpəl/',
    type: 'noun',
    example: 'I eat an apple every day.',
    trans: 'Tôi ăn một quả táo mỗi ngày.',
  },
  {
    en: 'travel',
    vi: 'du lịch',
    ipa: '/ˈtrævəl/',
    type: 'verb',
    example: 'I love to travel.',
    trans: 'Tôi thích đi du lịch.',
  },
  {
    en: 'beautiful',
    vi: 'xinh đẹp',
    ipa: '/ˈbjuːtɪfəl/',
    type: 'adjective',
    example: 'It is a beautiful day.',
    trans: 'Hôm nay là một ngày đẹp trời.',
  },
  {
    en: 'book',
    vi: 'quyển sách',
    ipa: '/bʊk/',
    type: 'noun',
    example: 'This is my book.',
    trans: 'Đây là sách của tôi.',
  },
  {
    en: 'learn',
    vi: 'học',
    ipa: '/lɜːn/',
    type: 'verb',
    example: 'We learn English together.',
    trans: 'Chúng tôi học tiếng Anh cùng nhau.',
  },
  {
    en: 'friend',
    vi: 'bạn bè',
    ipa: '/frend/',
    type: 'noun',
    example: 'She is my best friend.',
    trans: 'Cô ấy là bạn thân nhất của tôi.',
  },
];
export const words = enrichWords([...originalWords, ...addedWords]);
export const sentences = [
  ['I like the blue sky.', 'Tôi thích bầu trời xanh.'],
  ['She is my friend.', 'Cô ấy là bạn của tôi.'],
  ['They are at school.', 'Họ đang ở trường.'],
  ['This is an apple.', 'Đây là một quả táo.'],
  ['We learn English every day.', 'Chúng tôi học tiếng Anh mỗi ngày.'],
];
export const questions = [
  ['I ___ a student.', ['am', 'is', 'are'], 'am'],
  ['She ___ happy.', ['am', 'is', 'are'], 'is'],
  ['They ___ friends.', ['am', 'is', 'are'], 'are'],
  ['It is ___ apple.', ['a', 'an', 'the'], 'an'],
  ['Two ___.', ['book', 'books', 'bookes'], 'books'],
];
export const videos = [
  ['English greetings · EStudy', 'EStudy · học liệu tự tạo', '👋', '0:15'],
  ['A Brief History of Cheese', 'TED-Ed', '🧀', '5:34'],
  ['Learn all 16 tenses', 'English with Lucy', '📚', '28:40'],
  ['Why do we sleep?', 'TED-Ed', '🌙', '5:10'],
  ['English Conversation Practice', 'BBC Learning English', '💬', '8:20'],
  ['The power of habits', 'TED', '🌱', '6:45'],
  ['A day in London', 'Easy English', '🇬🇧', '7:18'],
];
export const slug = s =>
  s
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
