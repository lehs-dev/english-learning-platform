import { useCallback, useEffect, useRef, useState } from 'react';
import { requestApi, useRemote } from '../../shared/api/useRemote.js';
import { savedVideoLinks } from './preferences.js';
import { go } from '../../shared/navigation/useHashRoute.js';
import { createStudyCache } from './studyCache.js';

function readVideos(accountId) {
  try {
    return savedVideoLinks(
      localStorage.getItem('estudy:local-video:' + accountId)
    );
  } catch {
    return [];
  }
}

function useDarkMode() {
  const [dark, setDark] = useState(
    () => localStorage.getItem('estudy:dark') === 'yes'
  );
  useEffect(() => {
    document.documentElement.dataset.dark = dark ? 'yes' : 'no';
    return () => {
      delete document.documentElement.dataset.dark;
    };
  }, [dark]);

  function changeDarkMode(enabled) {
    localStorage.setItem('estudy:dark', enabled ? 'yes' : 'no');
    setDark(enabled);
  }
  return [dark, changeDarkMode];
}

export function useLearner(account, materialModule, notify) {
  // App keys Learner by account.id, so logout also discards all cached data.
  const [studyCache] = useState(() =>
    createStudyCache(path => requestApi(path, undefined, account.id))
  );
  const profile = useRemote('/demo/home', account.id);
  const reload = useCallback(() => {
    studyCache.clear();
    return profile.reload();
  }, [studyCache, profile.reload]);
  const home = { ...profile, reload };
  const materials = useRemote(
    materialModule ? '/demo/study-materials?module=' + materialModule : null,
    account.id,
    studyCache
  );
  const [busy, setBusy] = useState(false);

  const [dark, setDark] = useDarkMode();
  const draftKey = 'estudy:onboarding-draft:' + account.id;
  const [draft, setDraft] = useState(() => {
    try {
      return JSON.parse(localStorage.getItem(draftKey));
    } catch {
      return null;
    }
  });
  const current = useRef(null);
  const queue = useRef(Promise.resolve());
  const data = {
    ...home.value,
    ...home.value?.preferences,
    id: account.id,
    email: account.email,
    dark,
    joinedAt: account.joinedAt,
    accountStatus: account.isSuspended
      ? 'Tạm khóa'
      : account.activationState === 'Active'
        ? 'Đang hoạt động'
        : 'Chờ kích hoạt',
    onboardingDraft: draft,
    materials: materials.value,
    videos: readVideos(account.id),
    saved: home.value?.saved || [],
  };
  current.current = data;

  // Serialize profile writes so each update reads the latest revision and word bank.
  function patch(update) {
    if (typeof update !== 'function' && 'onboardingDraft' in update) {
      localStorage.setItem(draftKey, JSON.stringify(update.onboardingDraft));
      setDraft(update.onboardingDraft);
      return Promise.resolve();
    }
    const task = queue.current
      .catch(() => {})
      .then(async () => {
        const changes =
          typeof update === 'function' ? update(current.current) : update;
        if ('videos' in changes) {
          const key = 'estudy:local-video:' + account.id;
          localStorage.setItem(key, JSON.stringify(changes.videos));
          await home.reload();
        }
        if ('accent' in changes && current.current.accent !== changes.accent) {
          await requestApi(
            '/demo/profile',
            { ...current.current.preferences, accent: changes.accent },
            account.id
          );
          const updated = await home.reload();
          current.current = {
            ...current.current,
            ...updated.preferences,
            preferences: updated.preferences,
          };
        }
        const bank = Object.fromEntries(
          ['saved', 'customSets', 'dictionaryHistory']
            .filter(key => key in changes)
            .map(key => [key, changes[key]])
        );
        if (!Object.keys(bank).length) return;
        await requestApi('/demo/bank', bank, account.id);
        current.current = { ...current.current, ...bank };
        await home.reload();
      });
    queue.current = task;
    task.catch(error => notify(error.message));
    return task;
  }

  async function finishOnboarding(values) {
    await requestApi(
      '/demo/profile',
      { ...values, name: data.name, revision: data.preferences.revision },
      account.id
    );
    localStorage.removeItem(draftKey);
    setDraft(null);
    await home.reload();
    go('/');
  }

  async function check() {
    if (busy) return;
    setBusy(true);
    try {
      await requestApi('/demo/check-in', {}, account.id);
      await home.reload();
      notify('Điểm danh thành công!');
    } catch (error) {
      notify(error.message);
    } finally {
      setBusy(false);
    }
  }

  return {
    home,
    studyCache,
    materials,
    data,
    patch,
    finishOnboarding,
    check,
    busy,
    setDark,
  };
}
