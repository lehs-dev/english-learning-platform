export type LoginInput =
  | { email: string; password: string; rememberMe: boolean }
  | { username: string; password: string; rememberMe: false };
