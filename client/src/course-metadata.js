export const courseLevels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
export const courseSkills = [
  { value: 'listening', title: 'Nghe' },
  { value: 'speaking', title: 'Nói' },
  { value: 'reading', title: 'Đọc' },
  { value: 'writing', title: 'Viết' },
];
export const courseTopics = [
  { value: 'grammar', title: 'Ngữ pháp' },
  { value: 'vocabulary', title: 'Từ vựng' },
  { value: 'pronunciation', title: 'Phát âm' },
  { value: 'travel', title: 'Du lịch' },
];

const money = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' });
export const coursePrice = priceVnd => priceVnd > 0 ? money.format(priceVnd) : 'Miễn phí';
