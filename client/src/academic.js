import { useCallback, useEffect, useRef, useState } from 'react';
import { api } from './shared/api';

export { api };

export async function academic(path, body, accountId, signal) {
  return api(path, body, signal, accountId);
}

export function useRemote(path, accountId) {
  const [state, setState] = useState({
    path,
    accountId,
    value: null,
    error: '',
    loading: Boolean(path),
  });
  const generation = useRef(0);
  const reload = useCallback(async () => {
    const request = ++generation.current;
    if (!path) {
      setState({ path, accountId, value: null, error: '', loading: false });
      return null;
    }
    setState(current => ({
      path,
      accountId,
      error: '',
      loading: true,
      value:
        current.path === path && current.accountId === accountId
          ? current.value
          : null,
    }));
    try {
      const value = await academic(path, undefined, accountId);
      if (request === generation.current)
        setState({ path, accountId, value, error: '', loading: false });
      return value;
    } catch (error) {
      if (request === generation.current)
        setState({
          path,
          accountId,
          value: null,
          error: error.message,
          loading: false,
        });
      throw error;
    }
  }, [path, accountId]);

  useEffect(() => {
    reload().catch(() => {});
    return () => {
      generation.current++;
    };
  }, [reload]);

  return state.path === path && state.accountId === accountId
    ? { value: state.value, error: state.error, loading: state.loading, reload }
    : { value: null, error: '', loading: Boolean(path), reload };
}
