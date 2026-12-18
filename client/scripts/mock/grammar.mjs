// Original examples for the HTTP fixture. Each row has a brief rule and a practice item.
const core = [
  [
    'Thì & thể',
    [
      'A1|Động từ to be|Dùng am với I, is với he, she, it và are với you, we, they.|I ___ a new student.|am|is|are',
      'A1|Hiện tại đơn|Thêm -s hoặc -es vào động từ với chủ ngữ ngôi ba số ít.|Linh ___ to school every day.|walks|walk|walking',
      'A2|Hiện tại tiếp diễn|Dùng am, is hoặc are và động từ đuôi -ing để tả việc đang xảy ra.|Look! The children ___ outside.|are playing|plays|played',
      'A2|Quá khứ đơn|Dùng quá khứ đơn với một mốc thời gian đã kết thúc.|We ___ home yesterday.|went|go|have gone',
      'B1|Hiện tại hoàn thành|Dùng have hoặc has và quá khứ phân từ để nối quá khứ với hiện tại.|She ___ here since 2020.|has lived|lives|is living',
      'B1|Quá khứ tiếp diễn|Dùng was hoặc were và động từ đuôi -ing cho hành động đang diễn ra trong quá khứ.|I ___ dinner when you called.|was making|am making|make',
      'B2|Tương lai hoàn thành|Dùng will have và quá khứ phân từ cho việc sẽ hoàn thành trước một mốc.|By June, we will have ___ the course.|finished|finish|finishing',
    ],
  ],
  [
    'Động từ khuyết thiếu',
    [
      'A1|Khả năng với can|Động từ sau can ở dạng nguyên mẫu không to.|Mia can ___ very well.|swim|swims|to swim',
      'A2|Lời khuyên với should|Dùng should và động từ nguyên mẫu để khuyên ai đó.|You should ___ a break.|take|taking|took',
      'B1|Nghĩa vụ với have to|Have to thay đổi theo ngôi và thì.|He ___ to wear a uniform at work.|has|have|having',
      'B2|Suy đoán trong quá khứ|Dùng must have và quá khứ phân từ khi tin chắc việc đã xảy ra.|They must have ___ the train.|missed|miss|missing',
    ],
  ],
  [
    'Câu hỏi',
    [
      'A1|Câu hỏi Wh|Where hỏi về nơi chốn.|___ do you live? In Hue.|Where|Who|When',
      'B1|Câu hỏi đuôi|Mệnh đề khẳng định thường đi với câu hỏi đuôi phủ định cùng trợ động từ.|He is here, ___ he?|isn’t|doesn’t|hasn’t',
      'B2|Câu hỏi gián tiếp|Giữ trật tự chủ ngữ rồi động từ trong phần câu hỏi gián tiếp.|Can you tell me where ___?|she lives|does she live|lives she',
    ],
  ],
  [
    'Phủ định & đảo ngữ',
    [
      'A2|Phủ định ở quá khứ|Sau did not dùng động từ nguyên mẫu.|We did not ___ the train.|catch|caught|catching',
      'C1|Đảo ngữ với rarely|Khi rarely đứng đầu, đảo trợ động từ lên trước chủ ngữ.|Rarely ___ we seen such a view.|have|are|did',
      'C2|Đảo ngữ với no sooner|No sooner kết hợp với than để tả hai sự việc liên tiếp.|No sooner had she arrived ___ the lights went out.|than|when|as',
    ],
  ],
  [
    'Danh từ & từ hạn định',
    [
      'A1|Mạo từ (a, an, the)|Chọn an trước âm nguyên âm.|It is ___ old house.|an|a|some',
      'A1|Danh từ số nhiều|Thêm -es cho nhiều danh từ kết thúc bằng x.|I need two ___.|boxes|box|boxs',
      'A2|Danh từ không đếm được|Dùng much để hỏi lượng với danh từ không đếm được.|How ___ rice is left?|much|many|few',
      'B2|Few và a few|A few chỉ một số ít nhưng vẫn có, còn few nhấn mạnh sự thiếu hụt.|There are a ___ seats left.|few|little|much',
    ],
  ],
  [
    'Đại từ',
    [
      'A1|Đại từ nhân xưng|Dùng đại từ tân ngữ sau động từ.|Can you help ___?|me|I|my',
      'A2|Đại từ sở hữu|Đại từ sở hữu đứng độc lập thay cho cả cụm danh từ.|This bag is ___.|mine|my|me',
      'B1|Đại từ phản thân|Dùng đại từ phản thân khi chủ ngữ và tân ngữ cùng chỉ một người.|He taught ___ to cook.|himself|herself|itself',
    ],
  ],
  [
    'Tính từ, trạng từ & so sánh',
    [
      'A1|Trạng từ tần suất|Trạng từ tần suất thường đứng trước động từ thường.|I ___ go to bed at ten.|usually|usual|more usual',
      'A2|So sánh hơn|Dùng tính từ ngắn đuôi -er trước than.|This road is ___ than that one.|longer|longest|long',
      'B1|So sánh nhất|Dùng the most với nhiều tính từ dài khi so sánh nhất.|It is the ___ interesting book here.|most|more|much',
      'C1|So sánh kép|Hai vế the và dạng so sánh hơn diễn tả hai biến đổi song song.|The more we learn, the ___ we know.|more|most|much',
    ],
  ],
  [
    'Mệnh đề',
    [
      'B1|Mệnh đề quan hệ chỉ người|Who làm chủ ngữ thay cho người trong mệnh đề quan hệ.|The man ___ lives here is a writer.|who|which|whose',
      'B2|Mệnh đề quan hệ không xác định|Dùng which sau dấu phẩy khi bổ sung thông tin về vật.|My bike, ___ is new, is red.|which|that|what',
      'C1|Mệnh đề phân từ|Dùng having và quá khứ phân từ để nêu việc xảy ra trước hành động chính cùng chủ ngữ.|Having ___ the letter, he posted it.|written|write|wrote',
      'C2|Mệnh đề nhượng bộ rút gọn|Dùng tính từ đứng trước though trong lối viết trang trọng.|Difficult ___ it was, she finished the task.|though|despite|however',
    ],
  ],
  [
    'Điều kiện & giả định',
    [
      'B1|Điều kiện loại 1|Mệnh đề if dùng hiện tại đơn, mệnh đề chính có thể dùng will.|If it ___ tomorrow, we will stay home.|rains|will rain|raining',
      'B2|Điều kiện loại 2|Dùng quá khứ đơn sau if cho giả định khác hiện tại.|If I ___ more time, I would travel.|had|have|will have',
      'C1|Điều kiện hỗn hợp|Kết hợp điều kiện trái quá khứ với hệ quả ở hiện tại.|If I had studied medicine, I ___ a doctor now.|would be|had been|will have been',
      'C2|Giả định trong đề xuất|Sau suggest that mang nghĩa đề xuất có thể dùng động từ nguyên mẫu cho mọi ngôi.|They suggested that he ___ appointed chair.|be|being|to be',
    ],
  ],
  [
    'Bị động & cầu khiến',
    [
      'B1|Bị động đơn|Dùng be và quá khứ phân từ để chuyển trọng tâm sang đối tượng chịu tác động.|The room is ___ daily.|cleaned|clean|cleaning',
      'B2|Nhờ người khác làm|Dùng have, tân ngữ và quá khứ phân từ khi thuê người làm việc gì.|I had my bike ___ yesterday.|repaired|repair|repairing',
      'C1|Bị động tường thuật|Dùng is said to have và quá khứ phân từ cho sự kiện xảy ra trước thời điểm nói.|He is said to have ___ abroad.|gone|went|go',
    ],
  ],
  [
    'Lời nói gián tiếp',
    [
      'B1|Tường thuật lời nói|Tell thường đi kèm tân ngữ chỉ người nghe.|She ___ me she was tired.|told|said|spoke',
      'B2|Tường thuật câu hỏi|Dùng if hoặc whether khi thuật lại câu hỏi có hoặc không.|He asked me ___ I was ready.|whether|that|which',
      'B2|Tường thuật yêu cầu|Dùng ask và tân ngữ rồi đến động từ nguyên mẫu có to.|He asked us ___ outside.|to wait|wait|waiting',
    ],
  ],
  [
    'Mẫu động từ',
    [
      'A2|Động từ theo sau bởi V-ing|Dùng động từ đuôi -ing sau enjoy.|I enjoy ___ books.|reading|read|to read',
      'B1|Động từ theo sau bởi to V|Dùng động từ nguyên mẫu có to sau decide.|We decided ___ early.|to leave|leaving|leave',
      'C1|Đổi nghĩa với remember|Remember doing nói về ký ức, remember to do nói về việc cần nhớ làm.|I remember ___ that film as a child.|seeing|to see|see',
    ],
  ],
  [
    'Giới từ & cụm từ',
    [
      'A1|Giới từ chỉ nơi chốn|Dùng on để diễn tả vật nằm trên một bề mặt.|The cup is ___ the table, on its surface.|on|to|from',
      'A2|Giới từ chỉ thời gian|Dùng at với giờ cụ thể.|We meet ___ noon.|at|on|in',
      'B2|Cụm động từ tách được|Với turn off, đặt tân ngữ đại từ giữa động từ và tiểu từ.|The light is on. Turn ___, please.|it off|off it|off to it',
    ],
  ],
  [
    'Cấu trúc câu & nhấn mạnh',
    [
      'A1|There is / There are|Dùng there are trước cụm danh từ số nhiều.|There ___ two parks here.|are|is|am',
      'C1|Câu chẻ với it|Dùng It was và thành phần cần nhấn mạnh, theo sau bởi that hoặc who.|It was in May ___ we met.|that|which|what',
      'C2|Câu chẻ với what|Mệnh đề what đứng làm chủ ngữ, theo sau bởi be và thông tin trọng tâm.|___ we need is a clear plan.|What|That|Which',
    ],
  ],
];
const chapterTitles = {
  A1: [
    'Làm quen với động từ',
    'Hỏi và gọi tên sự vật',
    'Mô tả người và nơi chốn',
  ],
  A2: [
    'Hành động và lời khuyên',
    'Phủ định, số lượng và sở hữu',
    'So sánh, sở thích và thời gian',
  ],
  B1: [
    'Thì và nghĩa vụ',
    'Hỏi và mô tả chi tiết',
    'Điều kiện và thuật lại sự việc',
  ],
  B2: [
    'Mốc thời gian và suy đoán',
    'Bổ sung, giới hạn và giả định',
    'Nhờ vả và thuật lại yêu cầu',
  ],
  C1: ['Biến đổi mệnh đề', 'Sắc thái và trọng tâm câu'],
  C2: ['Đảo ngữ và nhượng bộ', 'Đề xuất và nhấn mạnh'],
};
export function grammarPaths({ lesson, path, grammarTopic, existing }) {
  const byLevel = new Map();
  let offset = 0;
  for (const [name, rows] of core) {
    const lessons = rows.map(row => {
      const [level, title, rule, textEn, answer, ...choices] = row.split('|');
      const key = offset++ % 3;
      choices.splice(key, 0, answer);
      const blocks = [
        {
          kind: 'Document',
          required: false,
          markdown: '## ' + title + '\n\n' + rule,
        },
        {
          kind: 'Quiz',
          textEn,
          required: true,
          key: key + 1,
          choices: choices.map((label, i) => ({ choiceNo: i + 1, label })),
        },
      ];
      const prior = existing.find(g => g.title === title && g.cefr === level);
      if (prior) prior.blocks.unshift(...blocks);
      const lessonId =
        prior?.lessonId ??
        lesson(
          'Grammar',
          title,
          level,
          grammarTopic,
          ['Standard', 'Quiz'],
          blocks,
          6
        );
      if (!byLevel.has(level)) byLevel.set(level, []);
      byLevel.get(level).push({ title, lessonId });
      return { level, lessonId };
    });
    const p = path(
      name,
      'Core',
      lessons[0].level,
      lessons.map(x => x.lessonId),
      grammarTopic
    );
    p.maxLevel = lessons.at(-1).level;
  }
  for (const level of [...byLevel.keys()].sort()) {
    const items = byLevel.get(level);
    const p = path(
      'Ngữ pháp ' + level,
      'Grammar',
      level,
      items.map(i => i.lessonId),
      grammarTopic
    );
    p.groups = [];
    const count = chapterTitles[level].length;
    for (let i = 0; i < count; i++) {
      const group = items.slice(
        Math.floor((i * items.length) / count),
        Math.floor(((i + 1) * items.length) / count)
      );
      p.groups.push({
        title: chapterTitles[level][i],
        items: group.map(({ lessonId }) => ({ lessonId })),
      });
    }
  }
}
