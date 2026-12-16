import {
  studyMaterialKinds,
  studyMaterialLevels,
  studyMaterialTopics,
} from './studyMaterialDefinitions.js';
import {
  StudyMaterialSelectField,
  StudyMaterialTextField,
} from './StudyMaterialFields.jsx';

export function StudyMaterialMetadata({
  stored,
  module,
  form,
  options,
  disabled,
  onFieldChange: setField,
  onModuleChange: changeModule,
  onVideoSelect: selectVideo,
}) {
  const word = form.word ?? {};
  function setWord(key, value) {
    setField('word', { ...word, [key]: value });
  }
  return (
    <fieldset disabled={disabled}>
      <legend>Thông tin học liệu</legend>
      <div className="material-fields">
        {!stored && (
          <StudyMaterialSelectField
            label="Phân hệ"
            value={module}
            choices={studyMaterialKinds}
            onChange={changeModule}
            blank=""
          />
        )}
        {module !== 'Vocabulary' && (
          <StudyMaterialTextField
            label="Tên bài"
            value={form.title}
            maxLength={160}
            required
            onChange={value => setField('title', value)}
          />
        )}
        <StudyMaterialSelectField
          label="Trình độ"
          value={form.level}
          choices={studyMaterialLevels}
          blank="Không gắn trình độ"
          onChange={value => setField('level', value)}
        />
        {module === 'Vocabulary' ? (
          <StudyMaterialSelectField
            label="Chủ đề"
            value={form.topic}
            choices={studyMaterialTopics}
            blank="Chưa gắn chủ đề"
            onChange={value => setField('topic', value)}
          />
        ) : (
          module !== 'Typing' &&
          module !== 'Grammar' && (
            <StudyMaterialTextField
              label={module === 'Pronunciation' ? 'Nhóm âm' : 'Chủ đề'}
              value={form.topic}
              maxLength={120}
              onChange={value => setField('topic', value)}
            />
          )
        )}
        {module === 'Pronunciation' && (
          <StudyMaterialTextField
            label="Ký hiệu âm"
            value={form.symbol}
            maxLength={24}
            onChange={value => setField('symbol', value)}
          />
        )}
        {module === 'Video' && (
          <StudyMaterialSelectField
            label="Video có sẵn"
            value={form.mediaKey}
            choices={Object.fromEntries(
              options.videos.map(item => [item.key, item.title])
            )}
            onChange={selectVideo}
            disabled={
              stored?.status === 'Published' || stored?.status === 'Archived'
            }
          />
        )}
      </div>
      {['Grammar', 'Pronunciation'].includes(module) && (
        <StudyMaterialTextField
          label={module === 'Grammar' ? 'Lý thuyết' : 'Hướng dẫn phát âm'}
          value={form.body}
          maxLength={5000}
          multiline
          onChange={value => setField('body', value)}
        />
      )}
      {module === 'Grammar' && (
        <>
          <StudyMaterialTextField
            label="Ví dụ (mỗi dòng một câu)"
            value={form.examples?.join('\n')}
            maxLength={5000}
            multiline
            onChange={value => setField('examples', value.split('\n'))}
          />
          <StudyMaterialTextField
            label="Lỗi thường gặp (mỗi dòng một mục)"
            value={form.notes?.join('\n')}
            maxLength={5000}
            multiline
            onChange={value => setField('notes', value.split('\n'))}
          />
        </>
      )}
      {module === 'Vocabulary' && (
        <div className="material-fields">
          <StudyMaterialTextField
            label="Từ tiếng Anh"
            value={word.term}
            maxLength={200}
            required
            readOnly={
              stored?.status === 'Published' || stored?.status === 'Archived'
            }
            onChange={value => setWord('term', value)}
          />
          <StudyMaterialTextField
            label="Nghĩa tiếng Việt"
            value={word.meaning}
            maxLength={1000}
            onChange={value => setWord('meaning', value)}
          />
          <StudyMaterialTextField
            label="Từ loại"
            value={word.partOfSpeech}
            maxLength={32}
            onChange={value => setWord('partOfSpeech', value)}
          />
          <StudyMaterialTextField
            label="Phiên âm IPA"
            value={word.ipa}
            maxLength={120}
            onChange={value => setWord('ipa', value)}
          />
          <StudyMaterialTextField
            label="Ví dụ"
            value={word.example}
            maxLength={800}
            onChange={value => setWord('example', value)}
          />
          <StudyMaterialTextField
            label="Bản dịch ví dụ"
            value={word.exampleTranslation}
            maxLength={800}
            onChange={value => setWord('exampleTranslation', value)}
          />
        </div>
      )}
    </fieldset>
  );
}
