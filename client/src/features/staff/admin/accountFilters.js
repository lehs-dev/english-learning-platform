const vietnamDate = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Asia/Ho_Chi_Minh',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
});

export function accountState(row) {
  if (row.isSuspended) return 'Disabled';
  if (row.activationState !== 'Active') return row.activationState;
  return row.isLocked ? 'Locked' : 'Active';
}

export function filterAccounts(rows, rolesOnly, createdDay) {
  return rows.filter(row => {
    if (rolesOnly && row.kind === 'Learner') return false;
    if (!createdDay) return true;
    const created = Date.parse(row.createdAt);
    return (
      Number.isFinite(created) && vietnamDate.format(created) === createdDay
    );
  });
}

export function linkedLearners(rows) {
  return rows
    .filter(
      row =>
        row.kind === 'Learner' &&
        accountState(row) === 'Active' &&
        !row.teacherLinkUnavailable
    )
    .map(row => ({ value: row.id, title: `${row.name} · ${row.email}` }));
}
