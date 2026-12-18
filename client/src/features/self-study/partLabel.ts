const grammarLabels = new Map(
  Object.entries({
    verb: 'Động từ',
    noun: 'Danh từ',
    adjective: 'Tính từ',
    adverb: 'Trạng từ',
    pronoun: 'Đại từ',
    preposition: 'Giới từ',
    conjunction: 'Liên từ',
    determiner: 'Từ hạn định',
    interjection: 'Thán từ',
  })
);
export const partLabel = (name: string) =>
  grammarLabels.get(name.toLowerCase()) ?? name;
