export type AssistanceResult = {
  exerciseId: string;
  kind: 'Hint' | 'Reveal';
  revision: string;
  occurredAt: string;
  content: string[];
};
