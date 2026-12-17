import { LoadState } from '../../shared/ui/LoadState.jsx';
import {
  CourseHub,
  CurriculumPanel,
  CurriculumVocabularyPage,
} from '../courses/index.js';
import { contentDefault } from '../self-study/data/authoredCatalog.js';
import {
  GrammarPage,
  PronunciationPage,
  ReadingPage,
  RoadmapStudy,
  TypingPage,
  VideoPage,
} from '../self-study/studyPages.js';
import { skillByRoute, StudyHero } from '../self-study/StudyUI.jsx';
import { VocabularyPage } from '../self-study/VocabularyPage.jsx';
import { LearnerHome } from './LearnerHome.jsx';
import { LearnerPanel } from './LearnerPanel.jsx';
import { LearnerProfile } from './LearnerProfile.jsx';
import {
  LearnerActivity,
  LearnerHistory,
  LearnerRanking,
} from './LearnerProgress.jsx';

const pages = {
  'go-cau': TypingPage,
  'tu-vung': VocabularyPage,
  'ngu-phap': GrammarPage,
  'phat-am': PronunciationPage,
  'luyen-dich-thuat': ReadingPage,
  video: VideoPage,
};

export function materialForPage(base) {
  if (['', 'landing', 'tu-dien', 'lo-trinh'].includes(base)) return 'Typing';
  return base !== 'tu-vung' && Object.hasOwn(pages, base)
    ? skillByRoute[base]
    : null;
}

export function isCoursePage(base) {
  return ['giao-vien', 'khoa-hoc', 'bai-duoc-giao'].includes(base);
}

export function LearnerPage({
  context,
  account,
  catalog,
  site,
  materials,
  check,
  busy,
  setDark,
}) {
  const { parts, params, data, openDictionary, notify, refresh } = context;
  const base = parts[0] || '';
  const Study = Object.hasOwn(pages, base) ? pages[base] : null;
  let page;
  const vocabularyGroup = parts[1]?.match(/^giao-trinh-([0-9a-f-]{36})$/i)?.[1];
  const skill =
    !vocabularyGroup && Object.hasOwn(skillByRoute, base)
      ? skillByRoute[base]
      : undefined;
  if (!base || base === 'landing' || base === 'tu-dien')
    page = (
      <LearnerHome
        {...{ data, catalog, site, check, busy, openDictionary, materials }}
      />
    );
  else if (base === 'tu-vung' && vocabularyGroup)
    page = (
      <CurriculumVocabularyPage
        key={vocabularyGroup}
        groupId={vocabularyGroup}
        context={context}
      />
    );
  else if (Study)
    page =
      materialForPage(base) && !materials.value ? (
        materials.error ? (
          <LoadState remote={materials} />
        ) : (
          <section
            className="study-skeleton"
            role="status"
          >
            <span>
              <strong>
                {contentDefault.modules.find(m => m.id === base)?.name}
              </strong>
              Đang tải học liệu…
            </span>
            <div aria-hidden="true" />
            <div aria-hidden="true" />
            <div aria-hidden="true" />
          </section>
        )
      ) : (
        <Study
          key={parts.join('/')}
          {...context}
        />
      );
  else if (isCoursePage(base))
    page = (
      <CourseHub
        {...{ parts, params, catalog, account }}
        refresh={refresh}
      />
    );
  else if (base === 'lo-trinh') {
    const selfStudy = (
      <>
        <LoadState
          remote={materials}
          loading="Đang tải lộ trình tự học…"
        />
        {materials.value && <RoadmapStudy {...context} />}
      </>
    );
    page = (
      <>
        {!parts[1] && selfStudy}
        <CurriculumPanel
          account={account}
          parts={parts}
          notify={notify}
          refresh={refresh}
        />
        {parts[1] && selfStudy}
      </>
    );
  } else if (base === 'ban-be' || base === 'hoat-dong')
    page = (
      <>
        <StudyHero
          title="Tiến độ & xếp hạng"
          kind="Progress"
          sub="Xem nhịp học 7 ngày, kết quả các buổi luyện và thứ hạng XP."
          action={{ to: '/lo-trinh', label: 'Mở lộ trình' }}
        />
        <LearnerActivity data={data} />
        <div className="study-progress-layout">
          <LearnerRanking account={account} />
          <LearnerHistory data={data} />
        </div>
      </>
    );
  else if (base === 'cai-dat' && params.get('tab') === 'activity')
    page = <LearnerHistory data={data} />;
  else if (base === 'cai-dat')
    page = (
      <LearnerProfile
        data={data}
        refresh={refresh}
        notify={notify}
        setDark={setDark}
      />
    );
  else if (base === 'phap-ly')
    page = (
      <LearnerPanel title="Thông tin bản demo">
        <p>{contentDefault.site.legal}</p>
      </LearnerPanel>
    );
  else
    page = (
      <LearnerPanel title="Không tìm thấy trang">
        <a href="#/">Về trang chủ →</a>
      </LearnerPanel>
    );

  return skill ? (
    <div
      key={base}
      className="study-workspace"
      data-skill={skill}
    >
      {page}
    </div>
  ) : (
    page
  );
}
