import { useState } from 'react';
import { useRemote } from '../../../../shared/api/useRemote.js';
import { questionBankEndpoint } from './questionBankDefinitions.js';

export function useQuestionBank(accountId) {
  const [page, setPage] = useState(1);
  const [query, setQuery] = useState('');
  const [level, setLevel] = useState('');
  const [archived, setArchived] = useState(false);
  const params = new URLSearchParams({
    page: String(page),
    q: query,
    level,
    archived: String(archived),
  });
  const remote = useRemote(`${questionBankEndpoint}?${params}`, accountId);
  return {
    remote,
    page,
    setPage,
    query,
    level,
    archived,
    setQuery: value => {
      setPage(1);
      setQuery(value);
    },
    setLevel: value => {
      setPage(1);
      setLevel(value);
    },
    setArchived: value => {
      setPage(1);
      setArchived(value);
    },
  };
}
