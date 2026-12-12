import type { Page } from './Page';
import type { Role } from './Role';

export type Roles = { roles: Page<Role>; grantable: string[] };
