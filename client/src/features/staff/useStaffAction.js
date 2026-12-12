import { useEffect, useState } from 'react';
import { requestApi } from '../../shared/api/useRemote.js';
import { useExclusiveAction } from '../../shared/hooks/useExclusiveAction.js';

export function useStaffAction(accountId, tab) {
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const { busy, perform } = useExclusiveAction();

  useEffect(() => {
    setNotice('');
    setError('');
  }, [tab]);

  function run(path, body, after, message = 'Đã lưu thay đổi.') {
    return perform(async () => {
      setError('');
      setNotice('');
      const value = await requestApi(path, body, accountId);
      await after?.(value);
      setNotice(message);
      return value;
    }, setError);
  }

  return { busy, run, error, notice };
}
