export type CourseExercise = {
  id: string;
  type: string;
  evaluatorVersion: string;
  answer: any;
  feedback: string | null;
  required: boolean;
  maxPoints: number;
};
