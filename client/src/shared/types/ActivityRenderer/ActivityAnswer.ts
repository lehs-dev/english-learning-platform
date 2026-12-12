// Shared UC-07 and UC-22 wire contract. No author DTOs or answer keys.
export type ActivityAnswer =
  | { selectedOptionIds: string[] }
  | { answers: string[] }
  | { text: string };
