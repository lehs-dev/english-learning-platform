import { useEffect, useState } from 'react';
import { Brand } from '../../shared/ui/Brand.jsx';
import OnboardingPage from '../onboarding/OnboardingPage.jsx';
import OwlAssistant from '../assistant/OwlAssistant.jsx';
import GuidedTour, {
  learnerSteps,
  useGuidedTour,
} from '../onboarding/GuidedTour.jsx';
import { go } from '../../shared/navigation/useHashRoute.js';
import { useLearner } from './useLearner.js';
import { materialForPage, LearnerPage } from './LearnerPage.jsx';
import { LearnerLayout } from './LearnerLayout.jsx';

export function Learner({
  account,
  route,
  parts,
  catalog,
  site,
  notify,
  logout,
}) {
  const base = parts[0] || '';
  const params = new URLSearchParams(route.split('?')[1]);

  const {
    home,
    studyCache,
    materials,
    data,
    patch,
    finishOnboarding,
    check,
    busy,
    setDark,
  } = useLearner(account, materialForPage(base), notify);
  const [lookup, setLookup] = useState(null);
  const setup = home.value && (!data.onboarded || base === 'chao-mung');
  const tour = useGuidedTour(
    'learner',
    account.id,
    Boolean(home.value && !setup && !base)
  );

  useEffect(() => {
    function open(event) {
      setLookup({ query: event.detail || '', key: Date.now() });
    }
    window.addEventListener('estudy-lookup', open);
    return () => window.removeEventListener('estudy-lookup', open);
  }, []);
  useEffect(() => {
    if (home.value && !data.onboarded && base !== 'chao-mung') go('/chao-mung');
    if (
      home.value &&
      data.onboarded &&
      (base === 'bai-duoc-giao' ||
        (['khoa-hoc', 'giao-vien'].includes(base) &&
          params.get('tab') === 'tasks'))
    ) {
      location.replace('#/khoa-hoc');
    }
    if (home.value && data.onboarded && base === 'tu-dien') {
      setLookup({ query: params.get('q') || '', key: Date.now() });
      go('/');
    }
  }, [home.value, route]);
  function openDictionary(query = '') {
    setLookup({ query, key: Date.now() });
  }

  if (!home.value)
    return (
      <div
        className="academic-loading"
        role={home.error ? 'alert' : 'status'}
      >
        <Brand />
        {home.error || (
          <span className="study-loading-message">
            <img
              src="/owl-estudy.svg"
              width="98"
              height="98"
              alt=""
            />
            Đang tải hồ sơ học tập…
          </span>
        )}
        {home.error && (
          <button
            className="btn"
            onClick={() => home.reload().catch(() => {})}
          >
            Thử lại
          </button>
        )}
        <button
          className="btn"
          onClick={logout}
        >
          Đăng xuất
        </button>
      </div>
    );
  if (setup)
    return (
      <OnboardingPage
        data={data}
        userId={account.id}
        required={!data.onboarded}
        patch={patch}
        onFinish={finishOnboarding}
        onLogout={logout}
      />
    );

  const context = {
    data,
    studyCache,
    parts,
    params,
    route,
    patch,
    notify,
    refresh: home.reload,
    openDictionary,
  };

  function startTour() {
    tour.start();
    go('/');
  }

  return (
    <LearnerLayout
      studyCache={studyCache}
      {...{ route, parts, data, logout }}
      error={home.error}
      onTour={startTour}
      page={
        <LearnerPage
          {...{
            context,
            account,
            catalog,
            site,
            materials,
            check,
            busy,
            setDark,
          }}
        />
      }
    >
      <OwlAssistant
        data={data}
        patch={patch}
        notify={notify}
        lookup={lookup}
        onLookup={openDictionary}
        closeLookup={() => setLookup(null)}
        onTasks={() => {
          go('/');
          setTimeout(
            () =>
              document
                .querySelector('[data-tour=learner-plan]')
                ?.scrollIntoView(),
            100
          );
        }}
        onReport={() =>
          notify('Báo lỗi: gửi mô tả cho nhóm EStudy trong buổi demo.')
        }
        onTour={startTour}
      />
      {tour.active && (
        <GuidedTour
          scope="learner"
          steps={learnerSteps}
          onClose={tour.finish}
        />
      )}
    </LearnerLayout>
  );
}
