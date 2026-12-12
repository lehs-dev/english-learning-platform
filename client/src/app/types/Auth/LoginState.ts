import type { LoginInput } from './LoginInput';

export type LoginState = {
  pending: boolean;
  error: string;
  submit: (input: LoginInput) => Promise<void>;
};
