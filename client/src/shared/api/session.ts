import { createContext, useContext } from 'react';
import type { Schema } from './v2';
export const Session = createContext<{
  user?: Schema['Session'];
  refresh: () => void;
}>({ refresh: () => {} });
export function useAccount() {
  const { user, refresh } = useContext(Session);
  return {
    user,
    refresh,
    can: (permission: string) => !!user?.permissions.includes(permission),
  };
}
