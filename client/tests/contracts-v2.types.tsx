import type {
  V2Components,
  V2Operations,
  V2Paths,
} from '../src/shared/api/client.ts';

type Schema = V2Components['schemas'];
type Assert<T extends true> = T;
type Matches<A, B> = [A, B] extends [B, A] ? true : false;
type Join =
  V2Paths['/api/v2/classes/{classId}/enrollments']['post']['responses'];
type Headers = V2Operations['actOnAttempt']['parameters']['header'];

export type FrozenV2Checks = [
  Assert<Matches<Schema['Id'], string>>,
  Assert<Matches<Schema['Period'], 'Week' | 'Month'>>,
  Assert<Matches<Schema['Problem409']['status'], 409>>,
  Assert<Matches<Schema['DayReceipt']['xpAwarded'], 0 | 15 | 65>>,
  Assert<Matches<Schema['ReviewReceipt']['xpAwarded'], 0 | 2>>,
  Assert<Matches<Join[201]['content']['application/json']['state'], 'Active'>>,
  Assert<Matches<Join[202]['content']['application/json']['state'], 'Pending'>>,
  Assert<
    Headers extends { 'X-CSRF-TOKEN': string; 'Idempotency-Key': string }
      ? true
      : false
  >,
  Assert<'Draft' extends Schema['ActionInput']['kind'] ? false : true>,
  Assert<Matches<Schema['LeaveInput']['confirmProgressReset'], true>>,
  Assert<
    Matches<
      Schema['LiveEvent']['kind'],
      | 'AccessChanged'
      | 'NotificationCreated'
      | 'MessageCreated'
      | 'ConversationHidden'
    >
  >,
];
