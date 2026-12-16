import assert from 'node:assert/strict';
import test from 'node:test';
import {
  accountState,
  filterAccounts,
  linkedLearners,
} from '../src/features/staff/admin/accountFilters.js';

const learner = {
  id: 'a',
  name: 'An',
  email: 'an@estudy.test',
  kind: 'Learner',
  activationState: 'Active',
  createdAt: '2026-10-10T16:59:59Z',
};
const teacher = {
  ...learner,
  kind: 'Teacher',
  createdAt: '2026-10-10T17:00:00Z',
};

test('account day follows midnight in Vietnam and roles exclude learners', () => {
  const rows = [learner, teacher, { kind: 'Admin', createdAt: null }];
  assert.deepEqual(filterAccounts(rows, false, '2026-10-10'), [learner]);
  assert.deepEqual(filterAccounts(rows, false, '2026-10-11'), [teacher]);
  assert.deepEqual(filterAccounts(rows, true, ''), rows.slice(1));
  assert.deepEqual(filterAccounts(rows, true, '2026-10-10'), []);
});
test('suspension overrides activation and login lock when choosing linked learners', () => {
  const locked = { ...learner, isLocked: true };
  const pending = { ...locked, activationState: 'PendingActivation' };
  const suspended = { ...pending, isSuspended: true };
  assert.equal(accountState(locked), 'Locked');
  assert.equal(accountState(pending), 'PendingActivation');
  assert.equal(accountState(suspended), 'Disabled');
  assert.deepEqual(
    linkedLearners([
      learner,
      teacher,
      locked,
      pending,
      suspended,
      { ...learner, teacherLinkUnavailable: true },
    ]),
    [{ value: learner.id, title: 'An · an@estudy.test' }]
  );
});
