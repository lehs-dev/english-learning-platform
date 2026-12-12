import type { CurriculumItem } from './CurriculumItem';

export type Chapter = {
  id: string;
  title: string;
  position: number;
  items: CurriculumItem[];
};
