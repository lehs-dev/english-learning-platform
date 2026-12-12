import { ApiError } from './ApiError.ts';
import type { CsrfTokenResponse } from './accountContracts.ts';

const tokenField = 'token' satisfies keyof CsrfTokenResponse;

export function readCsrfToken(response: unknown): string {
  if (
    typeof response !== 'object' ||
    response === null ||
    Array.isArray(response) ||
    !(tokenField in response) ||
    typeof response[tokenField] !== 'string' ||
    response[tokenField].length === 0
  )
    throw new ApiError(403, 'Không lấy được CSRF token.');

  return response[tokenField];
}
