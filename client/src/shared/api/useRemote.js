import { useCallback, useEffect, useRef, useState } from 'react';
import { api } from './client.ts';

export async function requestApi(path, body, accountId, signal) {
  return api(path, body, signal, accountId);
}

/**
 * @template T
 * @returns {{value:T|null, error:string, loading:boolean, reload:()=>Promise<T|null>}}
 */
export function useRemote(path, accountId, cache) {
  const cached = path ? cache?.peek(path) : null;
  const [state, setState] = useState({
    path,
    accountId,
    value: cached ?? null,
    error: '',
    loading: Boolean(path && !cached),
  });
  const generation = useRef(0);
  const reload = useCallback(async () => {
    const request = ++generation.current;
    if (!path) {
      setState({ path, accountId, value: null, error: '', loading: false });
      return null;
    }
    const hit = cache?.peek(path);
    if (hit != null) {
      setState({ path, accountId, value: hit, error: '', loading: false });
      return hit;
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
      const value = await (cache
        ? cache.load(path)
        : requestApi(path, undefined, accountId));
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
  }, [path, accountId, cache]);

  useEffect(() => {
    reload().catch(() => {});
    return () => {
      generation.current++;
    };
  }, [reload]);

  return state.path === path && state.accountId === accountId
    ? { value: state.value, error: state.error, loading: state.loading, reload }
    : {
        value: cached ?? null,
        error: '',
        loading: Boolean(path && !cached),
        reload,
      };
}
