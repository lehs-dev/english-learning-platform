import type { CourseExercise } from './CourseExercise';

export type CourseBlock = {
  id: string;
  type: string;
  position: number;
  schemaVersion: string;
  payload: any;
  exercise: CourseExercise | null;
};
