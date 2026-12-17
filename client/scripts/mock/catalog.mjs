import { example } from './contract.mjs';
export function catalog(db) {
  const first = example('L02');
  db.lessons = [
    {
      lessonId: first.attempt.lessonId,
      versionId: first.attempt.versionId,
      title: first.title,
      rule: first.completionRule,
      blocks: [
        { ...first.blocks[0], key: example('L03', 'answer', 0).answerText },
      ],
      module: 'Typing',
      availableModes: ['Typing'],
      defaultMode: 'Typing',
      topicIds: ['4'],
      minutes: 30,
      cefr: 'B1',
    },
  ];
}
