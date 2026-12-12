export type Assignment = {
  id: string;
  relationshipId: string;
  lessonId: string;
  lessonTitle: string;
  instructions: string;
  assignedAt: string;
  dueAt: string | null;
  requirePass: boolean;
  revision: string;
  previousAssignmentId: string | null;
  status:
    | 'Pending'
    | 'Overdue'
    | 'Completed'
    | 'Late'
    | 'Cancelled'
    | 'Unavailable';
  completedAt: string | null;
  completionSessionId: string | null;
  cancelledAt: string | null;
  cancelReason: string | null;
  feedback: string | null;
  feedbackAt: string | null;
  available: boolean;
};
